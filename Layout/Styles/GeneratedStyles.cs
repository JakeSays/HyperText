using System;
using System.Runtime.CompilerServices;
using Std.Html.Css;
using Std.Html.Css.Colors;
using Std.Html.Css.Properties;
using Std.Html.Css.Syntax;
using Std.Html.Css.Values;
using Std.Html.Layout.Text;
using Std.Html.Style;
using Std.Html.Style.Environment;
using Std.Html.Style.Values;

namespace Std.Html.Layout.Styles;

// Creates the styles of boxes that are outside of every style sheet.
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

    // The style of an anonymous box. Only the inherited properties are those of the parent.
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

    // The style of a gradient that is generated content. It fills the box around it.
    public ComputedStyle CreateFillingImage(ComputedStyle parent)
    {
        const float FullPercentage = 100;
        var builder = CreateChild(parent, StyleDisplay.Inline);
        var box = builder.ChangeBox();
        box.Width = StyleLength.CreatePercentage(FullPercentage);
        box.Height = StyleLength.CreatePercentage(FullPercentage);
        return new ComputedStyle(builder);
    }

    // The style of the text that stands for a missing "summary" element
    public ComputedStyle CreateSummary(ComputedStyle parent, bool isOpen)
    {
        const string OpenName = "disclosure-open";
        const string ClosedName = "disclosure-closed";
        var builder = CreateChild(parent, StyleDisplay.Block);
        var list = builder.ChangeList();
        var markerName = isOpen
            ? OpenName
            : ClosedName;
        list.ListStyleType = new CssIdentifierValue(markerName);
        list.ListStyleImage = CssKeywordValue.Create(CssValueKeyword.None);
        return new ComputedStyle(builder);
    }

    // The style of an image that displays its alternative text. The size is that of the text unless the image has a frame.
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

    // The style of the box around a letter with the property "initial-letter". The box is a block within the line.
    public ComputedStyle CreateInitialLetterBox(ComputedStyle style)
    {
        if (!style.Box.Display.IsInline)
        {
            return style;
        }

        var builder = Copy(style);
        builder.ChangeBox().Display = StyleDisplay.InlineBlock;
        return new ComputedStyle(builder);
    }

    // The style of the letter in this box. Its size follows from the lines of the paragraph: the letter starts at the top of the capital letters
    // in the first line and ends at the baseline of the last one.
    public ComputedStyle CreateInitialLetterText(ComputedStyle box, InitialLetter letter, ComputedStyle paragraph, FontProvider fonts)
    {
        const float MaximumFontSize = 10_000;
        var style = new ComputedStyle(CreateChild(box, StyleDisplay.Inline));
        var capHeight = fonts.GetMetrics(box).CapHeight;
        if (capHeight > 0)
        {
            var paragraphMetrics = fonts.GetMetrics(paragraph);
            var height = (paragraph.GetLineHeight(paragraphMetrics).ToSingle() * (letter.Size - 1)) + paragraphMetrics.CapHeight;
            for (var fontSize = MathF.Min(height * box.Font.FontSize / capHeight, MaximumFontSize); fontSize > 1; fontSize--)
            {
                // The height of the letters is not always proportional to the size of the font. Every attempt needs its own builder, because a
                // font belongs to the properties of a finished style.
                var attempt = ChangeFontSize(style, fontSize);
                if (fonts.GetMetrics(attempt).CapHeight <= height)
                {
                    style = attempt;
                    break;
                }
            }
        }

        var metrics = fonts.GetMetrics(style);
        var builder = Copy(style);
        builder.ChangeText().LineHeight = StyleLength.CreatePixels((metrics.Ascent + metrics.Descent).ToDouble());
        return new ComputedStyle(builder);
    }

    // The style of several characters that share the place of a single one in a vertical line, and of the box around them. The box is as high as
    // a character and as wide as the line. The lines inside of it are horizontal.
    public ComputedStyle CreateCombinedText(ComputedStyle style, FontMetrics metrics)
    {
        var builder = CreateChild(style, StyleDisplay.InlineBlock);
        builder.Reset(CssPropertyId.TextCombineUpright);
        builder.Reset(CssPropertyId.TextEmphasisStyle);
        builder.Reset(CssPropertyId.TextIndent);
        builder.Reset(CssPropertyId.LetterSpacing);
        builder.Reset(CssPropertyId.WordSpacing);
        var width = StyleLength.CreatePixels((metrics.Ascent + metrics.Descent).ToDouble());
        var height = StyleLength.CreatePixels(style.Font.FontSize);
        var text = builder.ChangeText();
        text.Decorations = [];
        text.LineHeight = height;
        text.TextAlign = CssValueKeyword.Center;
        text.WordBreak = CssValueKeyword.KeepAll;
        text.WritingMode = CssValueKeyword.HorizontalTb;
        var box = builder.ChangeBox();
        box.UnicodeBidi = style.Box.UnicodeBidi;
        box.VerticalAlign = new StyleLength(CssValueKeyword.Middle);
        box.Width = width;
        box.MinWidth = width;
        box.MaxWidth = width;
        box.Height = height;
        box.MinHeight = height;
        box.MaxHeight = height;
        return new ComputedStyle(builder);
    }

    // The same text with another feature of its font
    public ComputedStyle CreateWithFontFeature(ComputedStyle style, string feature)
    {
        var builder = Copy(style);
        var value = new CssFontSettingValue(feature, CssNumericValue.Create(1, CssUnit.Number), false);
        builder.ChangeFont().FontFeatureSettings = style.Font.FontFeatureSettings is CssListValue settings
            ? new CssListValue(settings.Separator, settings.Values.Insert(0, value))
            : new CssListValue(CssListSeparator.Comma, [value]);
        return new ComputedStyle(builder);
    }

    private ComputedStyle ChangeFontSize(ComputedStyle style, float fontSize)
    {
        var builder = Copy(style);
        var font = builder.ChangeFont();
        font.FontSize = fontSize;
        font.SpecifiedSize = fontSize;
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
