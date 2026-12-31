using HyperText.Css;
using HyperText.Css.Colors;
using HyperText.Css.Values;
using HyperText.Style;
using HyperText.Style.Values;

namespace HyperText.Layout.Styles;

// The styles of the boxes that stand for an image that is not downloaded yet
internal sealed partial class GeneratedStyles
{
    // The distances in a placeholder, in CSS pixels
    public const float PlaceholderBorder = 1;
    public const float PlaceholderPadding = 2;
    public const float PlaceholderGap = 6;

    // Content that is too large starts at the edge, so that its beginning stays visible.
    private static readonly CssPairValue SafeCenter = new(CssKeywordValue.Create(CssValueKeyword.Safe), CssKeywordValue.Create(CssValueKeyword.Center));

    // The style of the box with the small picture and the text in the middle. The colors are
    // transparent, so that they are visible on every background.
    public ComputedStyle CreatePlaceholder(ComputedStyle image, bool hasFrame)
    {
        const uint BackgroundColor = 0x1A808080;
        const uint BorderColor = 0x66808080;
        var builder = CreateChild(image, new StyleDisplay(CssValueKeyword.Block, CssValueKeyword.Flex));
        ResetTextLayout(builder);
        var box = builder.ChangeBox();
        box.BoxSizing = CssValueKeyword.BorderBox;
        box.OverflowX = CssValueKeyword.Hidden;
        box.OverflowY = CssValueKeyword.Hidden;
        var flex = builder.ChangeFlex();
        flex.AlignItems = SafeCenter;
        flex.JustifyContent = SafeCenter;
        flex.ColumnGap = StyleLength.CreatePixels(PlaceholderGap * image.EffectiveZoom);
        if (hasFrame)
        {
            builder.ChangeBackground().BackgroundColor = new StyleColor(CssColor.CreateFromBytes(BackgroundColor));
            SetBorder(builder, PlaceholderBorder * image.EffectiveZoom, new StyleColor(CssColor.CreateFromBytes(BorderColor)));
            SetPadding(builder.ChangeEdge(), StyleLength.CreatePixels(PlaceholderPadding * image.EffectiveZoom));
        }

        return new ComputedStyle(builder);
    }

    // The same box inside of another one, which has the width or the height of the image
    public ComputedStyle CreatePlaceholder(ComputedStyle image, bool fillsWidth, bool fillsHeight)
    {
        var builder = Copy(CreatePlaceholder(image, true));
        var box = builder.ChangeBox();
        if (fillsWidth)
        {
            box.Width = StyleLength.CreatePercentage(FullPercentage);
        }

        if (fillsHeight)
        {
            box.Height = StyleLength.CreatePercentage(FullPercentage);
        }

        return new ComputedStyle(builder);
    }

    public ComputedStyle CreatePlaceholderIcon(ComputedStyle placeholder, float size)
    {
        var builder = CreateChild(placeholder, StyleDisplay.Block);
        var box = builder.ChangeBox();
        box.Width = StyleLength.CreatePixels(size * placeholder.EffectiveZoom);
        box.Height = StyleLength.CreatePixels(size * placeholder.EffectiveZoom);
        builder.ChangeFlex().FlexShrink = 0;
        return new ComputedStyle(builder);
    }

    // The style of the alternative text. It ends with an ellipsis after this number of lines,
    // unless the number is null.
    public ComputedStyle CreatePlaceholderText(ComputedStyle placeholder, int? lineCount)
    {
        var builder = CreateChild(placeholder, StyleDisplay.FlowRoot);
        if (lineCount is { } count)
        {
            var box = builder.ChangeBox();
            box.OriginalDisplay = new StyleDisplay(CssValueKeyword.Block, CssValueKeyword.WebkitBox);
            box.WebkitLineClamp = StyleLength.CreateNumber(count);
            box.OverflowX = CssValueKeyword.Hidden;
            box.OverflowY = CssValueKeyword.Hidden;
        }

        return new ComputedStyle(builder);
    }

    // Many messages set the height of their lines to zero around an image, and everything else here
    // is only meant for running text.
    private static void ResetTextLayout(StyleBuilder builder)
    {
        builder.Reset(CssPropertyId.LineHeight);
        builder.Reset(CssPropertyId.TextIndent);
        builder.Reset(CssPropertyId.TextWrapMode);
        builder.Reset(CssPropertyId.WhiteSpaceCollapse);
        builder.ChangeText().Decorations = [];
    }

    private static void SetBorder(StyleBuilder builder, float width, StyleColor color)
    {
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
    }

    private static void SetPadding(EdgeStyleGroup edges, StyleLength padding)
    {
        edges.PaddingTop = padding;
        edges.PaddingRight = padding;
        edges.PaddingBottom = padding;
        edges.PaddingLeft = padding;
    }
}
