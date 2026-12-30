// CodeGenerator produced this file from CssLonghands.txt. Change that file and run the tool again.

using System;
using System.Diagnostics.CodeAnalysis;
using HyperText.Css;
using HyperText.Css.Values;
using HyperText.Style.Values;

namespace HyperText.Style;

internal sealed partial class ComputedStyle
{
    public BackgroundStyleGroup Background { get; private set; }

    public BorderStyleGroup Border { get; private set; }

    public BoxStyleGroup Box { get; private set; }

    public ColumnStyleGroup Column { get; private set; }

    public DecorationStyleGroup Decoration { get; private set; }

    public EdgeStyleGroup Edge { get; private set; }

    public EffectStyleGroup Effect { get; private set; }

    public FlexStyleGroup Flex { get; private set; }

    public FontStyleGroup Font { get; private set; }

    public GeometryStyleGroup Geometry { get; private set; }

    public ListStyleGroup List { get; private set; }

    public MotionStyleGroup Motion { get; private set; }

    public RareStyleGroup Rare { get; private set; }

    public ScrollStyleGroup Scroll { get; private set; }

    public ShapeStyleGroup Shape { get; private set; }

    public TextStyleGroup Text { get; private set; }

    public UserStyleGroup User { get; private set; }

    [MemberNotNull(
        nameof(Background), nameof(Border), nameof(Box), nameof(Column), nameof(Decoration), nameof(Edge),
        nameof(Effect), nameof(Flex), nameof(Font), nameof(Geometry), nameof(List), nameof(Motion), nameof(Rare),
        nameof(Scroll), nameof(Shape), nameof(Text), nameof(User))]
    private void CreateGroups()
    {
        Background = new BackgroundStyleGroup();
        Border = new BorderStyleGroup();
        Box = new BoxStyleGroup();
        Column = new ColumnStyleGroup();
        Decoration = new DecorationStyleGroup();
        Edge = new EdgeStyleGroup();
        Effect = new EffectStyleGroup();
        Flex = new FlexStyleGroup();
        Font = new FontStyleGroup();
        Geometry = new GeometryStyleGroup();
        List = new ListStyleGroup();
        Motion = new MotionStyleGroup();
        Rare = new RareStyleGroup();
        Scroll = new ScrollStyleGroup();
        Shape = new ShapeStyleGroup();
        Text = new TextStyleGroup();
        User = new UserStyleGroup();
    }

    [MemberNotNull(
        nameof(Background), nameof(Border), nameof(Box), nameof(Column), nameof(Decoration), nameof(Edge),
        nameof(Effect), nameof(Flex), nameof(Font), nameof(Geometry), nameof(List), nameof(Motion), nameof(Rare),
        nameof(Scroll), nameof(Shape), nameof(Text), nameof(User))]
    private void ShareGroups(StyleBuilder builder)
    {
        Background = builder.Background;
        Border = builder.Border;
        Box = builder.Box;
        Column = builder.Column;
        Decoration = builder.Decoration;
        Edge = builder.Edge;
        Effect = builder.Effect;
        Flex = builder.Flex;
        Font = builder.Font;
        Geometry = builder.Geometry;
        List = builder.List;
        Motion = builder.Motion;
        Rare = builder.Rare;
        Scroll = builder.Scroll;
        Shape = builder.Shape;
        Text = builder.Text;
        User = builder.User;
    }

    private StyleChange CompareGroups(ComputedStyle other)
    {
        var change = StyleChange.None;
        change = StyleChanges.Max(change, Background.Compare(other.Background));
        change = StyleChanges.Max(change, Border.Compare(other.Border));
        change = StyleChanges.Max(change, Box.Compare(other.Box));
        change = StyleChanges.Max(change, Column.Compare(other.Column));
        change = StyleChanges.Max(change, Decoration.Compare(other.Decoration));
        change = StyleChanges.Max(change, Edge.Compare(other.Edge));
        change = StyleChanges.Max(change, Effect.Compare(other.Effect));
        change = StyleChanges.Max(change, Flex.Compare(other.Flex));
        change = StyleChanges.Max(change, Font.Compare(other.Font));
        change = StyleChanges.Max(change, Geometry.Compare(other.Geometry));
        change = StyleChanges.Max(change, List.Compare(other.List));
        change = StyleChanges.Max(change, Motion.Compare(other.Motion));
        change = StyleChanges.Max(change, Rare.Compare(other.Rare));
        change = StyleChanges.Max(change, Scroll.Compare(other.Scroll));
        change = StyleChanges.Max(change, Shape.Compare(other.Shape));
        change = StyleChanges.Max(change, Text.Compare(other.Text));
        change = StyleChanges.Max(change, User.Compare(other.User));
        return change;
    }

    // The computed value as a value of the parser, for its text.
    public CssValue GetValue(CssPropertyId property)
    {
        switch (property)
        {
            case CssPropertyId.WebkitBorderHorizontalSpacing:
                return StyleValueWriter.WritePixels(List.WebkitBorderHorizontalSpacing);
            case CssPropertyId.WebkitBorderImage:
                return StyleValueWriter.WriteValue(Border.WebkitBorderImage);
            case CssPropertyId.WebkitBorderVerticalSpacing:
                return StyleValueWriter.WritePixels(List.WebkitBorderVerticalSpacing);
            case CssPropertyId.WebkitBoxAlign:
                return StyleValueWriter.WriteKeyword(Flex.WebkitBoxAlign);
            case CssPropertyId.WebkitBoxDirection:
                return StyleValueWriter.WriteKeyword(Flex.WebkitBoxDirection);
            case CssPropertyId.WebkitBoxFlex:
                return StyleValueWriter.WriteNumber(Flex.WebkitBoxFlex);
            case CssPropertyId.WebkitBoxOrdinalGroup:
                return StyleValueWriter.WriteInteger(Flex.WebkitBoxOrdinalGroup);
            case CssPropertyId.WebkitBoxOrient:
                return StyleValueWriter.WriteKeyword(Flex.WebkitBoxOrient);
            case CssPropertyId.WebkitBoxPack:
                return StyleValueWriter.WriteKeyword(Flex.WebkitBoxPack);
            case CssPropertyId.WebkitBoxReflect:
                return StyleValueWriter.WriteValue(Rare.WebkitBoxReflect);
            case CssPropertyId.WebkitFontSmoothing:
                return StyleValueWriter.WriteKeyword(Font.WebkitFontSmoothing);
            case CssPropertyId.WebkitLineClamp:
                return StyleValueWriter.WriteLength(Box.WebkitLineClamp);
            case CssPropertyId.WebkitLocale:
                return StyleValueWriter.WriteValue(Font.WebkitLocale);
            case CssPropertyId.WebkitMaskBoxImageOutset:
                return StyleValueWriter.WriteValue(Effect.WebkitMaskBoxImageOutset);
            case CssPropertyId.WebkitMaskBoxImageRepeat:
                return StyleValueWriter.WriteValue(Effect.WebkitMaskBoxImageRepeat);
            case CssPropertyId.WebkitMaskBoxImageSlice:
                return StyleValueWriter.WriteValue(Effect.WebkitMaskBoxImageSlice);
            case CssPropertyId.WebkitMaskBoxImageSource:
                return StyleValueWriter.WriteValue(Effect.WebkitMaskBoxImageSource);
            case CssPropertyId.WebkitMaskBoxImageWidth:
                return StyleValueWriter.WriteValue(Effect.WebkitMaskBoxImageWidth);
            case CssPropertyId.WebkitMaskPositionX:
                return StyleValueWriter.WriteValue(Effect.WebkitMaskPositionX);
            case CssPropertyId.WebkitMaskPositionY:
                return StyleValueWriter.WriteValue(Effect.WebkitMaskPositionY);
            case CssPropertyId.WebkitPerspectiveOriginX:
                return StyleValueWriter.WriteValue(Rare.WebkitPerspectiveOriginX);
            case CssPropertyId.WebkitPerspectiveOriginY:
                return StyleValueWriter.WriteValue(Rare.WebkitPerspectiveOriginY);
            case CssPropertyId.WebkitRtlOrdering:
                return StyleValueWriter.WriteKeyword(User.WebkitRtlOrdering);
            case CssPropertyId.WebkitTapHighlightColor:
                return StyleValueWriter.WriteColor(User.WebkitTapHighlightColor);
            case CssPropertyId.WebkitTextDecorationsInEffect:
                return StyleValueWriter.WriteLines(Text.WebkitTextDecorationsInEffect);
            case CssPropertyId.WebkitTextFillColor:
                return StyleValueWriter.WriteColor(Text.WebkitTextFillColor);
            case CssPropertyId.WebkitTextSecurity:
                return StyleValueWriter.WriteKeyword(Text.WebkitTextSecurity);
            case CssPropertyId.WebkitTextStrokeColor:
                return StyleValueWriter.WriteColor(Text.WebkitTextStrokeColor);
            case CssPropertyId.WebkitTextStrokeWidth:
                return StyleValueWriter.WritePixels(Text.WebkitTextStrokeWidth);
            case CssPropertyId.WebkitTransformOriginX:
                return StyleValueWriter.WriteValue(Rare.WebkitTransformOriginX);
            case CssPropertyId.WebkitTransformOriginY:
                return StyleValueWriter.WriteValue(Rare.WebkitTransformOriginY);
            case CssPropertyId.WebkitTransformOriginZ:
                return StyleValueWriter.WriteValue(Rare.WebkitTransformOriginZ);
            case CssPropertyId.WebkitUserDrag:
                return StyleValueWriter.WriteKeyword(Rare.WebkitUserDrag);
            case CssPropertyId.WebkitUserModify:
                return StyleValueWriter.WriteKeyword(User.WebkitUserModify);
            case CssPropertyId.AccentColor:
                return StyleValueWriter.WriteValue(User.AccentColor);
            case CssPropertyId.AlignContent:
                return StyleValueWriter.WriteValue(Flex.AlignContent);
            case CssPropertyId.AlignItems:
                return StyleValueWriter.WriteValue(Flex.AlignItems);
            case CssPropertyId.AlignSelf:
                return StyleValueWriter.WriteValue(Flex.AlignSelf);
            case CssPropertyId.AlignmentBaseline:
                return StyleValueWriter.WriteKeyword(Geometry.AlignmentBaseline);
            case CssPropertyId.AnchorName:
                return StyleValueWriter.WriteValue(Rare.AnchorName);
            case CssPropertyId.AnchorScope:
                return StyleValueWriter.WriteValue(Rare.AnchorScope);
            case CssPropertyId.AnimationComposition:
                return StyleValueWriter.WriteValue(Motion.AnimationComposition);
            case CssPropertyId.AnimationDelay:
                return StyleValueWriter.WriteValue(Motion.AnimationDelay);
            case CssPropertyId.AnimationDirection:
                return StyleValueWriter.WriteValue(Motion.AnimationDirection);
            case CssPropertyId.AnimationDuration:
                return StyleValueWriter.WriteValue(Motion.AnimationDuration);
            case CssPropertyId.AnimationFillMode:
                return StyleValueWriter.WriteValue(Motion.AnimationFillMode);
            case CssPropertyId.AnimationIterationCount:
                return StyleValueWriter.WriteValue(Motion.AnimationIterationCount);
            case CssPropertyId.AnimationName:
                return StyleValueWriter.WriteValue(Motion.AnimationName);
            case CssPropertyId.AnimationPlayState:
                return StyleValueWriter.WriteValue(Motion.AnimationPlayState);
            case CssPropertyId.AnimationRangeEnd:
                return StyleValueWriter.WriteValue(Motion.AnimationRangeEnd);
            case CssPropertyId.AnimationRangeStart:
                return StyleValueWriter.WriteValue(Motion.AnimationRangeStart);
            case CssPropertyId.AnimationTimeline:
                return StyleValueWriter.WriteValue(Motion.AnimationTimeline);
            case CssPropertyId.AnimationTimingFunction:
                return StyleValueWriter.WriteValue(Motion.AnimationTimingFunction);
            case CssPropertyId.AnimationTrigger:
                return StyleValueWriter.WriteValue(Motion.AnimationTrigger);
            case CssPropertyId.Appearance:
                return StyleValueWriter.WriteKeyword(Rare.Appearance);
            case CssPropertyId.AspectRatio:
                return StyleValueWriter.WriteValue(Box.AspectRatio);
            case CssPropertyId.BackdropFilter:
                return StyleValueWriter.WriteValue(Effect.BackdropFilter);
            case CssPropertyId.BackfaceVisibility:
                return StyleValueWriter.WriteKeyword(Effect.BackfaceVisibility);
            case CssPropertyId.BackgroundAttachment:
                return StyleValueWriter.WriteValue(Background.BackgroundAttachment);
            case CssPropertyId.BackgroundBlendMode:
                return StyleValueWriter.WriteValue(Background.BackgroundBlendMode);
            case CssPropertyId.BackgroundClip:
                return StyleValueWriter.WriteValue(Background.BackgroundClip);
            case CssPropertyId.BackgroundColor:
                return StyleValueWriter.WriteColor(Background.BackgroundColor);
            case CssPropertyId.BackgroundImage:
                return StyleValueWriter.WriteValue(Background.BackgroundImage);
            case CssPropertyId.BackgroundOrigin:
                return StyleValueWriter.WriteValue(Background.BackgroundOrigin);
            case CssPropertyId.BackgroundPositionX:
                return StyleValueWriter.WriteValue(Background.BackgroundPositionX);
            case CssPropertyId.BackgroundPositionY:
                return StyleValueWriter.WriteValue(Background.BackgroundPositionY);
            case CssPropertyId.BackgroundRepeat:
                return StyleValueWriter.WriteValue(Background.BackgroundRepeat);
            case CssPropertyId.BackgroundSize:
                return StyleValueWriter.WriteValue(Background.BackgroundSize);
            case CssPropertyId.BaselineShift:
                return StyleValueWriter.WriteLength(Geometry.BaselineShift);
            case CssPropertyId.BaselineSource:
                return StyleValueWriter.WriteKeyword(Geometry.BaselineSource);
            case CssPropertyId.BorderBottomColor:
                return StyleValueWriter.WriteColor(Border.BorderBottomColor);
            case CssPropertyId.BorderBottomLeftRadius:
                return StyleValueWriter.WriteValue(Border.BorderBottomLeftRadius);
            case CssPropertyId.BorderBottomRightRadius:
                return StyleValueWriter.WriteValue(Border.BorderBottomRightRadius);
            case CssPropertyId.BorderBottomStyle:
                return StyleValueWriter.WriteKeyword(Border.BorderBottomStyle);
            case CssPropertyId.BorderBottomWidth:
                return StyleValueWriter.WritePixels(Border.BorderBottomWidth);
            case CssPropertyId.BorderCollapse:
                return StyleValueWriter.WriteKeyword(List.BorderCollapse);
            case CssPropertyId.BorderImageOutset:
                return StyleValueWriter.WriteValue(Border.BorderImageOutset);
            case CssPropertyId.BorderImageRepeat:
                return StyleValueWriter.WriteValue(Border.BorderImageRepeat);
            case CssPropertyId.BorderImageSlice:
                return StyleValueWriter.WriteValue(Border.BorderImageSlice);
            case CssPropertyId.BorderImageSource:
                return StyleValueWriter.WriteValue(Border.BorderImageSource);
            case CssPropertyId.BorderImageWidth:
                return StyleValueWriter.WriteValue(Border.BorderImageWidth);
            case CssPropertyId.BorderLeftColor:
                return StyleValueWriter.WriteColor(Border.BorderLeftColor);
            case CssPropertyId.BorderLeftStyle:
                return StyleValueWriter.WriteKeyword(Border.BorderLeftStyle);
            case CssPropertyId.BorderLeftWidth:
                return StyleValueWriter.WritePixels(Border.BorderLeftWidth);
            case CssPropertyId.BorderRightColor:
                return StyleValueWriter.WriteColor(Border.BorderRightColor);
            case CssPropertyId.BorderRightStyle:
                return StyleValueWriter.WriteKeyword(Border.BorderRightStyle);
            case CssPropertyId.BorderRightWidth:
                return StyleValueWriter.WritePixels(Border.BorderRightWidth);
            case CssPropertyId.BorderShape:
                return StyleValueWriter.WriteValue(Border.BorderShape);
            case CssPropertyId.BorderTopColor:
                return StyleValueWriter.WriteColor(Border.BorderTopColor);
            case CssPropertyId.BorderTopLeftRadius:
                return StyleValueWriter.WriteValue(Border.BorderTopLeftRadius);
            case CssPropertyId.BorderTopRightRadius:
                return StyleValueWriter.WriteValue(Border.BorderTopRightRadius);
            case CssPropertyId.BorderTopStyle:
                return StyleValueWriter.WriteKeyword(Border.BorderTopStyle);
            case CssPropertyId.BorderTopWidth:
                return StyleValueWriter.WritePixels(Border.BorderTopWidth);
            case CssPropertyId.Bottom:
                return StyleValueWriter.WriteLength(Box.Bottom);
            case CssPropertyId.BoxDecorationBreak:
                return StyleValueWriter.WriteKeyword(Border.BoxDecorationBreak);
            case CssPropertyId.BoxShadow:
                return StyleValueWriter.WriteValue(Effect.BoxShadow);
            case CssPropertyId.BoxSizing:
                return StyleValueWriter.WriteKeyword(Box.BoxSizing);
            case CssPropertyId.BreakAfter:
                return StyleValueWriter.WriteKeyword(Column.BreakAfter);
            case CssPropertyId.BreakBefore:
                return StyleValueWriter.WriteKeyword(Column.BreakBefore);
            case CssPropertyId.BreakInside:
                return StyleValueWriter.WriteKeyword(Column.BreakInside);
            case CssPropertyId.BufferedRendering:
                return StyleValueWriter.WriteKeyword(Geometry.BufferedRendering);
            case CssPropertyId.CaptionSide:
                return StyleValueWriter.WriteKeyword(List.CaptionSide);
            case CssPropertyId.CaretAnimation:
                return StyleValueWriter.WriteKeyword(User.CaretAnimation);
            case CssPropertyId.CaretColor:
                return StyleValueWriter.WriteValue(User.CaretColor);
            case CssPropertyId.CaretShape:
                return StyleValueWriter.WriteKeyword(User.CaretShape);
            case CssPropertyId.Clear:
                return StyleValueWriter.WriteKeyword(Box.Clear);
            case CssPropertyId.Clip:
                return StyleValueWriter.WriteValue(Effect.Clip);
            case CssPropertyId.ClipPath:
                return StyleValueWriter.WriteValue(Effect.ClipPath);
            case CssPropertyId.ClipRule:
                return StyleValueWriter.WriteKeyword(Shape.ClipRule);
            case CssPropertyId.Color:
                return StyleValueWriter.WriteColor(Text.Color);
            case CssPropertyId.ColorInterpolation:
                return StyleValueWriter.WriteKeyword(Shape.ColorInterpolation);
            case CssPropertyId.ColorInterpolationFilters:
                return StyleValueWriter.WriteKeyword(Shape.ColorInterpolationFilters);
            case CssPropertyId.ColorRendering:
                return StyleValueWriter.WriteKeyword(Shape.ColorRendering);
            case CssPropertyId.ColorScheme:
                return StyleValueWriter.WriteValue(User.ColorScheme);
            case CssPropertyId.ColumnCount:
                return StyleValueWriter.WriteLength(Column.ColumnCount);
            case CssPropertyId.ColumnFill:
                return StyleValueWriter.WriteKeyword(Column.ColumnFill);
            case CssPropertyId.ColumnGap:
                return StyleValueWriter.WriteLength(Flex.ColumnGap);
            case CssPropertyId.ColumnHeight:
                return StyleValueWriter.WriteLength(Column.ColumnHeight);
            case CssPropertyId.ColumnRuleBreak:
                return StyleValueWriter.WriteKeyword(Column.ColumnRuleBreak);
            case CssPropertyId.ColumnRuleColor:
                return StyleValueWriter.WriteValue(Column.ColumnRuleColor);
            case CssPropertyId.ColumnRuleInsetCapEnd:
                return StyleValueWriter.WriteValue(Column.ColumnRuleInsetCapEnd);
            case CssPropertyId.ColumnRuleInsetCapStart:
                return StyleValueWriter.WriteValue(Column.ColumnRuleInsetCapStart);
            case CssPropertyId.ColumnRuleInsetJunctionEnd:
                return StyleValueWriter.WriteValue(Column.ColumnRuleInsetJunctionEnd);
            case CssPropertyId.ColumnRuleInsetJunctionStart:
                return StyleValueWriter.WriteValue(Column.ColumnRuleInsetJunctionStart);
            case CssPropertyId.ColumnRuleStyle:
                return StyleValueWriter.WriteValue(Column.ColumnRuleStyle);
            case CssPropertyId.ColumnRuleVisibilityItems:
                return StyleValueWriter.WriteKeyword(Column.ColumnRuleVisibilityItems);
            case CssPropertyId.ColumnRuleWidth:
                return StyleValueWriter.WriteValue(Column.ColumnRuleWidth);
            case CssPropertyId.ColumnSpan:
                return StyleValueWriter.WriteKeyword(Column.ColumnSpan);
            case CssPropertyId.ColumnWidth:
                return StyleValueWriter.WriteLength(Column.ColumnWidth);
            case CssPropertyId.ColumnWrap:
                return StyleValueWriter.WriteKeyword(Column.ColumnWrap);
            case CssPropertyId.Contain:
                return StyleValueWriter.WriteValue(Rare.Contain);
            case CssPropertyId.ContainIntrinsicHeight:
                return StyleValueWriter.WriteValue(Box.ContainIntrinsicHeight);
            case CssPropertyId.ContainIntrinsicWidth:
                return StyleValueWriter.WriteValue(Box.ContainIntrinsicWidth);
            case CssPropertyId.ContainerName:
                return StyleValueWriter.WriteValue(Rare.ContainerName);
            case CssPropertyId.ContainerType:
                return StyleValueWriter.WriteValue(Rare.ContainerType);
            case CssPropertyId.Content:
                return StyleValueWriter.WriteValue(Rare.Content);
            case CssPropertyId.ContentVisibility:
                return StyleValueWriter.WriteKeyword(Rare.ContentVisibility);
            case CssPropertyId.CornerBottomLeftShape:
                return StyleValueWriter.WriteValue(Border.CornerBottomLeftShape);
            case CssPropertyId.CornerBottomRightShape:
                return StyleValueWriter.WriteValue(Border.CornerBottomRightShape);
            case CssPropertyId.CornerTopLeftShape:
                return StyleValueWriter.WriteValue(Border.CornerTopLeftShape);
            case CssPropertyId.CornerTopRightShape:
                return StyleValueWriter.WriteValue(Border.CornerTopRightShape);
            case CssPropertyId.CounterIncrement:
                return StyleValueWriter.WriteValue(Rare.CounterIncrement);
            case CssPropertyId.CounterReset:
                return StyleValueWriter.WriteValue(Rare.CounterReset);
            case CssPropertyId.CounterSet:
                return StyleValueWriter.WriteValue(Rare.CounterSet);
            case CssPropertyId.Cursor:
                return StyleValueWriter.WriteValue(User.Cursor);
            case CssPropertyId.Cx:
                return StyleValueWriter.WriteLength(Geometry.Cx);
            case CssPropertyId.Cy:
                return StyleValueWriter.WriteLength(Geometry.Cy);
            case CssPropertyId.D:
                return StyleValueWriter.WriteValue(Geometry.D);
            case CssPropertyId.Direction:
                return StyleValueWriter.WriteKeyword(Text.Direction);
            case CssPropertyId.Display:
                return StyleValueWriter.WriteDisplay(Box.Display);
            case CssPropertyId.DominantBaseline:
                return StyleValueWriter.WriteKeyword(Shape.DominantBaseline);
            case CssPropertyId.DynamicRangeLimit:
                return StyleValueWriter.WriteValue(User.DynamicRangeLimit);
            case CssPropertyId.EmptyCells:
                return StyleValueWriter.WriteKeyword(List.EmptyCells);
            case CssPropertyId.FieldSizing:
                return StyleValueWriter.WriteKeyword(Rare.FieldSizing);
            case CssPropertyId.Fill:
                return StyleValueWriter.WriteValue(Shape.Fill);
            case CssPropertyId.FillOpacity:
                return StyleValueWriter.WriteNumber(Shape.FillOpacity);
            case CssPropertyId.FillRule:
                return StyleValueWriter.WriteKeyword(Shape.FillRule);
            case CssPropertyId.Filter:
                return StyleValueWriter.WriteValue(Effect.Filter);
            case CssPropertyId.FlexBasis:
                return StyleValueWriter.WriteLength(Flex.FlexBasis);
            case CssPropertyId.FlexDirection:
                return StyleValueWriter.WriteKeyword(Flex.FlexDirection);
            case CssPropertyId.FlexGrow:
                return StyleValueWriter.WriteNumber(Flex.FlexGrow);
            case CssPropertyId.FlexLineCount:
                return StyleValueWriter.WriteInteger(Flex.FlexLineCount);
            case CssPropertyId.FlexShrink:
                return StyleValueWriter.WriteNumber(Flex.FlexShrink);
            case CssPropertyId.FlexWrap:
                return StyleValueWriter.WriteValue(Flex.FlexWrap);
            case CssPropertyId.Float:
                return StyleValueWriter.WriteKeyword(Box.Float);
            case CssPropertyId.FloodColor:
                return StyleValueWriter.WriteColor(Geometry.FloodColor);
            case CssPropertyId.FloodOpacity:
                return StyleValueWriter.WriteNumber(Geometry.FloodOpacity);
            case CssPropertyId.FontFamily:
                return StyleValueWriter.WriteValue(Font.FontFamily);
            case CssPropertyId.FontFeatureSettings:
                return StyleValueWriter.WriteValue(Font.FontFeatureSettings);
            case CssPropertyId.FontKerning:
                return StyleValueWriter.WriteKeyword(Font.FontKerning);
            case CssPropertyId.FontLanguageOverride:
                return StyleValueWriter.WriteValue(Font.FontLanguageOverride);
            case CssPropertyId.FontOpticalSizing:
                return StyleValueWriter.WriteKeyword(Font.FontOpticalSizing);
            case CssPropertyId.FontPalette:
                return StyleValueWriter.WriteValue(Font.FontPalette);
            case CssPropertyId.FontSize:
                return StyleValueWriter.WritePixels(Font.FontSize);
            case CssPropertyId.FontSizeAdjust:
                return StyleValueWriter.WriteValue(Font.FontSizeAdjust);
            case CssPropertyId.FontStretch:
                return StyleValueWriter.WriteFontStretch(Font.FontStretch);
            case CssPropertyId.FontStyle:
                return StyleValueWriter.WriteValue(Font.FontStyle);
            case CssPropertyId.FontSynthesisSmallCaps:
                return StyleValueWriter.WriteKeyword(Font.FontSynthesisSmallCaps);
            case CssPropertyId.FontSynthesisStyle:
                return StyleValueWriter.WriteKeyword(Font.FontSynthesisStyle);
            case CssPropertyId.FontSynthesisWeight:
                return StyleValueWriter.WriteKeyword(Font.FontSynthesisWeight);
            case CssPropertyId.FontVariantAlternates:
                return StyleValueWriter.WriteValue(Font.FontVariantAlternates);
            case CssPropertyId.FontVariantCaps:
                return StyleValueWriter.WriteKeyword(Font.FontVariantCaps);
            case CssPropertyId.FontVariantEastAsian:
                return StyleValueWriter.WriteValue(Font.FontVariantEastAsian);
            case CssPropertyId.FontVariantEmoji:
                return StyleValueWriter.WriteKeyword(Font.FontVariantEmoji);
            case CssPropertyId.FontVariantLigatures:
                return StyleValueWriter.WriteValue(Font.FontVariantLigatures);
            case CssPropertyId.FontVariantNumeric:
                return StyleValueWriter.WriteValue(Font.FontVariantNumeric);
            case CssPropertyId.FontVariantPosition:
                return StyleValueWriter.WriteKeyword(Font.FontVariantPosition);
            case CssPropertyId.FontVariationSettings:
                return StyleValueWriter.WriteValue(Font.FontVariationSettings);
            case CssPropertyId.FontWeight:
                return StyleValueWriter.WriteNumber(Font.FontWeight);
            case CssPropertyId.ForcedColorAdjust:
                return StyleValueWriter.WriteKeyword(User.ForcedColorAdjust);
            case CssPropertyId.FrameSizing:
                return StyleValueWriter.WriteKeyword(Rare.FrameSizing);
            case CssPropertyId.GridAutoColumns:
                return StyleValueWriter.WriteValue(Flex.GridAutoColumns);
            case CssPropertyId.GridAutoFlow:
                return StyleValueWriter.WriteValue(Flex.GridAutoFlow);
            case CssPropertyId.GridAutoRows:
                return StyleValueWriter.WriteValue(Flex.GridAutoRows);
            case CssPropertyId.GridColumnEnd:
                return StyleValueWriter.WriteValue(Flex.GridColumnEnd);
            case CssPropertyId.GridColumnStart:
                return StyleValueWriter.WriteValue(Flex.GridColumnStart);
            case CssPropertyId.GridRowEnd:
                return StyleValueWriter.WriteValue(Flex.GridRowEnd);
            case CssPropertyId.GridRowStart:
                return StyleValueWriter.WriteValue(Flex.GridRowStart);
            case CssPropertyId.GridTemplateAreas:
                return StyleValueWriter.WriteValue(Flex.GridTemplateAreas);
            case CssPropertyId.GridTemplateColumns:
                return StyleValueWriter.WriteValue(Flex.GridTemplateColumns);
            case CssPropertyId.GridTemplateRows:
                return StyleValueWriter.WriteValue(Flex.GridTemplateRows);
            case CssPropertyId.Height:
                return StyleValueWriter.WriteLength(Box.Height);
            case CssPropertyId.HyphenateCharacter:
                return StyleValueWriter.WriteValue(Text.HyphenateCharacter);
            case CssPropertyId.HyphenateLimitChars:
                return StyleValueWriter.WriteValue(Text.HyphenateLimitChars);
            case CssPropertyId.Hyphens:
                return StyleValueWriter.WriteKeyword(Text.Hyphens);
            case CssPropertyId.ImageOrientation:
                return StyleValueWriter.WriteValue(Shape.ImageOrientation);
            case CssPropertyId.ImageRendering:
                return StyleValueWriter.WriteKeyword(Shape.ImageRendering);
            case CssPropertyId.InitialLetter:
                return StyleValueWriter.WriteValue(Rare.InitialLetter);
            case CssPropertyId.Interactivity:
                return StyleValueWriter.WriteKeyword(User.Interactivity);
            case CssPropertyId.InterestDelayEnd:
                return StyleValueWriter.WriteValue(Rare.InterestDelayEnd);
            case CssPropertyId.InterestDelayStart:
                return StyleValueWriter.WriteValue(Rare.InterestDelayStart);
            case CssPropertyId.InterpolateSize:
                return StyleValueWriter.WriteKeyword(User.InterpolateSize);
            case CssPropertyId.Isolation:
                return StyleValueWriter.WriteKeyword(Effect.Isolation);
            case CssPropertyId.JustifyContent:
                return StyleValueWriter.WriteValue(Flex.JustifyContent);
            case CssPropertyId.JustifyItems:
                return StyleValueWriter.WriteValue(Flex.JustifyItems);
            case CssPropertyId.JustifySelf:
                return StyleValueWriter.WriteValue(Flex.JustifySelf);
            case CssPropertyId.Left:
                return StyleValueWriter.WriteLength(Box.Left);
            case CssPropertyId.LetterSpacing:
                return StyleValueWriter.WriteLength(Font.LetterSpacing);
            case CssPropertyId.LightingColor:
                return StyleValueWriter.WriteColor(Geometry.LightingColor);
            case CssPropertyId.LineBreak:
                return StyleValueWriter.WriteKeyword(Text.LineBreak);
            case CssPropertyId.LineHeight:
                return StyleValueWriter.WriteLength(Text.LineHeight);
            case CssPropertyId.ListStyleImage:
                return StyleValueWriter.WriteValue(List.ListStyleImage);
            case CssPropertyId.ListStylePosition:
                return StyleValueWriter.WriteKeyword(List.ListStylePosition);
            case CssPropertyId.ListStyleType:
                return StyleValueWriter.WriteValue(List.ListStyleType);
            case CssPropertyId.MarginBottom:
                return StyleValueWriter.WriteLength(Edge.MarginBottom);
            case CssPropertyId.MarginLeft:
                return StyleValueWriter.WriteLength(Edge.MarginLeft);
            case CssPropertyId.MarginRight:
                return StyleValueWriter.WriteLength(Edge.MarginRight);
            case CssPropertyId.MarginTop:
                return StyleValueWriter.WriteLength(Edge.MarginTop);
            case CssPropertyId.MarginTrim:
                return StyleValueWriter.WriteValue(Rare.MarginTrim);
            case CssPropertyId.MarkerEnd:
                return StyleValueWriter.WriteValue(Shape.MarkerEnd);
            case CssPropertyId.MarkerMid:
                return StyleValueWriter.WriteValue(Shape.MarkerMid);
            case CssPropertyId.MarkerStart:
                return StyleValueWriter.WriteValue(Shape.MarkerStart);
            case CssPropertyId.MaskClip:
                return StyleValueWriter.WriteValue(Effect.MaskClip);
            case CssPropertyId.MaskComposite:
                return StyleValueWriter.WriteValue(Effect.MaskComposite);
            case CssPropertyId.MaskImage:
                return StyleValueWriter.WriteValue(Effect.MaskImage);
            case CssPropertyId.MaskMode:
                return StyleValueWriter.WriteValue(Effect.MaskMode);
            case CssPropertyId.MaskOrigin:
                return StyleValueWriter.WriteValue(Effect.MaskOrigin);
            case CssPropertyId.MaskRepeat:
                return StyleValueWriter.WriteValue(Effect.MaskRepeat);
            case CssPropertyId.MaskSize:
                return StyleValueWriter.WriteValue(Effect.MaskSize);
            case CssPropertyId.MaskType:
                return StyleValueWriter.WriteKeyword(Effect.MaskType);
            case CssPropertyId.MathDepth:
                return StyleValueWriter.WriteInteger(User.MathDepth);
            case CssPropertyId.MathShift:
                return StyleValueWriter.WriteKeyword(User.MathShift);
            case CssPropertyId.MathStyle:
                return StyleValueWriter.WriteKeyword(User.MathStyle);
            case CssPropertyId.MaxHeight:
                return StyleValueWriter.WriteLength(Box.MaxHeight);
            case CssPropertyId.MaxWidth:
                return StyleValueWriter.WriteLength(Box.MaxWidth);
            case CssPropertyId.MinHeight:
                return StyleValueWriter.WriteLength(Box.MinHeight);
            case CssPropertyId.MinWidth:
                return StyleValueWriter.WriteLength(Box.MinWidth);
            case CssPropertyId.MixBlendMode:
                return StyleValueWriter.WriteKeyword(Effect.MixBlendMode);
            case CssPropertyId.ObjectFit:
                return StyleValueWriter.WriteKeyword(Effect.ObjectFit);
            case CssPropertyId.ObjectPosition:
                return StyleValueWriter.WriteValue(Effect.ObjectPosition);
            case CssPropertyId.ObjectViewBox:
                return StyleValueWriter.WriteValue(Effect.ObjectViewBox);
            case CssPropertyId.OffsetAnchor:
                return StyleValueWriter.WriteValue(Rare.OffsetAnchor);
            case CssPropertyId.OffsetDistance:
                return StyleValueWriter.WriteValue(Rare.OffsetDistance);
            case CssPropertyId.OffsetPath:
                return StyleValueWriter.WriteValue(Rare.OffsetPath);
            case CssPropertyId.OffsetPosition:
                return StyleValueWriter.WriteValue(Rare.OffsetPosition);
            case CssPropertyId.OffsetRotate:
                return StyleValueWriter.WriteValue(Rare.OffsetRotate);
            case CssPropertyId.Opacity:
                return StyleValueWriter.WriteNumber(Effect.Opacity);
            case CssPropertyId.Order:
                return StyleValueWriter.WriteInteger(Flex.Order);
            case CssPropertyId.Orphans:
                return StyleValueWriter.WriteInteger(List.Orphans);
            case CssPropertyId.OutlineColor:
                return StyleValueWriter.WriteColor(Border.OutlineColor);
            case CssPropertyId.OutlineOffset:
                return StyleValueWriter.WritePixels(Border.OutlineOffset);
            case CssPropertyId.OutlineStyle:
                return StyleValueWriter.WriteKeyword(Border.OutlineStyle);
            case CssPropertyId.OutlineWidth:
                return StyleValueWriter.WritePixels(Border.OutlineWidth);
            case CssPropertyId.OverflowAnchor:
                return StyleValueWriter.WriteKeyword(Scroll.OverflowAnchor);
            case CssPropertyId.OverflowClipMargin:
                return StyleValueWriter.WriteValue(Scroll.OverflowClipMargin);
            case CssPropertyId.OverflowWrap:
                return StyleValueWriter.WriteKeyword(Text.OverflowWrap);
            case CssPropertyId.OverflowX:
                return StyleValueWriter.WriteKeyword(Box.OverflowX);
            case CssPropertyId.OverflowY:
                return StyleValueWriter.WriteKeyword(Box.OverflowY);
            case CssPropertyId.Overlay:
                return StyleValueWriter.WriteKeyword(Rare.Overlay);
            case CssPropertyId.OverscrollBehaviorX:
                return StyleValueWriter.WriteKeyword(Scroll.OverscrollBehaviorX);
            case CssPropertyId.OverscrollBehaviorY:
                return StyleValueWriter.WriteKeyword(Scroll.OverscrollBehaviorY);
            case CssPropertyId.PaddingBottom:
                return StyleValueWriter.WriteLength(Edge.PaddingBottom);
            case CssPropertyId.PaddingLeft:
                return StyleValueWriter.WriteLength(Edge.PaddingLeft);
            case CssPropertyId.PaddingRight:
                return StyleValueWriter.WriteLength(Edge.PaddingRight);
            case CssPropertyId.PaddingTop:
                return StyleValueWriter.WriteLength(Edge.PaddingTop);
            case CssPropertyId.Page:
                return StyleValueWriter.WriteValue(Column.Page);
            case CssPropertyId.PageMarginSafety:
                return StyleValueWriter.WriteKeyword(Column.PageMarginSafety);
            case CssPropertyId.PageOrientation:
                return StyleValueWriter.WriteKeyword(Column.PageOrientation);
            case CssPropertyId.PaintOrder:
                return StyleValueWriter.WriteValue(Shape.PaintOrder);
            case CssPropertyId.Perspective:
                return StyleValueWriter.WriteValue(Effect.Perspective);
            case CssPropertyId.PerspectiveOrigin:
                return StyleValueWriter.WriteValue(Effect.PerspectiveOrigin);
            case CssPropertyId.PointerEvents:
                return StyleValueWriter.WriteKeyword(User.PointerEvents);
            case CssPropertyId.Position:
                return StyleValueWriter.WriteKeyword(Box.Position);
            case CssPropertyId.PositionAnchor:
                return StyleValueWriter.WriteValue(Rare.PositionAnchor);
            case CssPropertyId.PositionArea:
                return StyleValueWriter.WriteValue(Rare.PositionArea);
            case CssPropertyId.PositionTryFallbacks:
                return StyleValueWriter.WriteValue(Rare.PositionTryFallbacks);
            case CssPropertyId.PositionTryOrder:
                return StyleValueWriter.WriteKeyword(Rare.PositionTryOrder);
            case CssPropertyId.PositionVisibility:
                return StyleValueWriter.WriteValue(Rare.PositionVisibility);
            case CssPropertyId.PrintColorAdjust:
                return StyleValueWriter.WriteKeyword(User.PrintColorAdjust);
            case CssPropertyId.Quotes:
                return StyleValueWriter.WriteValue(List.Quotes);
            case CssPropertyId.R:
                return StyleValueWriter.WriteLength(Geometry.R);
            case CssPropertyId.ReadingFlow:
                return StyleValueWriter.WriteKeyword(Rare.ReadingFlow);
            case CssPropertyId.ReadingOrder:
                return StyleValueWriter.WriteInteger(Rare.ReadingOrder);
            case CssPropertyId.Resize:
                return StyleValueWriter.WriteKeyword(Rare.Resize);
            case CssPropertyId.Right:
                return StyleValueWriter.WriteLength(Box.Right);
            case CssPropertyId.Rotate:
                return StyleValueWriter.WriteValue(Effect.Rotate);
            case CssPropertyId.RowGap:
                return StyleValueWriter.WriteLength(Flex.RowGap);
            case CssPropertyId.RowRuleBreak:
                return StyleValueWriter.WriteKeyword(Column.RowRuleBreak);
            case CssPropertyId.RowRuleColor:
                return StyleValueWriter.WriteValue(Column.RowRuleColor);
            case CssPropertyId.RowRuleInsetCapEnd:
                return StyleValueWriter.WriteValue(Column.RowRuleInsetCapEnd);
            case CssPropertyId.RowRuleInsetCapStart:
                return StyleValueWriter.WriteValue(Column.RowRuleInsetCapStart);
            case CssPropertyId.RowRuleInsetJunctionEnd:
                return StyleValueWriter.WriteValue(Column.RowRuleInsetJunctionEnd);
            case CssPropertyId.RowRuleInsetJunctionStart:
                return StyleValueWriter.WriteValue(Column.RowRuleInsetJunctionStart);
            case CssPropertyId.RowRuleStyle:
                return StyleValueWriter.WriteValue(Column.RowRuleStyle);
            case CssPropertyId.RowRuleVisibilityItems:
                return StyleValueWriter.WriteKeyword(Column.RowRuleVisibilityItems);
            case CssPropertyId.RowRuleWidth:
                return StyleValueWriter.WriteValue(Column.RowRuleWidth);
            case CssPropertyId.RubyAlign:
                return StyleValueWriter.WriteKeyword(Text.RubyAlign);
            case CssPropertyId.RubyOverhang:
                return StyleValueWriter.WriteValue(Text.RubyOverhang);
            case CssPropertyId.RubyPosition:
                return StyleValueWriter.WriteValue(Text.RubyPosition);
            case CssPropertyId.RuleOverlap:
                return StyleValueWriter.WriteKeyword(Column.RuleOverlap);
            case CssPropertyId.Rx:
                return StyleValueWriter.WriteLength(Geometry.Rx);
            case CssPropertyId.Ry:
                return StyleValueWriter.WriteLength(Geometry.Ry);
            case CssPropertyId.Scale:
                return StyleValueWriter.WriteValue(Effect.Scale);
            case CssPropertyId.ScrollAxisLock:
                return StyleValueWriter.WriteKeyword(Scroll.ScrollAxisLock);
            case CssPropertyId.ScrollBehavior:
                return StyleValueWriter.WriteKeyword(Scroll.ScrollBehavior);
            case CssPropertyId.ScrollInitialTarget:
                return StyleValueWriter.WriteKeyword(Scroll.ScrollInitialTarget);
            case CssPropertyId.ScrollMarginBottom:
                return StyleValueWriter.WritePixels(Scroll.ScrollMarginBottom);
            case CssPropertyId.ScrollMarginLeft:
                return StyleValueWriter.WritePixels(Scroll.ScrollMarginLeft);
            case CssPropertyId.ScrollMarginRight:
                return StyleValueWriter.WritePixels(Scroll.ScrollMarginRight);
            case CssPropertyId.ScrollMarginTop:
                return StyleValueWriter.WritePixels(Scroll.ScrollMarginTop);
            case CssPropertyId.ScrollMarkerGroup:
                return StyleValueWriter.WriteValue(Scroll.ScrollMarkerGroup);
            case CssPropertyId.ScrollPaddingBottom:
                return StyleValueWriter.WriteLength(Scroll.ScrollPaddingBottom);
            case CssPropertyId.ScrollPaddingLeft:
                return StyleValueWriter.WriteLength(Scroll.ScrollPaddingLeft);
            case CssPropertyId.ScrollPaddingRight:
                return StyleValueWriter.WriteLength(Scroll.ScrollPaddingRight);
            case CssPropertyId.ScrollPaddingTop:
                return StyleValueWriter.WriteLength(Scroll.ScrollPaddingTop);
            case CssPropertyId.ScrollSnapAlign:
                return StyleValueWriter.WriteValue(Scroll.ScrollSnapAlign);
            case CssPropertyId.ScrollSnapStop:
                return StyleValueWriter.WriteKeyword(Scroll.ScrollSnapStop);
            case CssPropertyId.ScrollSnapType:
                return StyleValueWriter.WriteValue(Scroll.ScrollSnapType);
            case CssPropertyId.ScrollTargetGroup:
                return StyleValueWriter.WriteKeyword(Scroll.ScrollTargetGroup);
            case CssPropertyId.ScrollTimelineAxis:
                return StyleValueWriter.WriteValue(Scroll.ScrollTimelineAxis);
            case CssPropertyId.ScrollTimelineName:
                return StyleValueWriter.WriteValue(Scroll.ScrollTimelineName);
            case CssPropertyId.ScrollbarColor:
                return StyleValueWriter.WriteValue(User.ScrollbarColor);
            case CssPropertyId.ScrollbarGutter:
                return StyleValueWriter.WriteValue(Scroll.ScrollbarGutter);
            case CssPropertyId.ScrollbarWidth:
                return StyleValueWriter.WriteKeyword(Scroll.ScrollbarWidth);
            case CssPropertyId.ShapeImageThreshold:
                return StyleValueWriter.WriteNumber(Rare.ShapeImageThreshold);
            case CssPropertyId.ShapeMargin:
                return StyleValueWriter.WriteValue(Rare.ShapeMargin);
            case CssPropertyId.ShapeOutside:
                return StyleValueWriter.WriteValue(Rare.ShapeOutside);
            case CssPropertyId.ShapeRendering:
                return StyleValueWriter.WriteKeyword(Shape.ShapeRendering);
            case CssPropertyId.Size:
                return StyleValueWriter.WriteValue(Column.Size);
            case CssPropertyId.Speak:
                return StyleValueWriter.WriteKeyword(User.Speak);
            case CssPropertyId.StopColor:
                return StyleValueWriter.WriteColor(Geometry.StopColor);
            case CssPropertyId.StopOpacity:
                return StyleValueWriter.WriteNumber(Geometry.StopOpacity);
            case CssPropertyId.Stroke:
                return StyleValueWriter.WriteValue(Shape.Stroke);
            case CssPropertyId.StrokeDasharray:
                return StyleValueWriter.WriteValue(Shape.StrokeDasharray);
            case CssPropertyId.StrokeDashoffset:
                return StyleValueWriter.WriteLength(Shape.StrokeDashoffset);
            case CssPropertyId.StrokeLinecap:
                return StyleValueWriter.WriteKeyword(Shape.StrokeLinecap);
            case CssPropertyId.StrokeLinejoin:
                return StyleValueWriter.WriteKeyword(Shape.StrokeLinejoin);
            case CssPropertyId.StrokeMiterlimit:
                return StyleValueWriter.WriteNumber(Shape.StrokeMiterlimit);
            case CssPropertyId.StrokeOpacity:
                return StyleValueWriter.WriteNumber(Shape.StrokeOpacity);
            case CssPropertyId.StrokeWidth:
                return StyleValueWriter.WriteLength(Shape.StrokeWidth);
            case CssPropertyId.TabSize:
                return StyleValueWriter.WriteLength(Text.TabSize);
            case CssPropertyId.TableLayout:
                return StyleValueWriter.WriteKeyword(Box.TableLayout);
            case CssPropertyId.TextAlign:
                return StyleValueWriter.WriteKeyword(Text.TextAlign);
            case CssPropertyId.TextAlignLast:
                return StyleValueWriter.WriteKeyword(Text.TextAlignLast);
            case CssPropertyId.TextAnchor:
                return StyleValueWriter.WriteKeyword(Shape.TextAnchor);
            case CssPropertyId.TextAutospace:
                return StyleValueWriter.WriteKeyword(Text.TextAutospace);
            case CssPropertyId.TextBoxEdge:
                return StyleValueWriter.WriteValue(Text.TextBoxEdge);
            case CssPropertyId.TextBoxTrim:
                return StyleValueWriter.WriteKeyword(Rare.TextBoxTrim);
            case CssPropertyId.TextCombineUpright:
                return StyleValueWriter.WriteKeyword(Text.TextCombineUpright);
            case CssPropertyId.TextDecorationColor:
                return StyleValueWriter.WriteColor(Decoration.TextDecorationColor);
            case CssPropertyId.TextDecorationInset:
                return StyleValueWriter.WriteValue(Decoration.TextDecorationInset);
            case CssPropertyId.TextDecorationLine:
                return StyleValueWriter.WriteLines(Decoration.TextDecorationLine);
            case CssPropertyId.TextDecorationSkipInk:
                return StyleValueWriter.WriteKeyword(Text.TextDecorationSkipInk);
            case CssPropertyId.TextDecorationStyle:
                return StyleValueWriter.WriteKeyword(Decoration.TextDecorationStyle);
            case CssPropertyId.TextDecorationThickness:
                return StyleValueWriter.WriteLength(Decoration.TextDecorationThickness);
            case CssPropertyId.TextEmphasisColor:
                return StyleValueWriter.WriteColor(Text.TextEmphasisColor);
            case CssPropertyId.TextEmphasisPosition:
                return StyleValueWriter.WriteValue(Text.TextEmphasisPosition);
            case CssPropertyId.TextEmphasisStyle:
                return StyleValueWriter.WriteValue(Text.TextEmphasisStyle);
            case CssPropertyId.TextFit:
                return StyleValueWriter.WriteValue(Text.TextFit);
            case CssPropertyId.TextIndent:
                return StyleValueWriter.WriteValue(Text.TextIndent);
            case CssPropertyId.TextJustify:
                return StyleValueWriter.WriteKeyword(Text.TextJustify);
            case CssPropertyId.TextOrientation:
                return StyleValueWriter.WriteKeyword(Text.TextOrientation);
            case CssPropertyId.TextOverflow:
                return StyleValueWriter.WriteValue(Box.TextOverflow);
            case CssPropertyId.TextRendering:
                return StyleValueWriter.WriteKeyword(Font.TextRendering);
            case CssPropertyId.TextShadow:
                return StyleValueWriter.WriteValue(Text.TextShadow);
            case CssPropertyId.TextSizeAdjust:
                return StyleValueWriter.WriteLength(Font.TextSizeAdjust);
            case CssPropertyId.TextSpacingTrim:
                return StyleValueWriter.WriteKeyword(Font.TextSpacingTrim);
            case CssPropertyId.TextTransform:
                return StyleValueWriter.WriteKeyword(Text.TextTransform);
            case CssPropertyId.TextUnderlineOffset:
                return StyleValueWriter.WriteLength(Text.TextUnderlineOffset);
            case CssPropertyId.TextUnderlinePosition:
                return StyleValueWriter.WriteValue(Text.TextUnderlinePosition);
            case CssPropertyId.TextWrapMode:
                return StyleValueWriter.WriteKeyword(Text.TextWrapMode);
            case CssPropertyId.TextWrapStyle:
                return StyleValueWriter.WriteKeyword(Text.TextWrapStyle);
            case CssPropertyId.TimelineScope:
                return StyleValueWriter.WriteValue(Motion.TimelineScope);
            case CssPropertyId.TimelineTriggerActivationRangeEnd:
                return StyleValueWriter.WriteValue(Motion.TimelineTriggerActivationRangeEnd);
            case CssPropertyId.TimelineTriggerActivationRangeStart:
                return StyleValueWriter.WriteValue(Motion.TimelineTriggerActivationRangeStart);
            case CssPropertyId.TimelineTriggerActiveRangeEnd:
                return StyleValueWriter.WriteValue(Motion.TimelineTriggerActiveRangeEnd);
            case CssPropertyId.TimelineTriggerActiveRangeStart:
                return StyleValueWriter.WriteValue(Motion.TimelineTriggerActiveRangeStart);
            case CssPropertyId.TimelineTriggerName:
                return StyleValueWriter.WriteValue(Motion.TimelineTriggerName);
            case CssPropertyId.TimelineTriggerSource:
                return StyleValueWriter.WriteValue(Motion.TimelineTriggerSource);
            case CssPropertyId.Top:
                return StyleValueWriter.WriteLength(Box.Top);
            case CssPropertyId.TouchAction:
                return StyleValueWriter.WriteValue(Rare.TouchAction);
            case CssPropertyId.Transform:
                return StyleValueWriter.WriteValue(Effect.Transform);
            case CssPropertyId.TransformBox:
                return StyleValueWriter.WriteKeyword(Effect.TransformBox);
            case CssPropertyId.TransformOrigin:
                return StyleValueWriter.WriteValue(Effect.TransformOrigin);
            case CssPropertyId.TransformStyle:
                return StyleValueWriter.WriteKeyword(Effect.TransformStyle);
            case CssPropertyId.TransitionBehavior:
                return StyleValueWriter.WriteValue(Motion.TransitionBehavior);
            case CssPropertyId.TransitionDelay:
                return StyleValueWriter.WriteValue(Motion.TransitionDelay);
            case CssPropertyId.TransitionDuration:
                return StyleValueWriter.WriteValue(Motion.TransitionDuration);
            case CssPropertyId.TransitionProperty:
                return StyleValueWriter.WriteValue(Motion.TransitionProperty);
            case CssPropertyId.TransitionTimingFunction:
                return StyleValueWriter.WriteValue(Motion.TransitionTimingFunction);
            case CssPropertyId.Translate:
                return StyleValueWriter.WriteValue(Effect.Translate);
            case CssPropertyId.TriggerScope:
                return StyleValueWriter.WriteValue(Rare.TriggerScope);
            case CssPropertyId.UnicodeBidi:
                return StyleValueWriter.WriteKeyword(Box.UnicodeBidi);
            case CssPropertyId.UserSelect:
                return StyleValueWriter.WriteKeyword(User.UserSelect);
            case CssPropertyId.VectorEffect:
                return StyleValueWriter.WriteKeyword(Geometry.VectorEffect);
            case CssPropertyId.VerticalAlign:
                return StyleValueWriter.WriteLength(Box.VerticalAlign);
            case CssPropertyId.ViewTimelineAxis:
                return StyleValueWriter.WriteValue(Motion.ViewTimelineAxis);
            case CssPropertyId.ViewTimelineInset:
                return StyleValueWriter.WriteValue(Motion.ViewTimelineInset);
            case CssPropertyId.ViewTimelineName:
                return StyleValueWriter.WriteValue(Motion.ViewTimelineName);
            case CssPropertyId.ViewTransitionClass:
                return StyleValueWriter.WriteValue(Motion.ViewTransitionClass);
            case CssPropertyId.ViewTransitionGroup:
                return StyleValueWriter.WriteValue(Motion.ViewTransitionGroup);
            case CssPropertyId.ViewTransitionName:
                return StyleValueWriter.WriteValue(Motion.ViewTransitionName);
            case CssPropertyId.ViewTransitionScope:
                return StyleValueWriter.WriteKeyword(Motion.ViewTransitionScope);
            case CssPropertyId.Visibility:
                return StyleValueWriter.WriteKeyword(Text.Visibility);
            case CssPropertyId.WhiteSpaceCollapse:
                return StyleValueWriter.WriteKeyword(Text.WhiteSpaceCollapse);
            case CssPropertyId.Widows:
                return StyleValueWriter.WriteInteger(List.Widows);
            case CssPropertyId.Width:
                return StyleValueWriter.WriteLength(Box.Width);
            case CssPropertyId.WillChange:
                return StyleValueWriter.WriteValue(Effect.WillChange);
            case CssPropertyId.WindowDrag:
                return StyleValueWriter.WriteKeyword(User.WindowDrag);
            case CssPropertyId.WordBreak:
                return StyleValueWriter.WriteKeyword(Text.WordBreak);
            case CssPropertyId.WordSpacing:
                return StyleValueWriter.WriteLength(Font.WordSpacing);
            case CssPropertyId.WritingMode:
                return StyleValueWriter.WriteKeyword(Text.WritingMode);
            case CssPropertyId.X:
                return StyleValueWriter.WriteLength(Geometry.X);
            case CssPropertyId.Y:
                return StyleValueWriter.WriteLength(Geometry.Y);
            case CssPropertyId.ZIndex:
                return StyleValueWriter.WriteLength(Box.ZIndex);
            case CssPropertyId.Zoom:
                return StyleValueWriter.WriteNumber(Box.Zoom);
            default:
                throw new ArgumentOutOfRangeException(nameof(property), property, "The style does not store the property.");
        }
    }
}
