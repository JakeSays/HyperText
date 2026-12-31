using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.Numerics;
using System.Text;
using HyperText.Css.Values;

namespace HyperText.Css.Properties;

// Writes declarations as the text of a "style" attribute. It uses shorthands such as "margin" and
// "border", because the result is shorter, and because some mail programs do not know the
// properties for single parts.
//
// An implicit declaration only completes a shorthand. The property has its initial value then,
// although the declaration is missing.
internal sealed class CssDeclarationWriter
{
    // An implicit declaration of these properties helps to write a shorthand.
    public static readonly ImmutableArray<CssPropertyId> PropertiesInShorthands =
    [
        CssPropertyId.BorderTopWidth,
        CssPropertyId.BorderTopStyle,
        CssPropertyId.BorderTopColor,
        CssPropertyId.BorderRightWidth,
        CssPropertyId.BorderRightStyle,
        CssPropertyId.BorderRightColor,
        CssPropertyId.BorderBottomWidth,
        CssPropertyId.BorderBottomStyle,
        CssPropertyId.BorderBottomColor,
        CssPropertyId.BorderLeftWidth,
        CssPropertyId.BorderLeftStyle,
        CssPropertyId.BorderLeftColor,
        CssPropertyId.TextDecorationLine,
        CssPropertyId.TextDecorationStyle,
        CssPropertyId.TextDecorationColor,
        CssPropertyId.TextDecorationThickness,
        CssPropertyId.WhiteSpaceCollapse,
        CssPropertyId.TextWrapMode,
        CssPropertyId.BackgroundPositionX,
        CssPropertyId.BackgroundPositionY,
    ];

    // The text of a shorthand whose parts all have their usual value
    private const string NoneText = "none";

    private static readonly ImmutableArray<CssPropertyId> BorderSides =
    [
        CssPropertyId.BorderTop,
        CssPropertyId.BorderRight,
        CssPropertyId.BorderBottom,
        CssPropertyId.BorderLeft,
    ];

    private readonly StringBuilder _output = new();
    private readonly Dictionary<CssPropertyId, Part> _parts = [];

    private CssDeclarationWriter(List<CssDeclaration> declarations)
    {
        foreach (var declaration in declarations)
        {
            _parts[declaration.Property] = Part.Create(declaration);
        }
    }

    public static string Write(List<CssDeclaration> declarations)
    {
        var writer = new CssDeclarationWriter(declarations);
        writer.WriteBorders();
        writer.WriteSides(CssPropertyId.Margin);
        writer.WriteSides(CssPropertyId.Padding);
        writer.WriteSides(CssPropertyId.BorderRadius);
        writer.WriteBackgroundPosition();
        writer.WriteJoined(CssPropertyId.TextDecoration);
        writer.WriteOverflow();
        writer.WriteWhiteSpace();
        foreach (var declaration in declarations)
        {
            if (!declaration.IsImplicit && writer._parts.ContainsKey(declaration.Property))
            {
                writer.Write(declaration.Name, Describe(declaration.Value));
            }
        }

        return writer._output.ToString();
    }

    // Old mail programs understand colors best in the form with six digits.
    private static string Describe(CssValue value)
    {
        const float Maximum = 255;
        if (value is not CssColorValue { Color: { IsLegacy: true, IsOpaque: true } color })
        {
            return value.ToString()!;
        }

        var channels = Vector3.Clamp(color.ToSrgb(), Vector3.Zero, Vector3.One) * Maximum;
        var red = (int)MathF.Round(channels.X, MidpointRounding.AwayFromZero);
        var green = (int)MathF.Round(channels.Y, MidpointRounding.AwayFromZero);
        var blue = (int)MathF.Round(channels.Z, MidpointRounding.AwayFromZero);
        return string.Create(CultureInfo.InvariantCulture, $"#{red:x2}{green:x2}{blue:x2}");
    }

    private void Write(string name, string value)
    {
        if (_output.Length > 0)
        {
            _output.Append("; ");
        }

        _output.Append(name).Append(": ").Append(value);
    }

    private void Write(CssPropertyId shorthand, string value)
    {
        Write(CssProperties.GetName(shorthand), value);
        foreach (var property in CssProperties.GetLonghands(shorthand))
        {
            _parts.Remove(property);
        }
    }

    // All parts of a shorthand, or null if one is missing or cannot be a part of it.
    private List<Part>? FindParts(CssPropertyId shorthand)
    {
        var parts = new List<Part>();
        foreach (var property in CssProperties.GetLonghands(shorthand))
        {
            if (!_parts.TryGetValue(property, out var part) || part.IsWholeValue)
            {
                return null;
            }

            parts.Add(part);
        }

        return parts.Exists(part => !part.IsImplicit)
            ? parts
            : null;
    }

    private void WriteBorders()
    {
        var texts = new List<string>();
        foreach (var side in BorderSides)
        {
            if (FindParts(side) is { } parts)
            {
                texts.Add(Join(parts));
            }
        }

        if (texts.Count == BorderSides.Length && texts.TrueForAll(text => text == texts[0]))
        {
            Write(CssProperties.GetName(CssPropertyId.Border), texts[0]);
            foreach (var property in CssProperties.GetLonghands(CssPropertyId.Border))
            {
                // The shorthand also resets the images of the border, which can have a declaration
                // of their own.
                if (CssProperties.GetLonghands(CssPropertyId.BorderImage).IndexOf(property) < 0)
                {
                    _parts.Remove(property);
                }
            }

            return;
        }

        foreach (var side in BorderSides)
        {
            WriteJoined(side);
        }
    }

    // The shorthand uses the usual value for everything that its text does not contain.
    private static string Join(List<Part> parts)
    {
        var text = new StringBuilder();
        foreach (var part in parts)
        {
            if (part.IsUsual)
            {
                continue;
            }

            if (text.Length > 0)
            {
                text.Append(' ');
            }

            text.Append(part.Text);
        }

        return text.Length == 0
            ? NoneText
            : text.ToString();
    }

    private void WriteJoined(CssPropertyId shorthand)
    {
        if (FindParts(shorthand) is { } parts)
        {
            Write(shorthand, Join(parts));
        }
    }

    // A single word would stand for another position. Several layers need commas between them, so
    // the parts stay separate.
    private void WriteBackgroundPosition()
    {
        if (FindParts(CssPropertyId.BackgroundPosition) is [{ HasLayers: false } x, { HasLayers: false } y])
        {
            Write(CssPropertyId.BackgroundPosition, $"{x.Text} {y.Text}");
        }
    }

    private void WriteSides(CssPropertyId shorthand)
    {
        if (FindParts(shorthand) is not [{ IsPair: false } first, { IsPair: false } second, { IsPair: false } third, { IsPair: false } fourth])
        {
            return;
        }

        var text = $"{first.Text} {second.Text} {third.Text} {fourth.Text}";
        if (fourth.Text == second.Text)
        {
            text = $"{first.Text} {second.Text} {third.Text}";
            if (third.Text == first.Text)
            {
                text = second.Text == first.Text
                    ? first.Text
                    : $"{first.Text} {second.Text}";
            }
        }

        Write(shorthand, text);
    }

    private void WriteOverflow()
    {
        if (FindParts(CssPropertyId.Overflow) is [var x, var y] && x.Text == y.Text)
        {
            Write(CssPropertyId.Overflow, x.Text);
        }
    }

    // The old property with a single word for both parts
    private void WriteWhiteSpace()
    {
        if (FindParts(CssPropertyId.WhiteSpace) is not [var collapse, var wrapMode])
        {
            return;
        }

        var text = $"{collapse.Text} {wrapMode.Text}" switch
        {
            "collapse wrap" => "normal",
            "collapse nowrap" => "nowrap",
            "preserve wrap" => "pre-wrap",
            "preserve nowrap" => "pre",
            "preserve-breaks wrap" => "pre-line",
            "break-spaces wrap" => "break-spaces",
            _ => null,
        };
        if (text is not null)
        {
            Write(CssPropertyId.WhiteSpace, text);
        }
    }

    // The value of a property, as a possible part of a shorthand
    private sealed class Part
    {
        public string Text { get; }

        // Whether a shorthand can leave the value out.
        public bool IsUsual { get; }

        public bool IsImplicit { get; }

        // Whether the value cannot be a part of a shorthand, such as the word "inherit".
        public bool IsWholeValue { get; }

        public bool HasLayers { get; }

        public bool IsPair { get; }

        private Part(CssValue value, string usualText, bool isImplicit)
        {
            Text = Describe(value);
            IsUsual = Text == usualText;
            IsImplicit = isImplicit;
            IsWholeValue = value is CssKeywordValue { Keyword: CssValueKeyword.Inherit or CssValueKeyword.Initial or CssValueKeyword.Unset };
            HasLayers = value is CssListValue { Separator: CssListSeparator.Comma, Values.Length: > 1 };
            IsPair = value is CssPairValue && Text.Contains(' ');
        }

        public static Part Create(CssDeclaration declaration)
        {
            var usualValue = CssInitialValues.FindValue(declaration.Property);
            var value = declaration.Value is CssKeywordValue { Keyword: CssValueKeyword.Initial }
                ? usualValue ?? declaration.Value
                : declaration.Value;
            var usualText = usualValue is null
                ? ""
                : Describe(usualValue);
            return new Part(value, usualText, declaration.IsImplicit);
        }
    }
}
