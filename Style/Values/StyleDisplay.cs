using System;
using HyperText.Css;
using HyperText.Css.Values;

namespace HyperText.Style.Values;

// The property "display" with its two sides: the role of the box in the layout around it, and the
// arrangement of its content.
internal readonly struct StyleDisplay : IEquatable<StyleDisplay>
{
    public static readonly StyleDisplay None = new(CssValueKeyword.None, CssValueKeyword.None);
    public static readonly StyleDisplay Contents = new(CssValueKeyword.Contents, CssValueKeyword.Contents);
    public static readonly StyleDisplay Block = new(CssValueKeyword.Block, CssValueKeyword.Flow);
    public static readonly StyleDisplay FlowRoot = new(CssValueKeyword.Block, CssValueKeyword.FlowRoot);
    public static readonly StyleDisplay Inline = new(CssValueKeyword.Inline, CssValueKeyword.Flow);
    public static readonly StyleDisplay InlineBlock = new(CssValueKeyword.Inline, CssValueKeyword.FlowRoot);

    // The words "block" and "inline", "none", "contents", or the name of a part of a table or of
    // ruby text.
    public CssValueKeyword Outside { get; }

    // "flow", "flow-root", "table", "flex", "grid", "math", "ruby" or "-webkit-box". For the parts
    // of a table, this is "flow".
    public CssValueKeyword Inside { get; }

    // Whether the box has a marker.
    public bool IsListItem { get; }

    public bool IsNone => Outside is CssValueKeyword.None;

    public bool IsContents => Outside is CssValueKeyword.Contents;

    public bool IsBlock => Outside is CssValueKeyword.Block;

    public bool IsInline => Outside is CssValueKeyword.Inline;

    // Whether the box is a part of a line together with its content, as text is.
    public bool IsInlineFlow => IsInline && Inside is CssValueKeyword.Flow;

    public bool IsTablePart => Outside is
        CssValueKeyword.TableRowGroup or
        CssValueKeyword.TableHeaderGroup or
        CssValueKeyword.TableFooterGroup or
        CssValueKeyword.TableRow or
        CssValueKeyword.TableCell or
        CssValueKeyword.TableColumnGroup or
        CssValueKeyword.TableColumn or
        CssValueKeyword.TableCaption;

    public StyleDisplay(CssValueKeyword outside, CssValueKeyword inside, bool isListItem = false)
    {
        Outside = outside;
        Inside = inside;
        IsListItem = isListItem;
    }

    public static StyleDisplay Create(CssValue value)
    {
        if (value is not CssListValue list)
        {
            return Create(((CssKeywordValue)value).Keyword);
        }

        // Only combinations that do not have a short form are lists, such as "inline list-item".
        var outside = CssValueKeyword.Block;
        var inside = CssValueKeyword.Flow;
        var isListItem = false;
        foreach (var item in list.Values)
        {
            switch (((CssKeywordValue)item).Keyword)
            {
                case CssValueKeyword.ListItem:
                    isListItem = true;
                    break;
                case CssValueKeyword.Inline:
                    outside = CssValueKeyword.Inline;
                    break;
                case CssValueKeyword.Block:
                    outside = CssValueKeyword.Block;
                    break;
                case var keyword:
                    inside = keyword;
                    break;
            }
        }

        return new StyleDisplay(outside, inside, isListItem);
    }

    // The value for a box that cannot be a part of a line, such as a floating one.
    public StyleDisplay ToBlock()
    {
        if (IsInline)
        {
            // An "inline-block" becomes a usual block.
            var inside = Inside is CssValueKeyword.FlowRoot && !IsListItem
                ? CssValueKeyword.Flow
                : Inside;
            return new StyleDisplay(CssValueKeyword.Block, inside, IsListItem);
        }

        return IsBlock || IsNone || IsContents
            ? this
            : Block;
    }

    // The value for a box that has to be a part of a line, such as one in ruby text.
    public StyleDisplay ToInline()
    {
        if (!IsBlock)
        {
            return this;
        }

        var inside = Inside is CssValueKeyword.Flow && !IsListItem
            ? CssValueKeyword.FlowRoot
            : Inside;
        return new StyleDisplay(CssValueKeyword.Inline, inside, IsListItem);
    }

    public CssValue ToValue()
    {
        if (IsListItem)
        {
            return CreateListItem();
        }

        var keyword = Inside switch
        {
            CssValueKeyword.Flow or CssValueKeyword.None or CssValueKeyword.Contents => Outside,
            CssValueKeyword.FlowRoot => Select(CssValueKeyword.FlowRoot, CssValueKeyword.InlineBlock),
            CssValueKeyword.Table => Select(CssValueKeyword.Table, CssValueKeyword.InlineTable),
            CssValueKeyword.Flex => Select(CssValueKeyword.Flex, CssValueKeyword.InlineFlex),
            CssValueKeyword.Grid => Select(CssValueKeyword.Grid, CssValueKeyword.InlineGrid),
            CssValueKeyword.WebkitBox => Select(CssValueKeyword.WebkitBox, CssValueKeyword.WebkitInlineBox),
            CssValueKeyword.Math => Select(CssValueKeyword.Block, CssValueKeyword.Math),
            CssValueKeyword.Ruby => Select(CssValueKeyword.Block, CssValueKeyword.Ruby),
            _ => throw new InvalidOperationException("The inside is not defined."),
        };
        var value = CssKeywordValue.Create(keyword);
        return IsBlock && Inside is CssValueKeyword.Math or CssValueKeyword.Ruby
            ? new CssListValue(CssListSeparator.Space, [value, CssKeywordValue.Create(Inside)])
            : value;
    }

    public bool Equals(StyleDisplay other)
    {
        return Outside == other.Outside && Inside == other.Inside && IsListItem == other.IsListItem;
    }

    public override bool Equals(object? obj)
    {
        return obj is StyleDisplay other && Equals(other);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Outside, Inside, IsListItem);
    }

    public override string ToString()
    {
        return ToValue().ToString();
    }

    public static bool operator ==(StyleDisplay left, StyleDisplay right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(StyleDisplay left, StyleDisplay right)
    {
        return !left.Equals(right);
    }

    private static StyleDisplay Create(CssValueKeyword keyword)
    {
        return keyword switch
        {
            CssValueKeyword.None => None,
            CssValueKeyword.Contents => Contents,
            CssValueKeyword.Block => Block,
            CssValueKeyword.Inline => Inline,
            CssValueKeyword.InlineBlock => InlineBlock,
            CssValueKeyword.FlowRoot => new StyleDisplay(CssValueKeyword.Block, CssValueKeyword.FlowRoot),
            CssValueKeyword.ListItem => new StyleDisplay(CssValueKeyword.Block, CssValueKeyword.Flow, true),
            CssValueKeyword.Table => new StyleDisplay(CssValueKeyword.Block, CssValueKeyword.Table),
            CssValueKeyword.InlineTable => new StyleDisplay(CssValueKeyword.Inline, CssValueKeyword.Table),
            CssValueKeyword.Flex or CssValueKeyword.WebkitFlex => new StyleDisplay(CssValueKeyword.Block, CssValueKeyword.Flex),
            CssValueKeyword.InlineFlex or CssValueKeyword.WebkitInlineFlex => new StyleDisplay(CssValueKeyword.Inline, CssValueKeyword.Flex),
            CssValueKeyword.Grid => new StyleDisplay(CssValueKeyword.Block, CssValueKeyword.Grid),
            CssValueKeyword.InlineGrid => new StyleDisplay(CssValueKeyword.Inline, CssValueKeyword.Grid),
            CssValueKeyword.WebkitBox => new StyleDisplay(CssValueKeyword.Block, CssValueKeyword.WebkitBox),
            CssValueKeyword.WebkitInlineBox => new StyleDisplay(CssValueKeyword.Inline, CssValueKeyword.WebkitBox),
            CssValueKeyword.Math or CssValueKeyword.Ruby => new StyleDisplay(CssValueKeyword.Inline, keyword),
            _ => new StyleDisplay(keyword, CssValueKeyword.Flow),
        };
    }

    private CssValueKeyword Select(CssValueKeyword block, CssValueKeyword inline)
    {
        return IsInline
            ? inline
            : block;
    }

    private CssValue CreateListItem()
    {
        var listItem = CssKeywordValue.Create(CssValueKeyword.ListItem);
        var hasRoot = Inside is CssValueKeyword.FlowRoot;
        return (IsInline, hasRoot) switch
        {
            (false, false) => listItem,
            (false, true) => new CssListValue(CssListSeparator.Space, [CssKeywordValue.Create(CssValueKeyword.FlowRoot), listItem]),
            (true, false) => new CssListValue(CssListSeparator.Space, [CssKeywordValue.Create(CssValueKeyword.Inline), listItem]),
            (true, true) => new CssListValue(
                CssListSeparator.Space,
                [CssKeywordValue.Create(CssValueKeyword.Inline), CssKeywordValue.Create(CssValueKeyword.FlowRoot), listItem]),
        };
    }
}
