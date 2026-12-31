using System;
using System.Globalization;
using Avalonia.Automation.Peers;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Dom.Forms;
using HyperText.Dom.MathMl;
using HyperText.Dom.Svg;
using HyperText.Layout.Boxes;

namespace HyperText.Controls.Accessibility;

// The meaning that elements have because of their tag. The standard "HTML Accessibility API
// Mappings" describes it.
internal static class NativeRoles
{
    private const int MaximumLevel = 9;

    // The result is null for elements that only structure or format their content. Tables are not a
    // part of this. The box is null for an element with "display: contents".
    public static ElementRole? Find(Element element, LayoutNode? box)
    {
        switch (element)
        {
            case HyperlinkElement or SvgAnchorElement:
                return IsLink(element)
                    ? ElementRole.Link
                    : null;
            case InputElement input:
                return FindRole(input);
            case ButtonElement:
                return ElementRole.Button;
            case SelectElement select:
                return select.DisplaySize == 1
                    ? ElementRole.ComboBox
                    : ElementRole.ListBox;
            case OptionElement:
                return ElementRole.Option;
            case TextAreaElement:
                return ElementRole.TextField;
            case MeterElement or ProgressElement:
                return ElementRole.ProgressBar;
            case ImageElement or SvgRootElement:
                return ElementRole.Image;
            case MathMlElement { Name.LocalName: "math" }:
                // A formula is a single text, unless it contains links or other elements of the
                // page.
                return ContainsPageContent(element)
                    ? null
                    : ElementRole.Text;
            case HtmlElement html:
                return FindRole(html, box);
            default:
                return null;
        }
    }

    public static AutomationLandmarkType? FindLandmark(Element element)
    {
        if (element is not HtmlElement html)
        {
            return null;
        }

        switch (html.Tag)
        {
            case HtmlTag.Header:
                return IsInSection(html) || IsInMainPart(html)
                    ? null
                    : AutomationLandmarkType.Banner;
            case HtmlTag.Footer:
                return IsInSection(html) || IsInMainPart(html)
                    ? null
                    : AutomationLandmarkType.ContentInfo;
            case HtmlTag.Main:
                return AutomationLandmarkType.Main;
            case HtmlTag.Nav:
                return AutomationLandmarkType.Navigation;
            case HtmlTag.Aside:
                return IsInSection(html)
                    ? null
                    : AutomationLandmarkType.Complementary;
            case HtmlTag.Search:
                return AutomationLandmarkType.Search;
            case HtmlTag.Section:
                return AccessibleNames.HasLabel(html) || AccessibleNames.FindTitle(html) is not null
                    ? AutomationLandmarkType.Region
                    : null;
            case HtmlTag.Form:
                return AccessibleNames.HasLabel(html) || AccessibleNames.FindTitle(html) is not null
                    ? AutomationLandmarkType.Form
                    : null;
            default:
                return null;
        }
    }

    // The level of a heading. The attribute "aria-level" has more weight than the tag.
    public static int FindLevel(Element element)
    {
        const int DefaultLevel = 2;
        if (int.TryParse(element.AriaLevel, NumberStyles.Integer, CultureInfo.InvariantCulture, out var level) && level >= 1)
        {
            return Math.Min(level, MaximumLevel);
        }

        return FindTagLevel(element) ?? DefaultLevel;
    }

    public static bool IsLink(Element element)
    {
        return element is SvgAnchorElement
            ? element is SvgAnchorElement { Href: not "" }
            : element.HasAttribute(HtmlAttribute.Href);
    }

    private static bool ContainsPageContent(Element formula)
    {
        foreach (var node in formula.Descendants)
        {
            if (node is HtmlElement or SvgElement)
            {
                return true;
            }
        }

        return false;
    }

    private static int? FindTagLevel(Element element)
    {
        return (element as HtmlElement)?.Tag switch
        {
            HtmlTag.H1 => 1,
            HtmlTag.H2 => 2,
            HtmlTag.H3 => 3,
            HtmlTag.H4 => 4,
            HtmlTag.H5 => 5,
            HtmlTag.H6 => 6,
            _ => null,
        };
    }

    private static ElementRole? FindRole(HtmlElement element, LayoutNode? box)
    {
        if (FindTagLevel(element) is not null)
        {
            return ElementRole.Heading;
        }

        switch (element.Tag)
        {
            case HtmlTag.Ul:
            case HtmlTag.Ol:
            case HtmlTag.Menu:
            case HtmlTag.Dir:
            case HtmlTag.Dl:
                return ElementRole.List;
            case HtmlTag.Dt:
            case HtmlTag.Dd:
                return ElementRole.ListItem;
            case HtmlTag.Li:
                // If the list lost its meaning, the item does not have one either.
                return element.Parent is Element list && AriaRoles.FindName(list) is { } role && AriaRoles.FindRole(role) is not ElementRole.List
                    ? null
                    : ElementRole.ListItem;
            case HtmlTag.Blockquote:
                return ElementRole.Quote;
            case HtmlTag.Hr:
                return ElementRole.Separator;
            case HtmlTag.Summary:
                return element.Parent is DetailsElement
                    ? ElementRole.Summary
                    : null;
            case HtmlTag.Abbr:
            case HtmlTag.Acronym:
                return AccessibleNames.FindTitle(element) is null
                    ? null
                    : ElementRole.Text;
            case HtmlTag.Address:
            case HtmlTag.Article:
            case HtmlTag.Aside:
            case HtmlTag.Details:
            case HtmlTag.Dialog:
            case HtmlTag.Fieldset:
            case HtmlTag.Figure:
            case HtmlTag.Footer:
            case HtmlTag.Form:
            case HtmlTag.Header:
            case HtmlTag.Hgroup:
            case HtmlTag.Main:
            case HtmlTag.Nav:
            case HtmlTag.Optgroup:
            case HtmlTag.Search:
            case HtmlTag.Section:
                return ElementRole.Group;
            default:
                return FindRole(box);
        }
    }

    // An image can also come from the style, and any element can look like a list item. The place
    // for a file that we cannot display is empty.
    private static ElementRole? FindRole(LayoutNode? box)
    {
        if (box is LayoutReplaced { Content: not null })
        {
            return ElementRole.Image;
        }

        return box is LayoutBlock { IsListItem: true }
            ? ElementRole.ListItem
            : null;
    }

    private static ElementRole? FindRole(InputElement input)
    {
        switch (input.FieldKind)
        {
            case FieldKind.Hidden:
                return null;
            case FieldKind.Text:
            case FieldKind.Search:
            case FieldKind.Telephone:
            case FieldKind.Uri:
            case FieldKind.MailAddress:
            case FieldKind.Password:
            case FieldKind.Date:
            case FieldKind.Month:
            case FieldKind.Week:
            case FieldKind.Time:
            case FieldKind.LocalDateTime:
                return ElementRole.TextField;
            case FieldKind.Number:
                return ElementRole.SpinButton;
            case FieldKind.Range:
                return ElementRole.Slider;
            case FieldKind.CheckBox:
                return ElementRole.CheckBox;
            case FieldKind.RadioButton:
                return ElementRole.RadioButton;
            case FieldKind.Color:
            case FieldKind.File:
            case FieldKind.Submit:
            case FieldKind.Image:
            case FieldKind.Reset:
            case FieldKind.Button:
                return ElementRole.Button;
            default:
                throw new InvalidOperationException($"The kind {input.FieldKind} is not defined.");
        }
    }

    // The header of an article is not that of the whole message.
    private static bool IsInSection(HtmlElement element)
    {
        for (var ancestor = element.Parent; ancestor is not null; ancestor = ancestor.Parent)
        {
            if (ancestor is HtmlElement { Tag: HtmlTag.Article or HtmlTag.Aside or HtmlTag.Nav or HtmlTag.Section })
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsInMainPart(HtmlElement element)
    {
        var ancestor = element.Parent;
        while (ancestor is not null and not HtmlElement { Tag: HtmlTag.Main })
        {
            ancestor = ancestor.Parent;
        }

        return ancestor is not null;
    }
}
