using System;
using System.Collections.Frozen;
using System.Collections.Generic;
using Avalonia.Automation.Peers;
using HyperText.Dom;
using HyperText.Dom.Elements;

namespace HyperText.Controls.Accessibility;

// The meaning of the attribute "role".
internal static class AriaRoles
{
    private const string Separators = " \t\n\f\r";

    // The value is null for roles that a screen reader does not distinguish from normal text.
    private static readonly FrozenDictionary<string, ElementRole?> Roles = new Dictionary<string, ElementRole?>(StringComparer.OrdinalIgnoreCase)
    {
        ["alert"] = ElementRole.Group,
        ["alertdialog"] = ElementRole.Group,
        ["application"] = ElementRole.Group,
        ["article"] = ElementRole.Group,
        ["banner"] = ElementRole.Group,
        ["blockquote"] = ElementRole.Quote,
        ["button"] = ElementRole.Button,
        ["caption"] = null,
        ["cell"] = ElementRole.Cell,
        ["checkbox"] = ElementRole.CheckBox,
        ["code"] = null,
        ["columnheader"] = ElementRole.HeaderCell,
        ["combobox"] = ElementRole.ComboBox,
        ["complementary"] = ElementRole.Group,
        ["contentinfo"] = ElementRole.Group,
        ["definition"] = null,
        ["deletion"] = null,
        ["dialog"] = ElementRole.Group,
        ["directory"] = ElementRole.List,
        ["document"] = ElementRole.Group,
        ["emphasis"] = null,
        ["feed"] = ElementRole.Group,
        ["figure"] = ElementRole.Group,
        ["form"] = ElementRole.Group,
        ["generic"] = null,
        ["graphics-document"] = ElementRole.Image,
        ["graphics-object"] = ElementRole.Image,
        ["graphics-symbol"] = ElementRole.Image,
        ["grid"] = ElementRole.Table,
        ["gridcell"] = ElementRole.Cell,
        ["group"] = ElementRole.Group,
        ["heading"] = ElementRole.Heading,
        ["image"] = ElementRole.Image,
        ["img"] = ElementRole.Image,
        ["insertion"] = null,
        ["link"] = ElementRole.Link,
        ["list"] = ElementRole.List,
        ["listbox"] = ElementRole.ListBox,
        ["listitem"] = ElementRole.ListItem,
        ["log"] = ElementRole.Group,
        ["main"] = ElementRole.Group,
        ["mark"] = null,
        ["marquee"] = ElementRole.Group,
        ["math"] = null,
        ["menu"] = ElementRole.List,
        ["menubar"] = ElementRole.List,
        ["menuitem"] = ElementRole.ListItem,
        ["menuitemcheckbox"] = ElementRole.CheckBox,
        ["menuitemradio"] = ElementRole.RadioButton,
        ["meter"] = ElementRole.ProgressBar,
        ["navigation"] = ElementRole.Group,
        ["none"] = null,
        ["note"] = ElementRole.Group,
        ["option"] = ElementRole.Option,
        ["paragraph"] = null,
        ["presentation"] = null,
        ["progressbar"] = ElementRole.ProgressBar,
        ["radio"] = ElementRole.RadioButton,
        ["radiogroup"] = ElementRole.Group,
        ["region"] = ElementRole.Group,
        ["row"] = ElementRole.Row,
        ["rowgroup"] = null,
        ["rowheader"] = ElementRole.HeaderCell,
        ["scrollbar"] = ElementRole.Slider,
        ["search"] = ElementRole.Group,
        ["searchbox"] = ElementRole.TextField,
        ["separator"] = ElementRole.Separator,
        ["slider"] = ElementRole.Slider,
        ["spinbutton"] = ElementRole.SpinButton,
        ["status"] = ElementRole.Group,
        ["strong"] = null,
        ["subscript"] = null,
        ["suggestion"] = null,
        ["superscript"] = null,
        ["switch"] = ElementRole.CheckBox,
        ["tab"] = ElementRole.ListItem,
        ["table"] = ElementRole.Table,
        ["tablist"] = ElementRole.List,
        ["tabpanel"] = ElementRole.Group,
        ["term"] = null,
        ["textbox"] = ElementRole.TextField,
        ["time"] = null,
        ["timer"] = ElementRole.Group,
        ["toolbar"] = ElementRole.Group,
        ["tooltip"] = ElementRole.Group,
        ["tree"] = ElementRole.List,
        ["treegrid"] = ElementRole.Table,
        ["treeitem"] = ElementRole.ListItem,
    }.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);

    private static readonly FrozenDictionary<string, AutomationLandmarkType> Landmarks = new Dictionary<string, AutomationLandmarkType>(StringComparer.OrdinalIgnoreCase)
    {
        ["banner"] = AutomationLandmarkType.Banner,
        ["complementary"] = AutomationLandmarkType.Complementary,
        ["contentinfo"] = AutomationLandmarkType.ContentInfo,
        ["form"] = AutomationLandmarkType.Form,
        ["main"] = AutomationLandmarkType.Main,
        ["navigation"] = AutomationLandmarkType.Navigation,
        ["region"] = AutomationLandmarkType.Region,
        ["search"] = AutomationLandmarkType.Search,
    }.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);

    // The first word in the attribute that is a valid role, or null if the element has its native
    // role.
    public static string? FindName(Element element)
    {
        if (element.Role is not { Length: > 0 } text)
        {
            return null;
        }

        foreach (var range in text.AsSpan().SplitAny(Separators))
        {
            var name = text[range];
            if (!Roles.ContainsKey(name) || !HasValidContainer(element, name))
            {
                continue;
            }

            if (NeedsName(name) && !AccessibleNames.HasLabel(element) && AccessibleNames.FindTitle(element) is null)
            {
                continue;
            }

            // An element that can have the focus must have a meaning.
            return IsPresentational(name) && HasMeaning(element)
                ? null
                : name;
        }

        return null;
    }

    public static ElementRole? FindRole(string name)
    {
        return Roles[name];
    }

    public static AutomationLandmarkType? FindLandmark(string name)
    {
        return Landmarks.TryGetValue(name, out var landmark)
            ? landmark
            : null;
    }

    public static bool IsPresentational(string name)
    {
        return name.Equals("none", StringComparison.OrdinalIgnoreCase) || name.Equals("presentation", StringComparison.OrdinalIgnoreCase);
    }

    private static bool NeedsName(string name)
    {
        return name.Equals("form", StringComparison.OrdinalIgnoreCase) || name.Equals("region", StringComparison.OrdinalIgnoreCase);
    }

    // An item only makes sense inside of a list. Elements that lack a meaning can be between the
    // two.
    private static bool HasValidContainer(Element element, string name)
    {
        switch (name.ToLowerInvariant())
        {
            case "listitem":
                return HasContainer(element, "list", static parent => parent is HtmlElement { Tag: HtmlTag.Ul or HtmlTag.Ol or HtmlTag.Menu });
            case "option":
                return HasContainer(element, "listbox", static parent => parent is SelectElement);
            case "treeitem":
                return HasContainer(element, "tree", static _ => false);
            default:
                return true;
        }
    }

    private static bool HasContainer(Element element, string role, Func<Element, bool> isContainer)
    {
        for (var node = element.GetComposedParent(); node is not null; node = node.GetComposedParent())
        {
            if (node is not Element parent)
            {
                continue;
            }

            var parentRole = FindFirstName(parent.Role);
            if (isContainer(parent)
                || string.Equals(parentRole, role, StringComparison.OrdinalIgnoreCase)
                || string.Equals(parentRole, "group", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            var isTransparent = parentRole is null
                ? parent is HtmlElement { Tag: HtmlTag.Div or HtmlTag.Span }
                : Roles[parentRole] is null || string.Equals(parentRole, "treeitem", StringComparison.OrdinalIgnoreCase);
            if (!isTransparent)
            {
                return false;
            }
        }

        return false;
    }

    private static string? FindFirstName(string? text)
    {
        if (text is null)
        {
            return null;
        }

        foreach (var range in text.AsSpan().SplitAny(Separators))
        {
            if (Roles.ContainsKey(text[range]))
            {
                return text[range];
            }
        }

        return null;
    }

    private static bool HasMeaning(Element element)
    {
        return element.IsFocusable
            || AccessibleNames.HasLabel(element)
            || element.HasAttribute(HtmlAttribute.AriaDescribedby)
            || element.HasAttribute(HtmlAttribute.AriaDescription);
    }
}
