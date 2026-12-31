using System.Collections.Generic;
using System.Collections.Immutable;
using HyperText.Css;
using HyperText.Css.Colors;
using HyperText.Css.Properties;
using HyperText.Css.Syntax;
using HyperText.Css.Values;
using HyperText.Dom;
using HyperText.Parsing;
using HyperText.Style.Cascade;
using HyperText.Style.Formulas;

namespace HyperText.Style.Attributes;

// Collects the declarations that old attributes stand for.
internal sealed class DeclarationBuilder
{
    private const string None = "none";

    // Attributes tolerate the same things as old style sheets, for example lengths that lack a
    // unit.
    private static readonly CssParserContext QuirksContext = new(true, true, CssParserOptions.Default);

    private static readonly ImmutableArray<CssPropertyId> BorderWidths =
    [
        CssPropertyId.BorderTopWidth,
        CssPropertyId.BorderRightWidth,
        CssPropertyId.BorderBottomWidth,
        CssPropertyId.BorderLeftWidth,
    ];

    private static readonly ImmutableArray<CssPropertyId> BorderStyles =
    [
        CssPropertyId.BorderTopStyle,
        CssPropertyId.BorderRightStyle,
        CssPropertyId.BorderBottomStyle,
        CssPropertyId.BorderLeftStyle,
    ];

    private static readonly ImmutableArray<CssPropertyId> BorderColors =
    [
        CssPropertyId.BorderTopColor,
        CssPropertyId.BorderRightColor,
        CssPropertyId.BorderBottomColor,
        CssPropertyId.BorderLeftColor,
    ];

    private readonly List<CssDeclaration> _declarations = [];
    private readonly List<FormulaLength> _formulaLengths = [];

    // The result is null if nothing was added.
    public StyleBlock? ToBlock()
    {
        return _declarations.Count == 0 && _formulaLengths.Count == 0
            ? null
            : new StyleBlock([.. _declarations], [.. _formulaLengths]);
    }

    // Reads a length with the syntax of a style sheet. Calculations are not valid in the attributes
    // of formulas.
    public static CssNumericValue? ReadLength(string text, bool allowsPercentage, bool allowsNegative)
    {
        var property = allowsNegative
            ? CssPropertyId.MarginTop
            : CssPropertyId.PaddingTop;
        var builder = new DeclarationBuilder();
        builder.AddText(property, text, CssParserContext.Default);
        return builder._declarations is [{ Value: CssNumericValue value }] && (allowsPercentage || !value.IsPercentage)
            ? value
            : null;
    }

    public void AddFormulaLength(FormulaAttribute attribute, string text, bool allowsPercentage, bool allowsNegative)
    {
        if (ReadLength(text, allowsPercentage, allowsNegative) is { } value)
        {
            _formulaLengths.Add(new FormulaLength(attribute, value));
        }
    }

    public void Add(CssPropertyId property, CssValue value)
    {
        _declarations.Add(new CssDeclaration(property, value, false));
    }

    public void Add(CssPropertyId property, CssValueKeyword keyword)
    {
        Add(property, CssKeywordValue.Create(keyword));
    }

    public void AddPixels(CssPropertyId property, double pixels)
    {
        Add(property, CssNumericValue.Create(pixels, CssUnit.Pixel));
    }

    // Adds a value that is the same text in a style sheet. Everything else is ignored.
    public void AddText(CssPropertyId property, string text)
    {
        AddText(property, text, QuirksContext);
    }

    public void AddText(CssPropertyId property, string text, CssParserContext context)
    {
        var stream = new CssTokenStream(text);
        stream.SkipWhiteSpace();
        if (!stream.IsAtEnd)
        {
            new CssDeclarationParser(stream, context).ReadValue(property, CssProperties.GetName(property), false, _declarations);
        }
    }

    // Adds a size such as "100" or "50%".
    public void AddLength(CssPropertyId property, string text, bool allowsPercentage = true, bool allowsZero = true)
    {
        if (!HtmlDimensionParser.Parse(text, out var dimension) || (dimension.Value == 0 && !allowsZero))
        {
            return;
        }

        if (dimension.Unit is HtmlDimensionUnit.Pixels)
        {
            AddPixels(property, dimension.Value);
        }
        else if (dimension.Unit is HtmlDimensionUnit.Percent && allowsPercentage)
        {
            Add(property, CssNumericValue.Create(dimension.Value, CssUnit.Percentage));
        }
    }

    // Adds a whole number of pixels.
    public void AddNumber(CssPropertyId property, string text)
    {
        if (NumberRules.ParseNonNegativeInteger(text) is { } number)
        {
            AddPixels(property, number);
        }
    }

    // Adds a color. Old attributes turn almost every text into one.
    public void AddColor(CssPropertyId property, string text)
    {
        if (LegacyColorParser.Parse(text, out var color))
        {
            Add(property, new CssColorValue(CssColor.CreateFromBytes(color.ToNumber())));
        }
    }

    public void AddBackgroundImage(string text)
    {
        var uri = AsciiWhiteSpace.Trim(text);
        if (uri.Length > 0)
        {
            Add(CssPropertyId.BackgroundImage, new CssListValue(CssListSeparator.Comma, [new CssUrlValue(uri)]));
        }
    }

    // Adds the ratio of an image, so that its place has the right size before the image is there.
    public void AddAspectRatio(string? width, string? height)
    {
        if (HtmlDimensionParser.Parse(width, out var actualWidth)
            && HtmlDimensionParser.Parse(height, out var actualHeight)
            && actualWidth.Unit is HtmlDimensionUnit.Pixels
            && actualHeight.Unit is HtmlDimensionUnit.Pixels)
        {
            AddRatio(actualWidth.Value, actualHeight.Value);
        }
    }

    public void AddRatio(double width, double height)
    {
        var ratio = new CssRatioValue(CssNumericValue.Create(width, CssUnit.Number), CssNumericValue.Create(height, CssUnit.Number));
        Add(CssPropertyId.AspectRatio, new CssListValue(CssListSeparator.Space, [CssKeywordValue.Create(CssValueKeyword.Auto), ratio]));
    }

    public void AddBorderWidth(CssValue width)
    {
        foreach (var property in BorderWidths)
        {
            Add(property, width);
        }
    }

    public void AddBorderStyle(CssValueKeyword style)
    {
        foreach (var property in BorderStyles)
        {
            Add(property, style);
        }
    }

    public void AddBorderColor(string text)
    {
        foreach (var property in BorderColors)
        {
            AddColor(property, text);
        }
    }

    public void AddBorderColor(CssValue color)
    {
        foreach (var property in BorderColors)
        {
            Add(property, color);
        }
    }

    public void AddMarker(string? type)
    {
        if (type is null)
        {
            return;
        }

        if (type is None)
        {
            Add(CssPropertyId.ListStyleType, CssValueKeyword.None);
        }
        else
        {
            Add(CssPropertyId.ListStyleType, new CssIdentifierValue(type));
        }
    }
}
