using System;
using HyperText.Css.Values;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Editing.Content;
using HyperText.Editing.Formats;

namespace HyperText.Editing.Paragraphs;

// The bullets and numbers of a list
internal static class ListMarkers
{
    private const string PropertyName = "list-style-type";

    // The element for lists with a style
    public static HtmlTag FindTag(ListMarkerStyle style)
    {
        return style switch
        {
            ListMarkerStyle.Disc => HtmlTag.Ul,
            ListMarkerStyle.Circle => HtmlTag.Ul,
            ListMarkerStyle.Square => HtmlTag.Ul,
            ListMarkerStyle.Numbers => HtmlTag.Ol,
            ListMarkerStyle.SmallLetters => HtmlTag.Ol,
            ListMarkerStyle.CapitalLetters => HtmlTag.Ol,
            ListMarkerStyle.SmallRomanNumbers => HtmlTag.Ol,
            ListMarkerStyle.CapitalRomanNumbers => HtmlTag.Ol,
            _ => throw new ArgumentOutOfRangeException(nameof(style), style, "The style is not defined."),
        };
    }

    // The style of a list, or null if the editor does not offer it, for example Greek letters
    public static ListMarkerStyle? Find(ContentTree tree, Element list)
    {
        if (tree.GetStyle(list).List.ListStyleType is not CssIdentifierValue value)
        {
            return null;
        }

        return value.Name switch
        {
            "disc" => ListMarkerStyle.Disc,
            "circle" => ListMarkerStyle.Circle,
            "square" => ListMarkerStyle.Square,
            "decimal" => ListMarkerStyle.Numbers,
            "lower-alpha" or "lower-latin" => ListMarkerStyle.SmallLetters,
            "upper-alpha" or "upper-latin" => ListMarkerStyle.CapitalLetters,
            "lower-roman" => ListMarkerStyle.SmallRomanNumbers,
            "upper-roman" => ListMarkerStyle.CapitalRomanNumbers,
            _ => null,
        };
    }

    // Old mail programs only know the attribute, and new ones prefer the property.
    public static void Set(ContentTree tree, Element list, ListMarkerStyle style)
    {
        list.RemoveAttribute(HtmlAttribute.Type);
        StyleText.Set(list, PropertyName, null);
        foreach (var child in list.Children)
        {
            if (child is ListItemElement item)
            {
                // An item can have a marker of its own.
                item.RemoveAttribute(HtmlAttribute.Type);
                StyleText.Set(item, PropertyName, null);
            }
        }

        if (Find(tree, list) != style)
        {
            list.SetAttribute(HtmlAttribute.Type, FindType(style));
            StyleText.Set(list, PropertyName, FindName(style));
        }
    }

    private static string FindType(ListMarkerStyle style)
    {
        return style switch
        {
            ListMarkerStyle.Disc => "disc",
            ListMarkerStyle.Circle => "circle",
            ListMarkerStyle.Square => "square",
            ListMarkerStyle.Numbers => "1",
            ListMarkerStyle.SmallLetters => "a",
            ListMarkerStyle.CapitalLetters => "A",
            ListMarkerStyle.SmallRomanNumbers => "i",
            ListMarkerStyle.CapitalRomanNumbers => "I",
            _ => throw new ArgumentOutOfRangeException(nameof(style), style, "The style is not defined."),
        };
    }

    private static string FindName(ListMarkerStyle style)
    {
        return style switch
        {
            ListMarkerStyle.Disc => "disc",
            ListMarkerStyle.Circle => "circle",
            ListMarkerStyle.Square => "square",
            ListMarkerStyle.Numbers => "decimal",
            ListMarkerStyle.SmallLetters => "lower-alpha",
            ListMarkerStyle.CapitalLetters => "upper-alpha",
            ListMarkerStyle.SmallRomanNumbers => "lower-roman",
            ListMarkerStyle.CapitalRomanNumbers => "upper-roman",
            _ => throw new ArgumentOutOfRangeException(nameof(style), style, "The style is not defined."),
        };
    }
}
