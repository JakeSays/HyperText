using System;
using System.Linq;
using Std.Html.Css;
using Std.Html.Css.Properties;
using Std.Html.Css.Values;
using Std.Html.Layout.Floats;
using Std.Html.Layout.Geometry;
using Std.Html.Layout.Text;
using Std.Html.Style;
using Std.Html.Style.Values;

namespace Std.Html.Layout.Styles;

// The questions of the layout to a style, in terms of lines and blocks instead of width and height.
internal static class LayoutStyleExtensions
{
    private const float FullPercentage = 100;

    extension(ComputedStyle style)
    {
        public StyleLength LogicalWidth => style.Direction.IsHorizontal
            ? style.Box.Width
            : style.Box.Height;

        public StyleLength LogicalHeight => style.Direction.IsHorizontal
            ? style.Box.Height
            : style.Box.Width;

        public StyleLength LogicalMinWidth => style.Direction.IsHorizontal
            ? style.Box.MinWidth
            : style.Box.MinHeight;

        public StyleLength LogicalMinHeight => style.Direction.IsHorizontal
            ? style.Box.MinHeight
            : style.Box.MinWidth;

        public StyleLength LogicalMaxWidth => style.Direction.IsHorizontal
            ? style.Box.MaxWidth
            : style.Box.MaxHeight;

        public StyleLength LogicalMaxHeight => style.Direction.IsHorizontal
            ? style.Box.MaxHeight
            : style.Box.MaxWidth;

        public bool IsAbsolute => style.Box.Position is CssValueKeyword.Absolute or CssValueKeyword.Fixed;

        public bool IsFixed => style.Box.Position is CssValueKeyword.Fixed;

        public bool IsRelative => style.Box.Position is CssValueKeyword.Relative;

        // Whether absolute boxes inside relate to this one.
        public bool IsPositioned => style.Box.Position is not CssValueKeyword.Static || style.HasTransform;

        public bool HasTransform => !IsNone(style.Effect.Transform)
            || !IsNone(style.Effect.Perspective)
            || !IsNone(style.Effect.Filter)
            || !IsNone(style.Effect.BackdropFilter);

        // Whether an effect needs everything in the element at once.
        public bool HasGroupEffect => style.Effect.Opacity < 1
            || !IsNone(style.Effect.ClipPath)
            || !IsNone(style.Effect.MaskImage)
            || style.Effect.MixBlendMode is not CssValueKeyword.Normal
            || style.Effect.Isolation is CssValueKeyword.Isolate;

        public bool HasBorder => !style.Borders.IsZero;

        // Whether the box itself is visible, not only its content.
        public bool HasBoxDecoration => style.Rare.ControlAppearance is not ControlAppearance.None
            || style.HasBorder
            || style.Resolve(style.Background.BackgroundColor).Alpha > 0
            || !IsNone(style.Background.BackgroundImage)
            || !IsNone(style.Effect.BoxShadow)
            || !IsNone(style.Border.BorderImageSource)
            || style.Border.OutlineStyle is CssValueKeyword.Auto
            || (style.Border.OutlineStyle is not CssValueKeyword.None && style.Border.OutlineWidth > 0);

        public bool HasMarginOrPadding => !style.Edge.MarginTop.IsZeroPixels
            || !style.Edge.MarginRight.IsZeroPixels
            || !style.Edge.MarginBottom.IsZeroPixels
            || !style.Edge.MarginLeft.IsZeroPixels
            || !style.Edge.PaddingTop.IsZeroPixels
            || !style.Edge.PaddingRight.IsZeroPixels
            || !style.Edge.PaddingBottom.IsZeroPixels
            || !style.Edge.PaddingLeft.IsZeroPixels;

        public bool HasLineClamp => style.Box.WebkitLineClamp.Kind is StyleLengthKind.Number;

        public bool HasColumns => !style.Column.ColumnCount.IsAuto || !style.Column.ColumnWidth.IsAuto;

        // Whether there are lines in the gaps between columns or rows.
        public bool HasGapRule => HasVisibleRule(style.Column.ColumnRuleStyle) || HasVisibleRule(style.Column.RowRuleStyle);

        // A floating box that is also absolute does not float.
        public bool IsFloating => style.Box.Float is not CssValueKeyword.None && !style.IsAbsolute;

        public bool IsBorderBox => style.Box.BoxSizing is CssValueKeyword.BorderBox;

        // A ratio with the word "auto" always relates to the content.
        public bool IsBorderBoxForAspectRatio => style.IsBorderBox && style.Box.AspectRatio is CssRatioValue;

        public LogicalSize? LogicalAspectRatio => AspectRatio.Find(style.Box.AspectRatio, style.Direction);

        public bool IsScrollContainer => IsScrollable(style.Box.OverflowX) || IsScrollable(style.Box.OverflowY);

        public bool IsScrollableInline => IsScrollable(style.Direction.IsHorizontal
            ? style.Box.OverflowX
            : style.Box.OverflowY);

        public bool IsScrollableBlock => IsScrollable(style.Direction.IsHorizontal
            ? style.Box.OverflowY
            : style.Box.OverflowX);

        // Whether the user can scroll along the blocks. With "overflow: hidden", only a script could do that.
        public bool HasBlockScrollbar
        {
            get
            {
                var overflow = style.Direction.IsHorizontal
                    ? style.Box.OverflowY
                    : style.Box.OverflowX;
                return overflow is CssValueKeyword.Auto or CssValueKeyword.Scroll;
            }
        }

        // Whether content outside of the box is cut off.
        public bool HasClippedOverflow => style.Box.OverflowX is not CssValueKeyword.Visible
            || style.Box.OverflowY is not CssValueKeyword.Visible;

        public bool CollapsesSpaces => style.Text.WhiteSpaceCollapse is CssValueKeyword.Collapse or CssValueKeyword.PreserveBreaks;

        public bool PreservesSpaces => !style.CollapsesSpaces;

        public bool PreservesBreaks => style.Text.WhiteSpaceCollapse is not CssValueKeyword.Collapse;

        public bool BreaksSpaces => style.Text.WhiteSpaceCollapse is CssValueKeyword.BreakSpaces;

        public bool WrapsLines => style.Text.TextWrapMode is CssValueKeyword.Wrap;

        // Spaces at the end of a line stay there, but do not need any room.
        public bool HangsSpaces => style.PreservesSpaces && style.WrapsLines;

        public bool BreaksOnlyAfterSpaces => style.HangsSpaces || style.Text.LineBreak is CssValueKeyword.AfterWhiteSpace;

        // The letters are centered on the baseline if the lines run down.
        public bool HasCentralBaseline => style.Direction.WritingMode is CssValueKeyword.VerticalRl or CssValueKeyword.VerticalLr
            && style.Text.TextOrientation is not CssValueKeyword.Sideways;

        // The language of the document, or an empty text.
        public string Language => style.Font.WebkitLocale is CssStringValue language
            ? language.Text
            : "";

        // The line spacing of the font for "normal". Percentages and numbers relate to the size of the font, which can belong to
        // another style.
        public LayoutUnit GetLineHeight(FontMetrics metrics, float? otherFontSize = null)
        {
            var fontSize = otherFontSize ?? style.Font.FontSize;
            var lineHeight = style.Text.LineHeight;
            if (lineHeight.IsKeyword)
            {
                return metrics.LineSpacing;
            }

            if (lineHeight.Kind is not StyleLengthKind.Number)
            {
                return LayoutUnit.Round(lineHeight.ToSingle(fontSize));
            }

            // Chromium keeps the number as a percentage, which has an influence on the last digit.
            var percentage = lineHeight.Number * FullPercentage;
            return LayoutUnit.FromPixels(LayoutUnit.Round(fontSize).ToSingle() * percentage / FullPercentage);
        }

        public TextIndent TextIndent => TextIndent.Create(style.Text.TextIndent);

        public PhysicalStrut Borders => new(
            GetBorderWidth(style.Border.BorderTopWidth, style.Border.BorderTopStyle),
            GetBorderWidth(style.Border.BorderRightWidth, style.Border.BorderRightStyle),
            GetBorderWidth(style.Border.BorderBottomWidth, style.Border.BorderBottomStyle),
            GetBorderWidth(style.Border.BorderLeftWidth, style.Border.BorderLeftStyle));

        // The margins in the direction of the container
        public StyleLength GetMarginInlineStart(ComputedStyle container)
        {
            return style.GetMargin(container.Direction.Resolve(CssLogicalSide.InlineStart));
        }

        public StyleLength GetMarginInlineEnd(ComputedStyle container)
        {
            return style.GetMargin(container.Direction.Resolve(CssLogicalSide.InlineEnd));
        }

        public StyleLength GetMarginBlockStart(ComputedStyle container)
        {
            return style.GetMargin(container.Direction.Resolve(CssLogicalSide.BlockStart));
        }

        public StyleLength GetMarginBlockEnd(ComputedStyle container)
        {
            return style.GetMargin(container.Direction.Resolve(CssLogicalSide.BlockEnd));
        }

        public StyleLength GetMargin(CssLogicalSide side)
        {
            return side switch
            {
                CssLogicalSide.Top => style.Edge.MarginTop,
                CssLogicalSide.Right => style.Edge.MarginRight,
                CssLogicalSide.Bottom => style.Edge.MarginBottom,
                CssLogicalSide.Left => style.Edge.MarginLeft,
                _ => throw new ArgumentOutOfRangeException(nameof(side), side, "The side is not one of the screen."),
            };
        }

        public StyleLength GetPadding(CssLogicalSide side)
        {
            return side switch
            {
                CssLogicalSide.Top => style.Edge.PaddingTop,
                CssLogicalSide.Right => style.Edge.PaddingRight,
                CssLogicalSide.Bottom => style.Edge.PaddingBottom,
                CssLogicalSide.Left => style.Edge.PaddingLeft,
                _ => throw new ArgumentOutOfRangeException(nameof(side), side, "The side is not one of the screen."),
            };
        }

        public bool HasQuirkyMargin(CssLogicalSide side)
        {
            return style.Direction.Resolve(side) switch
            {
                CssLogicalSide.Top => style.Edge.HasQuirkyMarginTop,
                CssLogicalSide.Right => style.Edge.HasQuirkyMarginRight,
                CssLogicalSide.Bottom => style.Edge.HasQuirkyMarginBottom,
                CssLogicalSide.Left => style.Edge.HasQuirkyMarginLeft,
                _ => throw new ArgumentOutOfRangeException(nameof(side), side, "The side is not defined."),
            };
        }

        public FloatSide GetFloatSide(bool isRightToLeft)
        {
            return style.Box.Float switch
            {
                CssValueKeyword.Left => FloatSide.Left,
                CssValueKeyword.Right => FloatSide.Right,
                CssValueKeyword.InlineStart => isRightToLeft
                    ? FloatSide.Right
                    : FloatSide.Left,
                CssValueKeyword.InlineEnd => isRightToLeft
                    ? FloatSide.Left
                    : FloatSide.Right,
                _ => throw new InvalidOperationException("The box does not float."),
            };
        }

        public FloatSides GetClearSides(bool isRightToLeft)
        {
            return style.Box.Clear switch
            {
                CssValueKeyword.None => FloatSides.None,
                CssValueKeyword.Left => FloatSides.Left,
                CssValueKeyword.Right => FloatSides.Right,
                CssValueKeyword.Both => FloatSides.Both,
                CssValueKeyword.InlineStart => isRightToLeft
                    ? FloatSides.Right
                    : FloatSides.Left,
                CssValueKeyword.InlineEnd => isRightToLeft
                    ? FloatSides.Left
                    : FloatSides.Right,
                _ => throw new InvalidOperationException("The value of the property \"clear\" is not defined."),
            };
        }

        // The position of the box in its container along the lines. The word "auto" stands for the setting of the container.
        public BoxAlignment ResolveJustifySelf(ComputedStyle? container, CssValueKeyword normalPosition)
        {
            return Resolve(style.Flex.JustifySelf, container?.Flex.JustifyItems, normalPosition);
        }

        public BoxAlignment ResolveAlignSelf(ComputedStyle? container, CssValueKeyword normalPosition)
        {
            return Resolve(style.Flex.AlignSelf, container?.Flex.AlignItems, normalPosition);
        }
    }

    // A list of images counts as empty if all of them are "none".
    private static bool IsNone(CssValue value)
    {
        if (value is not CssListValue list)
        {
            return value is CssKeywordValue { Keyword: CssValueKeyword.None };
        }

        foreach (var item in list.Values)
        {
            if (!IsNone(item))
            {
                return false;
            }
        }

        return true;
    }

    // The list contains styles of lines, and functions such as "repeat(2, solid, none)".
    private static bool HasVisibleRule(CssValue value)
    {
        return value switch
        {
            CssKeywordValue keyword => keyword.Keyword is not CssValueKeyword.None and not CssValueKeyword.Hidden,
            CssListValue list => list.Values.Any(HasVisibleRule),
            CssFunctionValue { Arguments: [_, var styles] } => HasVisibleRule(styles),
            _ => throw new ArgumentException($"The value '{value}' is not the style of a line.", nameof(value)),
        };
    }

    // A border that is not drawn does not need any space.
    private static LayoutUnit GetBorderWidth(float width, CssValueKeyword lineStyle)
    {
        return lineStyle is CssValueKeyword.None or CssValueKeyword.Hidden
            ? LayoutUnit.Zero
            : LayoutUnit.FromPixels(width);
    }

    private static bool IsScrollable(CssValueKeyword overflow)
    {
        return overflow is not CssValueKeyword.Visible and not CssValueKeyword.Clip;
    }

    private static BoxAlignment Resolve(CssValue value, CssValue? containerValue, CssValueKeyword normalPosition)
    {
        var used = value is CssKeywordValue { Keyword: CssValueKeyword.Auto } && containerValue is not null
            ? containerValue
            : value;
        var alignment = BoxAlignment.Create(used);
        if (alignment.IsNormal)
        {
            return new BoxAlignment(normalPosition);
        }

        // The position next to an anchor is the center as long as anchors are not supported.
        return alignment.Position is CssValueKeyword.AnchorCenter
            ? new BoxAlignment(CssValueKeyword.Center, alignment.Overflow)
            : alignment;
    }
}
