using System;
using System.Runtime.CompilerServices;
using Std.Html.Css;
using Std.Html.Css.Colors;
using Std.Html.Css.Properties;
using Std.Html.Css.Values;
using Std.Html.Style;
using Std.Html.Style.Environment;
using Std.Html.Style.Values;

namespace Std.Html.Layout.Styles;

// Creates the styles of boxes that no style sheet describes.
internal sealed partial class GeneratedStyles
{
    private readonly StyleEnvironment _environment;
    private readonly bool _isQuirksMode;

    // The styles of anonymous blocks by those of their parents. A block keeps its style this way when its tree is updated.
    private readonly ConditionalWeakTable<ComputedStyle, ComputedStyle> _anonymousBlocks = [];

    public GeneratedStyles(StyleEnvironment environment, bool isQuirksMode)
    {
        _environment = environment;
        _isQuirksMode = isQuirksMode;
    }

    // The style of a block that surrounds the lines beside other blocks
    public ComputedStyle GetAnonymousBlock(ComputedStyle parent)
    {
        return _anonymousBlocks.GetValue(parent, style => CreateAnonymous(style, StyleDisplay.Block));
    }

    // The style of a box without an element. Only the inherited properties are those of the parent.
    public ComputedStyle CreateAnonymous(ComputedStyle parent, StyleDisplay display, CssValueKeyword? direction = null)
    {
        var builder = CreateChild(parent, display);
        builder.ChangeBox().UnicodeBidi = parent.Box.UnicodeBidi;
        if (direction is { } value && value != parent.Text.Direction)
        {
            builder.ChangeText().Direction = value;
        }

        return new ComputedStyle(builder);
    }

    // The same box with another direction of its lines and its text
    public ComputedStyle CreateWithDirection(ComputedStyle style, CssWritingDirection direction)
    {
        if (style.Direction == direction)
        {
            return style;
        }

        var builder = Copy(style);
        var text = builder.ChangeText();
        text.WritingMode = direction.WritingMode;
        text.Direction = direction.IsRightToLeft
            ? CssValueKeyword.Rtl
            : CssValueKeyword.Ltr;
        return new ComputedStyle(builder);
    }

    // The style of a marker that is a part of the text. The margins are the distances to the text.
    public ComputedStyle CreateMarker(ComputedStyle style, float startMargin, float endMargin)
    {
        var builder = Copy(style);
        var edges = builder.ChangeEdge();
        SetMargin(edges, style.Direction.Resolve(CssLogicalSide.InlineStart), startMargin);
        SetMargin(edges, style.Direction.Resolve(CssLogicalSide.InlineEnd), endMargin);
        return new ComputedStyle(builder);
    }

    // The style of the text that stands for a missing "summary" element
    public ComputedStyle CreateSummary(ComputedStyle parent, bool isOpen)
    {
        const string OpenName = "disclosure-open";
        const string ClosedName = "disclosure-closed";
        var builder = CreateChild(parent, StyleDisplay.Block);
        var list = builder.ChangeList();
        list.ListStyleType = new CssIdentifierValue(isOpen
            ? OpenName
            : ClosedName);
        list.ListStyleImage = CssKeywordValue.Create(CssValueKeyword.None);
        return new ComputedStyle(builder);
    }

    // The style of an image that displays its alternative text. Without a frame, the text decides about the size.
    public ComputedStyle CreateMissingImage(ComputedStyle style, StyleLength width, StyleLength height, bool hasFrame)
    {
        var builder = Copy(style);
        var box = builder.ChangeBox();
        box.Width = width;
        box.Height = height;
        if (!hasFrame && style.Box.Display == StyleDisplay.Inline)
        {
            box.Width = StyleLength.Auto;
            box.Height = StyleLength.Auto;
            box.AspectRatio = CssKeywordValue.Create(CssValueKeyword.Auto);
        }

        return new ComputedStyle(builder);
    }

    // The style of the frame with the size of the missing image
    public ComputedStyle CreateMissingImageFrame(ComputedStyle image, bool hasBorder)
    {
        const uint Silver = 0xFFC0C0C0;
        var builder = CreateChild(image, StyleDisplay.FlowRoot);
        var box = builder.ChangeBox();
        box.OverflowX = CssValueKeyword.Hidden;
        box.OverflowY = CssValueKeyword.Hidden;
        box.Width = image.Box.Width;
        box.Height = image.Box.Height;
        box.MaxWidth = image.Box.MaxWidth;
        box.MaxHeight = image.Box.MaxHeight;
        if (hasBorder)
        {
            box.BoxSizing = CssValueKeyword.BorderBox;
            var width = MathF.Truncate(image.EffectiveZoom);
            var color = new StyleColor(CssColor.CreateFromBytes(Silver));
            var border = builder.ChangeBorder();
            border.BorderTopWidth = width;
            border.BorderRightWidth = width;
            border.BorderBottomWidth = width;
            border.BorderLeftWidth = width;
            border.BorderTopStyle = CssValueKeyword.Solid;
            border.BorderRightStyle = CssValueKeyword.Solid;
            border.BorderBottomStyle = CssValueKeyword.Solid;
            border.BorderLeftStyle = CssValueKeyword.Solid;
            border.BorderTopColor = color;
            border.BorderRightColor = color;
            border.BorderBottomColor = color;
            border.BorderLeftColor = color;
            var padding = StyleLength.CreatePixels(image.EffectiveZoom);
            var edges = builder.ChangeEdge();
            edges.PaddingTop = padding;
            edges.PaddingRight = padding;
            edges.PaddingBottom = padding;
            edges.PaddingLeft = padding;
        }

        return new ComputedStyle(builder);
    }

    // The style of the small picture beside the alternative text
    public ComputedStyle CreateMissingImageIcon(ComputedStyle parent, float size)
    {
        var builder = CreateChild(parent, StyleDisplay.Block);
        var box = builder.ChangeBox();
        box.Float = parent.Direction.IsRightToLeft
            ? CssValueKeyword.Right
            : CssValueKeyword.Left;
        box.Width = StyleLength.CreatePixels(size * parent.EffectiveZoom);
        box.Height = StyleLength.CreatePixels(size * parent.EffectiveZoom);
        return new ComputedStyle(builder);
    }

    // The style of a text in an SVG image. Its font has the size on the screen, while the coordinates of the image are different.
    public ComputedStyle CreateSvgText(ComputedStyle style, float scale, StyleDisplay display)
    {
        const float MaximumFontSize = 10_000;
        var builder = CreateChild(style, display);
        builder.ChangeBox().UnicodeBidi = style.Box.UnicodeBidi;
        var fontSize = float.Min(style.Font.SpecifiedSize * scale, MaximumFontSize);
        if (fontSize != style.Font.FontSize)
        {
            var font = builder.ChangeFont();
            font.FontSize = fontSize;
            font.LetterSpacing = Scale(font.LetterSpacing, scale / style.EffectiveZoom);
            font.WordSpacing = Scale(font.WordSpacing, scale / style.EffectiveZoom);
        }

        return new ComputedStyle(builder);
    }

    private static StyleLength Scale(StyleLength length, float factor)
    {
        return length.Kind is StyleLengthKind.Pixels
            ? StyleLength.CreatePixels(length.Number * factor)
            : length;
    }

    private static void SetMargin(EdgeStyleGroup edges, CssLogicalSide side, float margin)
    {
        var length = StyleLength.CreatePixels(margin);
        switch (side)
        {
            case CssLogicalSide.Top:
                edges.MarginTop = length;
                break;
            case CssLogicalSide.Right:
                edges.MarginRight = length;
                break;
            case CssLogicalSide.Bottom:
                edges.MarginBottom = length;
                break;
            case CssLogicalSide.Left:
                edges.MarginLeft = length;
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(side), side, "The side does not have a margin.");
        }
    }

    private StyleBuilder CreateChild(ComputedStyle parent, StyleDisplay display)
    {
        var builder = new StyleBuilder(_environment, null, parent, ComputedStyle.Initial, null, _isQuirksMode);
        builder.ChangeBox().Display = display;
        return builder;
    }

    private StyleBuilder Copy(ComputedStyle style)
    {
        return new StyleBuilder(_environment, null, style, style, null, _isQuirksMode);
    }
}
