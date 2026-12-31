using System.Collections.Immutable;
using HyperText.Css;
using HyperText.Css.Properties;
using HyperText.Style.Cascade;

namespace HyperText.Style.Animations;

// What animations have to know about each property.
internal static class AnimationProperties
{
    // All properties that "transition: all" stands for: those with values between two others
    public static readonly ImmutableArray<CssPropertyId> Continuous = FindProperties(false);

    // The same with "allow-discrete", which adds the properties whose value jumps
    public static readonly ImmutableArray<CssPropertyId> All = FindProperties(true);

    // Properties that decide about the animations themselves, or about the meaning of others,
    // cannot change over time.
    public static bool CanAnimate(CssPropertyId property)
    {
        switch (PropertyAliases.GetTarget(property))
        {
            case CssPropertyId.All:
            case CssPropertyId.AnimationComposition:
            case CssPropertyId.AnimationDelay:
            case CssPropertyId.AnimationDirection:
            case CssPropertyId.AnimationDuration:
            case CssPropertyId.AnimationFillMode:
            case CssPropertyId.AnimationIterationCount:
            case CssPropertyId.AnimationName:
            case CssPropertyId.AnimationPlayState:
            case CssPropertyId.AnimationRangeEnd:
            case CssPropertyId.AnimationRangeStart:
            case CssPropertyId.AnimationTimeline:
            case CssPropertyId.AnimationTimingFunction:
            case CssPropertyId.AnimationTrigger:
            case CssPropertyId.Contain:
            case CssPropertyId.ContainerName:
            case CssPropertyId.ContainerType:
            case CssPropertyId.Direction:
            case CssPropertyId.InterpolateSize:
            case CssPropertyId.ScrollTimelineAxis:
            case CssPropertyId.ScrollTimelineName:
            case CssPropertyId.TextCombineUpright:
            case CssPropertyId.TextOrientation:
            case CssPropertyId.TimelineScope:
            case CssPropertyId.TimelineTriggerActivationRangeEnd:
            case CssPropertyId.TimelineTriggerActivationRangeStart:
            case CssPropertyId.TimelineTriggerActiveRangeEnd:
            case CssPropertyId.TimelineTriggerActiveRangeStart:
            case CssPropertyId.TimelineTriggerName:
            case CssPropertyId.TimelineTriggerSource:
            case CssPropertyId.TransitionBehavior:
            case CssPropertyId.TransitionDelay:
            case CssPropertyId.TransitionDuration:
            case CssPropertyId.TransitionProperty:
            case CssPropertyId.TransitionTimingFunction:
            case CssPropertyId.UnicodeBidi:
            case CssPropertyId.ViewTimelineAxis:
            case CssPropertyId.ViewTimelineInset:
            case CssPropertyId.ViewTimelineName:
            case CssPropertyId.WillChange:
            case CssPropertyId.WritingMode:
                return false;
            default:
                return !CssProperties.IsShorthand(property);
        }
    }

    // The property for a side, if the other one is for the start or the end
    public static CssPropertyId GetPhysicalProperty(CssPropertyId property, CssWritingDirection direction)
    {
        var target = PropertyAliases.GetTarget(property);
        return CssLogicalProperties.FindSide(target) is { } side
            ? CssLogicalProperties.GetProperty(target, direction.Resolve(side))
            : target;
    }

    // Whether a value below zero is not possible. Some curves of time go beyond both ends for a
    // moment.
    public static bool IsNonNegative(CssPropertyId property)
    {
        switch (property)
        {
            case CssPropertyId.BackgroundSize:
            case CssPropertyId.BorderBottomLeftRadius:
            case CssPropertyId.BorderBottomRightRadius:
            case CssPropertyId.BorderBottomWidth:
            case CssPropertyId.BorderImageOutset:
            case CssPropertyId.BorderImageSlice:
            case CssPropertyId.BorderImageWidth:
            case CssPropertyId.BorderLeftWidth:
            case CssPropertyId.BorderRightWidth:
            case CssPropertyId.BorderTopLeftRadius:
            case CssPropertyId.BorderTopRightRadius:
            case CssPropertyId.BorderTopWidth:
            case CssPropertyId.ColumnGap:
            case CssPropertyId.ColumnHeight:
            case CssPropertyId.ColumnRuleWidth:
            case CssPropertyId.ColumnWidth:
            case CssPropertyId.ContainIntrinsicHeight:
            case CssPropertyId.ContainIntrinsicWidth:
            case CssPropertyId.FlexBasis:
            case CssPropertyId.FlexGrow:
            case CssPropertyId.FlexShrink:
            case CssPropertyId.FontSize:
            case CssPropertyId.FontSizeAdjust:
            case CssPropertyId.FontStretch:
            case CssPropertyId.GridTemplateColumns:
            case CssPropertyId.GridTemplateRows:
            case CssPropertyId.Height:
            case CssPropertyId.LineHeight:
            case CssPropertyId.MaskSize:
            case CssPropertyId.MaxHeight:
            case CssPropertyId.MaxWidth:
            case CssPropertyId.MinHeight:
            case CssPropertyId.MinWidth:
            case CssPropertyId.OutlineWidth:
            case CssPropertyId.PaddingBottom:
            case CssPropertyId.PaddingLeft:
            case CssPropertyId.PaddingRight:
            case CssPropertyId.PaddingTop:
            case CssPropertyId.Perspective:
            case CssPropertyId.R:
            case CssPropertyId.RowGap:
            case CssPropertyId.RowRuleWidth:
            case CssPropertyId.Rx:
            case CssPropertyId.Ry:
            case CssPropertyId.ShapeMargin:
            case CssPropertyId.StrokeDasharray:
            case CssPropertyId.StrokeWidth:
            case CssPropertyId.TabSize:
            case CssPropertyId.TextSizeAdjust:
            case CssPropertyId.WebkitBorderHorizontalSpacing:
            case CssPropertyId.WebkitBorderVerticalSpacing:
            case CssPropertyId.WebkitMaskBoxImageOutset:
            case CssPropertyId.WebkitMaskBoxImageSlice:
            case CssPropertyId.WebkitMaskBoxImageWidth:
            case CssPropertyId.Width:
            case CssPropertyId.Zoom:
                return true;
            default:
                return false;
        }
    }

    // Whether the size can be that of the content, for example "auto". The property
    // "interpolate-size" allows values between such a size and others.
    public static bool IsBoxSize(CssPropertyId property)
    {
        return property is
            CssPropertyId.Width or
            CssPropertyId.Height or
            CssPropertyId.MinWidth or
            CssPropertyId.MinHeight or
            CssPropertyId.MaxWidth or
            CssPropertyId.MaxHeight or
            CssPropertyId.FlexBasis;
    }

    public static InterpolationKind GetKind(CssPropertyId property)
    {
        switch (property)
        {
            case CssPropertyId.AccentColor:
            case CssPropertyId.BackgroundColor:
            case CssPropertyId.BaselineShift:
            case CssPropertyId.BorderBottomColor:
            case CssPropertyId.BorderBottomLeftRadius:
            case CssPropertyId.BorderBottomRightRadius:
            case CssPropertyId.BorderBottomWidth:
            case CssPropertyId.BorderImageOutset:
            case CssPropertyId.BorderImageSlice:
            case CssPropertyId.BorderImageWidth:
            case CssPropertyId.BorderLeftColor:
            case CssPropertyId.BorderLeftWidth:
            case CssPropertyId.BorderRightColor:
            case CssPropertyId.BorderRightWidth:
            case CssPropertyId.BorderShape:
            case CssPropertyId.BorderTopColor:
            case CssPropertyId.BorderTopLeftRadius:
            case CssPropertyId.BorderTopRightRadius:
            case CssPropertyId.BorderTopWidth:
            case CssPropertyId.Bottom:
            case CssPropertyId.CaretColor:
            case CssPropertyId.Clip:
            case CssPropertyId.ClipPath:
            case CssPropertyId.Color:
            case CssPropertyId.ColumnGap:
            case CssPropertyId.ColumnHeight:
            case CssPropertyId.ColumnRuleInsetCapEnd:
            case CssPropertyId.ColumnRuleInsetCapStart:
            case CssPropertyId.ColumnRuleInsetJunctionEnd:
            case CssPropertyId.ColumnRuleInsetJunctionStart:
            case CssPropertyId.ColumnWidth:
            case CssPropertyId.ContainIntrinsicHeight:
            case CssPropertyId.ContainIntrinsicWidth:
            case CssPropertyId.Cx:
            case CssPropertyId.Cy:
            case CssPropertyId.D:
            case CssPropertyId.FillOpacity:
            case CssPropertyId.FlexBasis:
            case CssPropertyId.FlexGrow:
            case CssPropertyId.FlexShrink:
            case CssPropertyId.FloodColor:
            case CssPropertyId.FloodOpacity:
            case CssPropertyId.FontSize:
            case CssPropertyId.FontSizeAdjust:
            case CssPropertyId.FontStretch:
            case CssPropertyId.FontVariationSettings:
            case CssPropertyId.FontWeight:
            case CssPropertyId.Height:
            case CssPropertyId.Left:
            case CssPropertyId.LetterSpacing:
            case CssPropertyId.LightingColor:
            case CssPropertyId.LineHeight:
            case CssPropertyId.MarginBottom:
            case CssPropertyId.MarginLeft:
            case CssPropertyId.MarginRight:
            case CssPropertyId.MarginTop:
            case CssPropertyId.MaxHeight:
            case CssPropertyId.MaxWidth:
            case CssPropertyId.MinHeight:
            case CssPropertyId.MinWidth:
            case CssPropertyId.ObjectPosition:
            case CssPropertyId.ObjectViewBox:
            case CssPropertyId.OffsetAnchor:
            case CssPropertyId.OffsetDistance:
            case CssPropertyId.OffsetPath:
            case CssPropertyId.OffsetPosition:
            case CssPropertyId.OffsetRotate:
            case CssPropertyId.Opacity:
            case CssPropertyId.OutlineColor:
            case CssPropertyId.OutlineOffset:
            case CssPropertyId.OutlineWidth:
            case CssPropertyId.PaddingBottom:
            case CssPropertyId.PaddingLeft:
            case CssPropertyId.PaddingRight:
            case CssPropertyId.PaddingTop:
            case CssPropertyId.Perspective:
            case CssPropertyId.PerspectiveOrigin:
            case CssPropertyId.R:
            case CssPropertyId.Right:
            case CssPropertyId.RowGap:
            case CssPropertyId.RowRuleInsetCapEnd:
            case CssPropertyId.RowRuleInsetCapStart:
            case CssPropertyId.RowRuleInsetJunctionEnd:
            case CssPropertyId.RowRuleInsetJunctionStart:
            case CssPropertyId.Rx:
            case CssPropertyId.Ry:
            case CssPropertyId.ScrollbarColor:
            case CssPropertyId.ShapeImageThreshold:
            case CssPropertyId.ShapeMargin:
            case CssPropertyId.ShapeOutside:
            case CssPropertyId.StopColor:
            case CssPropertyId.StopOpacity:
            case CssPropertyId.StrokeDashoffset:
            case CssPropertyId.StrokeMiterlimit:
            case CssPropertyId.StrokeOpacity:
            case CssPropertyId.StrokeWidth:
            case CssPropertyId.TabSize:
            case CssPropertyId.TextDecorationColor:
            case CssPropertyId.TextDecorationInset:
            case CssPropertyId.TextDecorationThickness:
            case CssPropertyId.TextEmphasisColor:
            case CssPropertyId.TextIndent:
            case CssPropertyId.TextSizeAdjust:
            case CssPropertyId.TextUnderlineOffset:
            case CssPropertyId.Top:
            case CssPropertyId.VerticalAlign:
            case CssPropertyId.WebkitBorderHorizontalSpacing:
            case CssPropertyId.WebkitBorderVerticalSpacing:
            case CssPropertyId.WebkitMaskBoxImageOutset:
            case CssPropertyId.WebkitMaskBoxImageSlice:
            case CssPropertyId.WebkitMaskBoxImageWidth:
            case CssPropertyId.WebkitPerspectiveOriginX:
            case CssPropertyId.WebkitPerspectiveOriginY:
            case CssPropertyId.WebkitTextFillColor:
            case CssPropertyId.WebkitTextStrokeColor:
            case CssPropertyId.WebkitTransformOriginX:
            case CssPropertyId.WebkitTransformOriginY:
            case CssPropertyId.WebkitTransformOriginZ:
            case CssPropertyId.Width:
            case CssPropertyId.WordSpacing:
            case CssPropertyId.X:
            case CssPropertyId.Y:
            case CssPropertyId.Zoom:
                return InterpolationKind.Usual;
            case CssPropertyId.ColumnCount:
            case CssPropertyId.MathDepth:
            case CssPropertyId.Order:
            case CssPropertyId.Orphans:
            case CssPropertyId.Widows:
            case CssPropertyId.ZIndex:
                return InterpolationKind.Integer;
            case CssPropertyId.BackgroundPositionX:
            case CssPropertyId.BackgroundPositionY:
            case CssPropertyId.BackgroundSize:
            case CssPropertyId.MaskSize:
            case CssPropertyId.StrokeDasharray:
            case CssPropertyId.WebkitMaskPositionX:
            case CssPropertyId.WebkitMaskPositionY:
                return InterpolationKind.RepeatedList;
            case CssPropertyId.ColumnRuleColor:
            case CssPropertyId.ColumnRuleWidth:
            case CssPropertyId.RowRuleColor:
            case CssPropertyId.RowRuleWidth:
                return InterpolationKind.GapList;
            case CssPropertyId.GridTemplateColumns:
            case CssPropertyId.GridTemplateRows:
                return InterpolationKind.GridTracks;
            case CssPropertyId.TransformOrigin:
                return InterpolationKind.Origin;
            case CssPropertyId.DynamicRangeLimit:
                return InterpolationKind.DynamicRange;
            case CssPropertyId.BoxShadow:
            case CssPropertyId.TextShadow:
                return InterpolationKind.Shadows;
            case CssPropertyId.BackdropFilter:
            case CssPropertyId.Filter:
                return InterpolationKind.Filters;
            case CssPropertyId.Transform:
                return InterpolationKind.Transform;
            case CssPropertyId.Translate:
                return InterpolationKind.Translation;
            case CssPropertyId.Rotate:
                return InterpolationKind.Rotation;
            case CssPropertyId.Scale:
                return InterpolationKind.Scale;
            case CssPropertyId.AspectRatio:
                return InterpolationKind.AspectRatio;
            case CssPropertyId.CornerBottomLeftShape:
            case CssPropertyId.CornerBottomRightShape:
            case CssPropertyId.CornerTopLeftShape:
            case CssPropertyId.CornerTopRightShape:
                return InterpolationKind.CornerShape;
            case CssPropertyId.BackgroundImage:
            case CssPropertyId.BorderImageSource:
            case CssPropertyId.ListStyleImage:
            case CssPropertyId.WebkitMaskBoxImageSource:
                return InterpolationKind.Images;
            case CssPropertyId.Visibility:
                return InterpolationKind.Visibility;
            case CssPropertyId.ContentVisibility:
            case CssPropertyId.Display:
                return InterpolationKind.Display;
            case CssPropertyId.Fill:
            case CssPropertyId.Stroke:
                return InterpolationKind.Paint;
            case CssPropertyId.FontPalette:
                return InterpolationKind.FontPalette;
            case CssPropertyId.FontStyle:
                return InterpolationKind.FontStyle;
            default:
                return InterpolationKind.Discrete;
        }
    }

    private static ImmutableArray<CssPropertyId> FindProperties(bool includesDiscrete)
    {
        var properties = ImmutableArray.CreateBuilder<CssPropertyId>();
        for (var property = CssProperties.FirstLonghand; property < CssProperties.FirstShorthand; property++)
        {
            // The old properties for a single coordinate would compete with those for the whole
            // point.
            var isPartOfOrigin = property is
                CssPropertyId.WebkitPerspectiveOriginX or
                CssPropertyId.WebkitPerspectiveOriginY or
                CssPropertyId.WebkitTransformOriginX or
                CssPropertyId.WebkitTransformOriginY or
                CssPropertyId.WebkitTransformOriginZ;
            var isContinuous = GetKind(property) is not (InterpolationKind.Discrete or InterpolationKind.Display);
            if (!isPartOfOrigin && StyleProperties.HasField(property) && CanAnimate(property) && (isContinuous || includesDiscrete))
            {
                properties.Add(property);
            }
        }

        return properties.DrainToImmutable();
    }
}
