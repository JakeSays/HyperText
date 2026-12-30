using System;
using HyperText.Css;
using HyperText.Dom;
using HyperText.Editing.Content;

namespace HyperText.Editing.Formats;

// Small characters above or below the line, such as an exponent
internal sealed class ScriptFormat : CharacterFormat
{
    public const string Superscript = "super";
    public const string Subscript = "sub";

    private const string PropertyName = "vertical-align";

    public static readonly ScriptFormat Instance = new();

    private ScriptFormat()
    {
    }

    public override string? FindValueIn(ContentTree tree, Element container)
    {
        foreach (var element in tree.GetInlines(container))
        {
            if (FindOwnValue(tree, element) is { } value)
            {
                return value;
            }
        }

        return null;
    }

    public override bool IsSetBy(ContentTree tree, Element element)
    {
        return FindOwnValue(tree, element) is not null;
    }

    public override bool IsPurpose(Element element)
    {
        return element.Tag is HtmlTag.Sup or HtmlTag.Sub;
    }

    public override void RemoveFrom(ContentTree tree, Element element)
    {
        const string UsualPlace = "baseline";
        StyleText.Set(element, PropertyName, null);
        if (IsSetBy(tree, element) && !IsPurpose(element))
        {
            // The place comes from a style sheet.
            StyleText.Force(element, PropertyName, UsualPlace, () => !IsSetBy(tree, element));
        }
    }

    public override void Complete(ContentTree tree, Element wrapper, string? value)
    {
        if (value is not null && FindOwnValue(tree, wrapper) != value)
        {
            StyleText.Force(wrapper, PropertyName, value, () => FindOwnValue(tree, wrapper) == value);
        }
    }

    public override Element? CreateWrapper(Document document, string? value)
    {
        return value switch
        {
            null => null,
            Superscript => document.CreateElement(HtmlTag.Sup),
            Subscript => document.CreateElement(HtmlTag.Sub),
            _ => throw new ArgumentOutOfRangeException(nameof(value), value, "The value is not defined."),
        };
    }

    private static string? FindOwnValue(ContentTree tree, Element element)
    {
        return tree.GetStyle(element).Box.VerticalAlign switch
        {
            { IsKeyword: true, Keyword: CssValueKeyword.Super } => Superscript,
            { IsKeyword: true, Keyword: CssValueKeyword.Sub } => Subscript,
            _ => null,
        };
    }
}
