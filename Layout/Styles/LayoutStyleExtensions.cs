using System;
using System.Linq;
using HyperText.Css;
using HyperText.Css.Properties;
using HyperText.Css.Values;
using HyperText.Layout.Constraints;
using HyperText.Layout.Floats;
using HyperText.Layout.Geometry;
using HyperText.Layout.Text;
using HyperText.Style;
using HyperText.Style.Values;

namespace HyperText.Layout.Styles;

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

        // Whether the margins of the content disappear at the start and at the end of a block.
        public bool TrimsStartMargins => style.Rare.MarginTrim is CssKeywordValue { Keyword: CssValueKeyword.Block or CssValueKeyword.BlockStart };

        public bool TrimsEndMargins => style.Rare.MarginTrim is CssKeywordValue { Keyword: CssValueKeyword.Block or CssValueKeyword.BlockEnd };

        // The distance of a positioned box from one of the sides of the screen
        public StyleLength FindInset(CssLogicalSide side)
        {
            return side switch
            {
                CssLogicalSide.Top => style.Box.Top,
                CssLogicalSide.Right => style.Box.Right,
                CssLogicalSide.Bottom => style.Box.Bottom,
                CssLogicalSide.Left => style.Box.Left,
                _ => throw new ArgumentOutOfRangeException(nameof(side), side, "The side is not one of the screen."),
            };
        }

        public bool IsAbsolute => style.Box.Position is CssValueKeyword.Absolute or CssValueKeyword.Fixed;

        public bool IsFixed => style.Box.Position is CssValueKeyword.Fixed;

        public bool IsRelative => style.Box.Position is CssValueKeyword.Relative;

        // Whether the element stays at an edge of the visible area. An element that lacks a
        // distance from an edge is a usual one.
        public bool IsSticky => style.Box.Position is CssValueKeyword.Sticky
            && !(style.Box.Left.IsAuto && style.Box.Right.IsAuto && style.Box.Top.IsAuto && style.Box.Bottom.IsAuto);

        // Whether a scroll container moves its content in a direction. If not, it only hides the
        // content there.
        public bool CanScroll(bool isHorizontal)
        {
            var overflow = isHorizontal
                ? style.Box.OverflowX
                : style.Box.OverflowY;
            return overflow is CssValueKeyword.Auto or CssValueKeyword.Scroll or CssValueKeyword.Hidden;
        }

        public bool IsPositioned => style.Box.Position is not CssValueKeyword.Static || WillChange.ContainsPosition(style);

        // Whether the element can have another place or shape than the layout defines. This only
        // counts for boxes.
        public bool HasTransform => !IsNone(style.Effect.Transform)
            || !IsNone(style.Effect.Translate)
            || !IsNone(style.Effect.Rotate)
            || !IsNone(style.Effect.Scale)
            || !IsNone(style.Effect.Perspective)
            || !IsNone(style.Rare.OffsetPath)
            || style.Effect.TransformStyle is CssValueKeyword.Preserve3d
            || WillChange.ContainsTransform(style);

        public bool HasFilter => !IsNone(style.Effect.Filter)
            || !IsNone(style.Effect.BackdropFilter)
            || WillChange.ContainsFilter(style);

        // Whether the pixels of a larger image stay visible, so that nothing smooths their edges.
        public bool HasSharpPixels => style.Shape.ImageRendering is CssValueKeyword.Pixelated or CssValueKeyword.CrispEdges;

        public Containment Containment => ContainmentRules.Find(style);

        // Whether the style leaves out the content of the element, although the element itself has
        // a box.
        public bool SkipsContent => style.Rare.ContentVisibility is CssValueKeyword.Hidden;

        // Whether an effect needs everything in the element at once.
        public bool HasGroupEffect => style.Effect.Opacity < 1
            || !IsNone(style.Effect.ClipPath)
            || !IsNone(style.Effect.MaskImage)
            || !IsNone(style.Effect.WebkitMaskBoxImageSource)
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

        // Whether the block has a limit for the number of its lines. This only works for an old
        // flexible box with one column, which the style engine then turns into a usual block.
        public bool HasLineClamp => style.Box.WebkitLineClamp.Kind is StyleLengthKind.Number
            && style.Box.OriginalDisplay.Inside is CssValueKeyword.WebkitBox
            && style.Box.Display.Inside is not CssValueKeyword.WebkitBox;

        // The ends of the text that lose the space above or below the letters
        public TextBoxTrims TextBoxTrims => style.Rare.TextBoxTrim switch
        {
            CssValueKeyword.None => TextBoxTrims.None,
            CssValueKeyword.TrimStart => TextBoxTrims.Start,
            CssValueKeyword.TrimEnd => TextBoxTrims.End,
            CssValueKeyword.TrimBoth => TextBoxTrims.Start | TextBoxTrims.End,
            _ => throw new InvalidOperationException("The value of the property \"text-box-trim\" is not defined."),
        };

        public bool HasColumns => !style.Column.ColumnCount.IsAuto || !style.Column.ColumnWidth.IsAuto || !style.Column.ColumnHeight.IsAuto;

        // Whether there are lines in the gaps between columns or rows.
        public bool HasGapRule => HasVisibleRule(style.Column.ColumnRuleStyle) || HasVisibleRule(style.Column.RowRuleStyle);

        // A floating box that is also absolute does not float.
        public bool IsFloating => style.Box.Float is not CssValueKeyword.None && !style.IsAbsolute;

        public bool IsBorderBox => style.Box.BoxSizing is CssValueKeyword.BorderBox;

        // A ratio with the word "auto" always relates to the content.
        public bool IsBorderBoxForAspectRatio => style.IsBorderBox && style.Box.AspectRatio is CssRatioValue;

        public LogicalSize? LogicalAspectRatio => AspectRatio.Find(style.Box.AspectRatio, style.Direction);

        public bool IsScrollContainer => IsScrollable(style.Box.OverflowX) || IsScrollable(style.Box.OverflowY);

        public bool IsScrollableInline => style.Direction.IsHorizontal
            ? IsScrollable(style.Box.OverflowX)
            : IsScrollable(style.Box.OverflowY);

        public bool IsScrollableBlock => style.Direction.IsHorizontal
            ? IsScrollable(style.Box.OverflowY)
            : IsScrollable(style.Box.OverflowX);

        // The font size in whole pixels. As in Chrome, only the rules for ruby text use it.
        public int WholeFontSize => (int)MathF.Round(style.Font.FontSize, MidpointRounding.AwayFromZero);

        // Whether the user can scroll along the blocks. With "overflow: hidden", only a script
        // could do that.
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

        // Whether the box can cut off its content. The rows of a table and their groups always show
        // everything.
        public bool CanClip => style.Box.Display.Outside
            is not (CssValueKeyword.TableRow or CssValueKeyword.TableRowGroup or CssValueKeyword.TableHeaderGroup or CssValueKeyword.TableFooterGroup);

        // Whether content outside of the box is cut off.
        public bool HasClippedOverflow => style.ClipsHorizontally || style.ClipsVertically;

        // Whether a line that is cut off ends with an ellipsis or with another text.
        public bool HasEllipsis => style.Box.TextOverflow is CssStringValue or CssKeywordValue { Keyword: CssValueKeyword.Ellipsis };

        // The same as the property before, but only for "overflow"
        public bool HidesOverflow => style.CanClip
            && (style.Box.OverflowX is not CssValueKeyword.Visible || style.Box.OverflowY is not CssValueKeyword.Visible);

        public bool ClipsHorizontally => style.CanClip
            && (style.Box.OverflowX is not CssValueKeyword.Visible || style.Containment.HasFlag(Containment.Paint));

        public bool ClipsVertically => style.CanClip
            && (style.Box.OverflowY is not CssValueKeyword.Visible || style.Containment.HasFlag(Containment.Paint));

        // Whether the user can neither select the content nor click on it, for example because of
        // the attribute "inert".
        public bool IsInert => style.User.Interactivity is CssValueKeyword.Inert;

        public bool IsSelectable => style.User.UserSelect is not CssValueKeyword.None && !style.IsInert;

        // Whether the letters of Hebrew text already have the order of the screen.
        public bool HasVisualOrder => style.User.WebkitRtlOrdering is CssValueKeyword.Visual;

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

        // Whether neighboring characters share the place of a single one in a vertical line.
        public bool CombinesCharacters => style.Text.TextCombineUpright is CssValueKeyword.All
            && style.Direction.WritingMode is CssValueKeyword.VerticalRl or CssValueKeyword.VerticalLr;

        // The language of the document, or an empty text.
        public string Language => style.Font.WebkitLocale is CssStringValue language
            ? language.Text
            : "";

        // The line spacing of the font for "normal". Percentages and numbers relate to the size of
        // the font, which can belong to another style.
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

        // The position of the box in its container along the lines. The word "auto" stands for the
        // setting of the container.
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
            return value is CssKeywordValue { Keyword: CssValueKeyword.None or CssValueKeyword.Initial };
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

        // Only absolute boxes can be next to an anchor.
        return alignment.Position is CssValueKeyword.AnchorCenter
            ? new BoxAlignment(CssValueKeyword.Center, alignment.Overflow)
            : alignment;
    }
}
