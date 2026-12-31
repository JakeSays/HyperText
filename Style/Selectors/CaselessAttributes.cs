using System.Collections.Frozen;
using System.Collections.Generic;
using HyperText.Dom;

namespace HyperText.Style.Selectors;

// The attributes of HTML for which selectors ignore the case of the value. The list is from the
// HTML Standard.
internal static class CaselessAttributes
{
    private static readonly FrozenSet<HtmlAttribute> Attributes = new HashSet<HtmlAttribute>
    {
        HtmlAttribute.Accept,
        HtmlAttribute.AcceptCharset,
        HtmlAttribute.Align,
        HtmlAttribute.Alink,
        HtmlAttribute.Axis,
        HtmlAttribute.Bgcolor,
        HtmlAttribute.Charset,
        HtmlAttribute.Checked,
        HtmlAttribute.Clear,
        HtmlAttribute.Codetype,
        HtmlAttribute.Color,
        HtmlAttribute.Compact,
        HtmlAttribute.Declare,
        HtmlAttribute.Defer,
        HtmlAttribute.Dir,
        HtmlAttribute.Direction,
        HtmlAttribute.Disabled,
        HtmlAttribute.Enctype,
        HtmlAttribute.Face,
        HtmlAttribute.Frame,
        HtmlAttribute.Hreflang,
        HtmlAttribute.HttpEquiv,
        HtmlAttribute.Lang,
        HtmlAttribute.Language,
        HtmlAttribute.Link,
        HtmlAttribute.Media,
        HtmlAttribute.Method,
        HtmlAttribute.Multiple,
        HtmlAttribute.Nohref,
        HtmlAttribute.Noresize,
        HtmlAttribute.Noshade,
        HtmlAttribute.Nowrap,
        HtmlAttribute.Readonly,
        HtmlAttribute.Rel,
        HtmlAttribute.Rev,
        HtmlAttribute.Rules,
        HtmlAttribute.Scope,
        HtmlAttribute.Scrolling,
        HtmlAttribute.Selected,
        HtmlAttribute.Shape,
        HtmlAttribute.Target,
        HtmlAttribute.Text,
        HtmlAttribute.Type,
        HtmlAttribute.Valign,
        HtmlAttribute.Valuetype,
        HtmlAttribute.Vlink,
    }.ToFrozenSet();

    public static bool Contains(HtmlAttribute attribute)
    {
        return Attributes.Contains(attribute);
    }
}
