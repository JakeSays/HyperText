// CodeGenerator produced this file from CssLonghands.txt. Change that file and run the tool again.

using System;
using System.Diagnostics.CodeAnalysis;
using HyperText.Css;
using HyperText.Css.Values;

namespace HyperText.Style;

internal sealed partial class StyleBuilder
{
    private bool _ownsBackground;

    private bool _ownsBorder;

    private bool _ownsBox;

    private bool _ownsColumn;

    private bool _ownsDecoration;

    private bool _ownsEdge;

    private bool _ownsEffect;

    private bool _ownsFlex;

    private bool _ownsFont;

    private bool _ownsGeometry;

    private bool _ownsList;

    private bool _ownsMotion;

    private bool _ownsRare;

    private bool _ownsScroll;

    private bool _ownsShape;

    private bool _ownsText;

    private bool _ownsUser;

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
    private void ShareGroups(ComputedStyle inherited, ComputedStyle initial)
    {
        Background = initial.Background;
        Border = initial.Border;
        Box = initial.Box;
        Column = initial.Column;
        Decoration = initial.Decoration;
        Edge = initial.Edge;
        Effect = initial.Effect;
        Flex = initial.Flex;
        Font = inherited.Font;
        Geometry = initial.Geometry;
        List = inherited.List;
        Motion = initial.Motion;
        Rare = initial.Rare;
        Scroll = initial.Scroll;
        Shape = inherited.Shape;
        Text = inherited.Text;
        User = inherited.User;
    }

    public BackgroundStyleGroup ChangeBackground()
    {
        if (!_ownsBackground)
        {
            Background = Background.Clone();
            _ownsBackground = true;
        }

        return Background;
    }

    public BorderStyleGroup ChangeBorder()
    {
        if (!_ownsBorder)
        {
            Border = Border.Clone();
            _ownsBorder = true;
        }

        return Border;
    }

    public BoxStyleGroup ChangeBox()
    {
        if (!_ownsBox)
        {
            Box = Box.Clone();
            _ownsBox = true;
        }

        return Box;
    }

    public ColumnStyleGroup ChangeColumn()
    {
        if (!_ownsColumn)
        {
            Column = Column.Clone();
            _ownsColumn = true;
        }

        return Column;
    }

    public DecorationStyleGroup ChangeDecoration()
    {
        if (!_ownsDecoration)
        {
            Decoration = Decoration.Clone();
            _ownsDecoration = true;
        }

        return Decoration;
    }

    public EdgeStyleGroup ChangeEdge()
    {
        if (!_ownsEdge)
        {
            Edge = Edge.Clone();
            _ownsEdge = true;
        }

        return Edge;
    }

    public EffectStyleGroup ChangeEffect()
    {
        if (!_ownsEffect)
        {
            Effect = Effect.Clone();
            _ownsEffect = true;
        }

        return Effect;
    }

    public FlexStyleGroup ChangeFlex()
    {
        if (!_ownsFlex)
        {
            Flex = Flex.Clone();
            _ownsFlex = true;
        }

        return Flex;
    }

    public FontStyleGroup ChangeFont()
    {
        if (!_ownsFont)
        {
            Font = Font.Clone();
            _ownsFont = true;
        }

        return Font;
    }

    public GeometryStyleGroup ChangeGeometry()
    {
        if (!_ownsGeometry)
        {
            Geometry = Geometry.Clone();
            _ownsGeometry = true;
        }

        return Geometry;
    }

    public ListStyleGroup ChangeList()
    {
        if (!_ownsList)
        {
            List = List.Clone();
            _ownsList = true;
        }

        return List;
    }

    public MotionStyleGroup ChangeMotion()
    {
        if (!_ownsMotion)
        {
            Motion = Motion.Clone();
            _ownsMotion = true;
        }

        return Motion;
    }

    public RareStyleGroup ChangeRare()
    {
        if (!_ownsRare)
        {
            Rare = Rare.Clone();
            _ownsRare = true;
        }

        return Rare;
    }

    public ScrollStyleGroup ChangeScroll()
    {
        if (!_ownsScroll)
        {
            Scroll = Scroll.Clone();
            _ownsScroll = true;
        }

        return Scroll;
    }

    public ShapeStyleGroup ChangeShape()
    {
        if (!_ownsShape)
        {
            Shape = Shape.Clone();
            _ownsShape = true;
        }

        return Shape;
    }

    public TextStyleGroup ChangeText()
    {
        if (!_ownsText)
        {
            Text = Text.Clone();
            _ownsText = true;
        }

        return Text;
    }

    public UserStyleGroup ChangeUser()
    {
        if (!_ownsUser)
        {
            User = User.Clone();
            _ownsUser = true;
        }

        return User;
    }

    private void SetValue(CssPropertyId property, CssValue value)
    {
        switch (property)
        {
            case CssPropertyId.WebkitBorderHorizontalSpacing:
                var webkitBorderHorizontalSpacingValue = ToPixels(value);
                if (List.WebkitBorderHorizontalSpacing != webkitBorderHorizontalSpacingValue)
                {
                    ChangeList().WebkitBorderHorizontalSpacing = webkitBorderHorizontalSpacingValue;
                }

                break;
            case CssPropertyId.WebkitBorderImage:
                var webkitBorderImageValue = ToValue(value);
                if (!CssValue.AreEqual(Border.WebkitBorderImage, webkitBorderImageValue))
                {
                    ChangeBorder().WebkitBorderImage = webkitBorderImageValue;
                }

                break;
            case CssPropertyId.WebkitBorderVerticalSpacing:
                var webkitBorderVerticalSpacingValue = ToPixels(value);
                if (List.WebkitBorderVerticalSpacing != webkitBorderVerticalSpacingValue)
                {
                    ChangeList().WebkitBorderVerticalSpacing = webkitBorderVerticalSpacingValue;
                }

                break;
            case CssPropertyId.WebkitBoxAlign:
                var webkitBoxAlignValue = ToKeyword(value);
                if (Flex.WebkitBoxAlign != webkitBoxAlignValue)
                {
                    ChangeFlex().WebkitBoxAlign = webkitBoxAlignValue;
                }

                break;
            case CssPropertyId.WebkitBoxDirection:
                var webkitBoxDirectionValue = ToKeyword(value);
                if (Flex.WebkitBoxDirection != webkitBoxDirectionValue)
                {
                    ChangeFlex().WebkitBoxDirection = webkitBoxDirectionValue;
                }

                break;
            case CssPropertyId.WebkitBoxFlex:
                var webkitBoxFlexValue = ToNumber(value);
                if (Flex.WebkitBoxFlex != webkitBoxFlexValue)
                {
                    ChangeFlex().WebkitBoxFlex = webkitBoxFlexValue;
                }

                break;
            case CssPropertyId.WebkitBoxOrdinalGroup:
                var webkitBoxOrdinalGroupValue = ToInteger(value);
                if (Flex.WebkitBoxOrdinalGroup != webkitBoxOrdinalGroupValue)
                {
                    ChangeFlex().WebkitBoxOrdinalGroup = webkitBoxOrdinalGroupValue;
                }

                break;
            case CssPropertyId.WebkitBoxOrient:
                var webkitBoxOrientValue = ToKeyword(value);
                if (Flex.WebkitBoxOrient != webkitBoxOrientValue)
                {
                    ChangeFlex().WebkitBoxOrient = webkitBoxOrientValue;
                }

                break;
            case CssPropertyId.WebkitBoxPack:
                var webkitBoxPackValue = ToKeyword(value);
                if (Flex.WebkitBoxPack != webkitBoxPackValue)
                {
                    ChangeFlex().WebkitBoxPack = webkitBoxPackValue;
                }

                break;
            case CssPropertyId.WebkitBoxReflect:
                var webkitBoxReflectValue = ToValue(value);
                if (!CssValue.AreEqual(Rare.WebkitBoxReflect, webkitBoxReflectValue))
                {
                    ChangeRare().WebkitBoxReflect = webkitBoxReflectValue;
                }

                break;
            case CssPropertyId.WebkitFontSmoothing:
                var webkitFontSmoothingValue = ToKeyword(value);
                if (Font.WebkitFontSmoothing != webkitFontSmoothingValue)
                {
                    ChangeFont().WebkitFontSmoothing = webkitFontSmoothingValue;
                }

                break;
            case CssPropertyId.WebkitLineClamp:
                var webkitLineClampValue = ToLength(value);
                if (Box.WebkitLineClamp != webkitLineClampValue)
                {
                    ChangeBox().WebkitLineClamp = webkitLineClampValue;
                }

                break;
            case CssPropertyId.WebkitLocale:
                var webkitLocaleValue = ToValue(value);
                if (!CssValue.AreEqual(Font.WebkitLocale, webkitLocaleValue))
                {
                    ChangeFont().WebkitLocale = webkitLocaleValue;
                }

                break;
            case CssPropertyId.WebkitMaskBoxImageOutset:
                var webkitMaskBoxImageOutsetValue = ToValue(value);
                if (!CssValue.AreEqual(Effect.WebkitMaskBoxImageOutset, webkitMaskBoxImageOutsetValue))
                {
                    ChangeEffect().WebkitMaskBoxImageOutset = webkitMaskBoxImageOutsetValue;
                }

                break;
            case CssPropertyId.WebkitMaskBoxImageRepeat:
                var webkitMaskBoxImageRepeatValue = ToValue(value);
                if (!CssValue.AreEqual(Effect.WebkitMaskBoxImageRepeat, webkitMaskBoxImageRepeatValue))
                {
                    ChangeEffect().WebkitMaskBoxImageRepeat = webkitMaskBoxImageRepeatValue;
                }

                break;
            case CssPropertyId.WebkitMaskBoxImageSlice:
                var webkitMaskBoxImageSliceValue = ToValue(value);
                if (!CssValue.AreEqual(Effect.WebkitMaskBoxImageSlice, webkitMaskBoxImageSliceValue))
                {
                    ChangeEffect().WebkitMaskBoxImageSlice = webkitMaskBoxImageSliceValue;
                }

                break;
            case CssPropertyId.WebkitMaskBoxImageSource:
                var webkitMaskBoxImageSourceValue = ToValue(value);
                if (!CssValue.AreEqual(Effect.WebkitMaskBoxImageSource, webkitMaskBoxImageSourceValue))
                {
                    ChangeEffect().WebkitMaskBoxImageSource = webkitMaskBoxImageSourceValue;
                }

                break;
            case CssPropertyId.WebkitMaskBoxImageWidth:
                var webkitMaskBoxImageWidthValue = ToValue(value);
                if (!CssValue.AreEqual(Effect.WebkitMaskBoxImageWidth, webkitMaskBoxImageWidthValue))
                {
                    ChangeEffect().WebkitMaskBoxImageWidth = webkitMaskBoxImageWidthValue;
                }

                break;
            case CssPropertyId.WebkitMaskPositionX:
                var webkitMaskPositionXValue = ToAxes(value);
                if (!CssValue.AreEqual(Effect.WebkitMaskPositionX, webkitMaskPositionXValue))
                {
                    ChangeEffect().WebkitMaskPositionX = webkitMaskPositionXValue;
                }

                break;
            case CssPropertyId.WebkitMaskPositionY:
                var webkitMaskPositionYValue = ToAxes(value);
                if (!CssValue.AreEqual(Effect.WebkitMaskPositionY, webkitMaskPositionYValue))
                {
                    ChangeEffect().WebkitMaskPositionY = webkitMaskPositionYValue;
                }

                break;
            case CssPropertyId.WebkitPerspectiveOriginX:
                var webkitPerspectiveOriginXValue = ToValue(value);
                if (!CssValue.AreEqual(Rare.WebkitPerspectiveOriginX, webkitPerspectiveOriginXValue))
                {
                    ChangeRare().WebkitPerspectiveOriginX = webkitPerspectiveOriginXValue;
                }

                break;
            case CssPropertyId.WebkitPerspectiveOriginY:
                var webkitPerspectiveOriginYValue = ToValue(value);
                if (!CssValue.AreEqual(Rare.WebkitPerspectiveOriginY, webkitPerspectiveOriginYValue))
                {
                    ChangeRare().WebkitPerspectiveOriginY = webkitPerspectiveOriginYValue;
                }

                break;
            case CssPropertyId.WebkitRtlOrdering:
                var webkitRtlOrderingValue = ToKeyword(value);
                if (User.WebkitRtlOrdering != webkitRtlOrderingValue)
                {
                    ChangeUser().WebkitRtlOrdering = webkitRtlOrderingValue;
                }

                break;
            case CssPropertyId.WebkitTapHighlightColor:
                var webkitTapHighlightColorValue = ToColor(value);
                if (User.WebkitTapHighlightColor != webkitTapHighlightColorValue)
                {
                    ChangeUser().WebkitTapHighlightColor = webkitTapHighlightColorValue;
                }

                break;
            case CssPropertyId.WebkitTextDecorationsInEffect:
                var webkitTextDecorationsInEffectValue = ToLines(value);
                if (Text.WebkitTextDecorationsInEffect != webkitTextDecorationsInEffectValue)
                {
                    ChangeText().WebkitTextDecorationsInEffect = webkitTextDecorationsInEffectValue;
                }

                break;
            case CssPropertyId.WebkitTextFillColor:
                var webkitTextFillColorValue = ToColor(value);
                if (Text.WebkitTextFillColor != webkitTextFillColorValue)
                {
                    ChangeText().WebkitTextFillColor = webkitTextFillColorValue;
                }

                break;
            case CssPropertyId.WebkitTextSecurity:
                var webkitTextSecurityValue = ToKeyword(value);
                if (Text.WebkitTextSecurity != webkitTextSecurityValue)
                {
                    ChangeText().WebkitTextSecurity = webkitTextSecurityValue;
                }

                break;
            case CssPropertyId.WebkitTextStrokeColor:
                var webkitTextStrokeColorValue = ToColor(value);
                if (Text.WebkitTextStrokeColor != webkitTextStrokeColorValue)
                {
                    ChangeText().WebkitTextStrokeColor = webkitTextStrokeColorValue;
                }

                break;
            case CssPropertyId.WebkitTextStrokeWidth:
                var webkitTextStrokeWidthValue = ToStrokeWidth(value);
                if (Text.WebkitTextStrokeWidth != webkitTextStrokeWidthValue)
                {
                    ChangeText().WebkitTextStrokeWidth = webkitTextStrokeWidthValue;
                }

                break;
            case CssPropertyId.WebkitTransformOriginX:
                var webkitTransformOriginXValue = ToValue(value);
                if (!CssValue.AreEqual(Rare.WebkitTransformOriginX, webkitTransformOriginXValue))
                {
                    ChangeRare().WebkitTransformOriginX = webkitTransformOriginXValue;
                }

                break;
            case CssPropertyId.WebkitTransformOriginY:
                var webkitTransformOriginYValue = ToValue(value);
                if (!CssValue.AreEqual(Rare.WebkitTransformOriginY, webkitTransformOriginYValue))
                {
                    ChangeRare().WebkitTransformOriginY = webkitTransformOriginYValue;
                }

                break;
            case CssPropertyId.WebkitTransformOriginZ:
                var webkitTransformOriginZValue = ToValue(value);
                if (!CssValue.AreEqual(Rare.WebkitTransformOriginZ, webkitTransformOriginZValue))
                {
                    ChangeRare().WebkitTransformOriginZ = webkitTransformOriginZValue;
                }

                break;
            case CssPropertyId.WebkitUserDrag:
                var webkitUserDragValue = ToKeyword(value);
                if (Rare.WebkitUserDrag != webkitUserDragValue)
                {
                    ChangeRare().WebkitUserDrag = webkitUserDragValue;
                }

                break;
            case CssPropertyId.WebkitUserModify:
                var webkitUserModifyValue = ToKeyword(value);
                if (User.WebkitUserModify != webkitUserModifyValue)
                {
                    ChangeUser().WebkitUserModify = webkitUserModifyValue;
                }

                break;
            case CssPropertyId.AccentColor:
                var accentColorValue = ToValue(value);
                if (!CssValue.AreEqual(User.AccentColor, accentColorValue))
                {
                    ChangeUser().AccentColor = accentColorValue;
                }

                break;
            case CssPropertyId.AlignContent:
                var alignContentValue = ToAlignment(value);
                if (!CssValue.AreEqual(Flex.AlignContent, alignContentValue))
                {
                    ChangeFlex().AlignContent = alignContentValue;
                }

                break;
            case CssPropertyId.AlignItems:
                var alignItemsValue = ToAlignment(value);
                if (!CssValue.AreEqual(Flex.AlignItems, alignItemsValue))
                {
                    ChangeFlex().AlignItems = alignItemsValue;
                }

                break;
            case CssPropertyId.AlignSelf:
                var alignSelfValue = ToAlignment(value);
                if (!CssValue.AreEqual(Flex.AlignSelf, alignSelfValue))
                {
                    ChangeFlex().AlignSelf = alignSelfValue;
                }

                break;
            case CssPropertyId.AlignmentBaseline:
                var alignmentBaselineValue = ToKeyword(value);
                if (Geometry.AlignmentBaseline != alignmentBaselineValue)
                {
                    ChangeGeometry().AlignmentBaseline = alignmentBaselineValue;
                }

                break;
            case CssPropertyId.AnchorName:
                var anchorNameValue = ToValue(value);
                if (!CssValue.AreEqual(Rare.AnchorName, anchorNameValue))
                {
                    ChangeRare().AnchorName = anchorNameValue;
                }

                break;
            case CssPropertyId.AnchorScope:
                var anchorScopeValue = ToValue(value);
                if (!CssValue.AreEqual(Rare.AnchorScope, anchorScopeValue))
                {
                    ChangeRare().AnchorScope = anchorScopeValue;
                }

                break;
            case CssPropertyId.AnimationComposition:
                var animationCompositionValue = ToValue(value);
                if (!CssValue.AreEqual(Motion.AnimationComposition, animationCompositionValue))
                {
                    ChangeMotion().AnimationComposition = animationCompositionValue;
                }

                break;
            case CssPropertyId.AnimationDelay:
                var animationDelayValue = ToValue(value);
                if (!CssValue.AreEqual(Motion.AnimationDelay, animationDelayValue))
                {
                    ChangeMotion().AnimationDelay = animationDelayValue;
                }

                break;
            case CssPropertyId.AnimationDirection:
                var animationDirectionValue = ToValue(value);
                if (!CssValue.AreEqual(Motion.AnimationDirection, animationDirectionValue))
                {
                    ChangeMotion().AnimationDirection = animationDirectionValue;
                }

                break;
            case CssPropertyId.AnimationDuration:
                var animationDurationValue = ToValue(value);
                if (!CssValue.AreEqual(Motion.AnimationDuration, animationDurationValue))
                {
                    ChangeMotion().AnimationDuration = animationDurationValue;
                }

                break;
            case CssPropertyId.AnimationFillMode:
                var animationFillModeValue = ToValue(value);
                if (!CssValue.AreEqual(Motion.AnimationFillMode, animationFillModeValue))
                {
                    ChangeMotion().AnimationFillMode = animationFillModeValue;
                }

                break;
            case CssPropertyId.AnimationIterationCount:
                var animationIterationCountValue = ToValue(value);
                if (!CssValue.AreEqual(Motion.AnimationIterationCount, animationIterationCountValue))
                {
                    ChangeMotion().AnimationIterationCount = animationIterationCountValue;
                }

                break;
            case CssPropertyId.AnimationName:
                var animationNameValue = ToValue(value);
                if (!CssValue.AreEqual(Motion.AnimationName, animationNameValue))
                {
                    ChangeMotion().AnimationName = animationNameValue;
                }

                break;
            case CssPropertyId.AnimationPlayState:
                var animationPlayStateValue = ToValue(value);
                if (!CssValue.AreEqual(Motion.AnimationPlayState, animationPlayStateValue))
                {
                    ChangeMotion().AnimationPlayState = animationPlayStateValue;
                }

                break;
            case CssPropertyId.AnimationRangeEnd:
                var animationRangeEndValue = ToValue(value);
                if (!CssValue.AreEqual(Motion.AnimationRangeEnd, animationRangeEndValue))
                {
                    ChangeMotion().AnimationRangeEnd = animationRangeEndValue;
                }

                break;
            case CssPropertyId.AnimationRangeStart:
                var animationRangeStartValue = ToValue(value);
                if (!CssValue.AreEqual(Motion.AnimationRangeStart, animationRangeStartValue))
                {
                    ChangeMotion().AnimationRangeStart = animationRangeStartValue;
                }

                break;
            case CssPropertyId.AnimationTimeline:
                var animationTimelineValue = ToValue(value);
                if (!CssValue.AreEqual(Motion.AnimationTimeline, animationTimelineValue))
                {
                    ChangeMotion().AnimationTimeline = animationTimelineValue;
                }

                break;
            case CssPropertyId.AnimationTimingFunction:
                var animationTimingFunctionValue = ToValue(value);
                if (!CssValue.AreEqual(Motion.AnimationTimingFunction, animationTimingFunctionValue))
                {
                    ChangeMotion().AnimationTimingFunction = animationTimingFunctionValue;
                }

                break;
            case CssPropertyId.AnimationTrigger:
                var animationTriggerValue = ToValue(value);
                if (!CssValue.AreEqual(Motion.AnimationTrigger, animationTriggerValue))
                {
                    ChangeMotion().AnimationTrigger = animationTriggerValue;
                }

                break;
            case CssPropertyId.Appearance:
                var appearanceValue = ToKeyword(value);
                if (Rare.Appearance != appearanceValue)
                {
                    ChangeRare().Appearance = appearanceValue;
                }

                break;
            case CssPropertyId.AspectRatio:
                var aspectRatioValue = ToValue(value);
                if (!CssValue.AreEqual(Box.AspectRatio, aspectRatioValue))
                {
                    ChangeBox().AspectRatio = aspectRatioValue;
                }

                break;
            case CssPropertyId.BackdropFilter:
                var backdropFilterValue = ToValue(value);
                if (!CssValue.AreEqual(Effect.BackdropFilter, backdropFilterValue))
                {
                    ChangeEffect().BackdropFilter = backdropFilterValue;
                }

                break;
            case CssPropertyId.BackfaceVisibility:
                var backfaceVisibilityValue = ToKeyword(value);
                if (Effect.BackfaceVisibility != backfaceVisibilityValue)
                {
                    ChangeEffect().BackfaceVisibility = backfaceVisibilityValue;
                }

                break;
            case CssPropertyId.BackgroundAttachment:
                var backgroundAttachmentValue = ToValue(value);
                if (!CssValue.AreEqual(Background.BackgroundAttachment, backgroundAttachmentValue))
                {
                    ChangeBackground().BackgroundAttachment = backgroundAttachmentValue;
                }

                break;
            case CssPropertyId.BackgroundBlendMode:
                var backgroundBlendModeValue = ToValue(value);
                if (!CssValue.AreEqual(Background.BackgroundBlendMode, backgroundBlendModeValue))
                {
                    ChangeBackground().BackgroundBlendMode = backgroundBlendModeValue;
                }

                break;
            case CssPropertyId.BackgroundClip:
                var backgroundClipValue = ToBoxes(value);
                if (!CssValue.AreEqual(Background.BackgroundClip, backgroundClipValue))
                {
                    ChangeBackground().BackgroundClip = backgroundClipValue;
                }

                break;
            case CssPropertyId.BackgroundColor:
                var backgroundColorValue = ToColor(value);
                if (Background.BackgroundColor != backgroundColorValue)
                {
                    ChangeBackground().BackgroundColor = backgroundColorValue;
                }

                break;
            case CssPropertyId.BackgroundImage:
                var backgroundImageValue = ToValue(value);
                if (!CssValue.AreEqual(Background.BackgroundImage, backgroundImageValue))
                {
                    ChangeBackground().BackgroundImage = backgroundImageValue;
                }

                break;
            case CssPropertyId.BackgroundOrigin:
                var backgroundOriginValue = ToBoxes(value);
                if (!CssValue.AreEqual(Background.BackgroundOrigin, backgroundOriginValue))
                {
                    ChangeBackground().BackgroundOrigin = backgroundOriginValue;
                }

                break;
            case CssPropertyId.BackgroundPositionX:
                var backgroundPositionXValue = ToAxes(value);
                if (!CssValue.AreEqual(Background.BackgroundPositionX, backgroundPositionXValue))
                {
                    ChangeBackground().BackgroundPositionX = backgroundPositionXValue;
                }

                break;
            case CssPropertyId.BackgroundPositionY:
                var backgroundPositionYValue = ToAxes(value);
                if (!CssValue.AreEqual(Background.BackgroundPositionY, backgroundPositionYValue))
                {
                    ChangeBackground().BackgroundPositionY = backgroundPositionYValue;
                }

                break;
            case CssPropertyId.BackgroundRepeat:
                var backgroundRepeatValue = ToValue(value);
                if (!CssValue.AreEqual(Background.BackgroundRepeat, backgroundRepeatValue))
                {
                    ChangeBackground().BackgroundRepeat = backgroundRepeatValue;
                }

                break;
            case CssPropertyId.BackgroundSize:
                var backgroundSizeValue = ToImageSizes(value);
                if (!CssValue.AreEqual(Background.BackgroundSize, backgroundSizeValue))
                {
                    ChangeBackground().BackgroundSize = backgroundSizeValue;
                }

                break;
            case CssPropertyId.BaselineShift:
                var baselineShiftValue = ToLength(value);
                if (Geometry.BaselineShift != baselineShiftValue)
                {
                    ChangeGeometry().BaselineShift = baselineShiftValue;
                }

                break;
            case CssPropertyId.BaselineSource:
                var baselineSourceValue = ToKeyword(value);
                if (Geometry.BaselineSource != baselineSourceValue)
                {
                    ChangeGeometry().BaselineSource = baselineSourceValue;
                }

                break;
            case CssPropertyId.BorderBottomColor:
                var borderBottomColorValue = ToColor(value);
                if (Border.BorderBottomColor != borderBottomColorValue)
                {
                    ChangeBorder().BorderBottomColor = borderBottomColorValue;
                }

                break;
            case CssPropertyId.BorderBottomLeftRadius:
                var borderBottomLeftRadiusValue = ToValue(value);
                if (!CssValue.AreEqual(Border.BorderBottomLeftRadius, borderBottomLeftRadiusValue))
                {
                    ChangeBorder().BorderBottomLeftRadius = borderBottomLeftRadiusValue;
                }

                break;
            case CssPropertyId.BorderBottomRightRadius:
                var borderBottomRightRadiusValue = ToValue(value);
                if (!CssValue.AreEqual(Border.BorderBottomRightRadius, borderBottomRightRadiusValue))
                {
                    ChangeBorder().BorderBottomRightRadius = borderBottomRightRadiusValue;
                }

                break;
            case CssPropertyId.BorderBottomStyle:
                var borderBottomStyleValue = ToKeyword(value);
                if (Border.BorderBottomStyle != borderBottomStyleValue)
                {
                    ChangeBorder().BorderBottomStyle = borderBottomStyleValue;
                }

                break;
            case CssPropertyId.BorderBottomWidth:
                var borderBottomWidthValue = ToLineWidth(value);
                if (Border.BorderBottomWidth != borderBottomWidthValue)
                {
                    ChangeBorder().BorderBottomWidth = borderBottomWidthValue;
                }

                break;
            case CssPropertyId.BorderCollapse:
                var borderCollapseValue = ToKeyword(value);
                if (List.BorderCollapse != borderCollapseValue)
                {
                    ChangeList().BorderCollapse = borderCollapseValue;
                }

                break;
            case CssPropertyId.BorderImageOutset:
                var borderImageOutsetValue = ToValue(value);
                if (!CssValue.AreEqual(Border.BorderImageOutset, borderImageOutsetValue))
                {
                    ChangeBorder().BorderImageOutset = borderImageOutsetValue;
                }

                break;
            case CssPropertyId.BorderImageRepeat:
                var borderImageRepeatValue = ToValue(value);
                if (!CssValue.AreEqual(Border.BorderImageRepeat, borderImageRepeatValue))
                {
                    ChangeBorder().BorderImageRepeat = borderImageRepeatValue;
                }

                break;
            case CssPropertyId.BorderImageSlice:
                var borderImageSliceValue = ToValue(value);
                if (!CssValue.AreEqual(Border.BorderImageSlice, borderImageSliceValue))
                {
                    ChangeBorder().BorderImageSlice = borderImageSliceValue;
                }

                break;
            case CssPropertyId.BorderImageSource:
                var borderImageSourceValue = ToValue(value);
                if (!CssValue.AreEqual(Border.BorderImageSource, borderImageSourceValue))
                {
                    ChangeBorder().BorderImageSource = borderImageSourceValue;
                }

                break;
            case CssPropertyId.BorderImageWidth:
                var borderImageWidthValue = ToValue(value);
                if (!CssValue.AreEqual(Border.BorderImageWidth, borderImageWidthValue))
                {
                    ChangeBorder().BorderImageWidth = borderImageWidthValue;
                }

                break;
            case CssPropertyId.BorderLeftColor:
                var borderLeftColorValue = ToColor(value);
                if (Border.BorderLeftColor != borderLeftColorValue)
                {
                    ChangeBorder().BorderLeftColor = borderLeftColorValue;
                }

                break;
            case CssPropertyId.BorderLeftStyle:
                var borderLeftStyleValue = ToKeyword(value);
                if (Border.BorderLeftStyle != borderLeftStyleValue)
                {
                    ChangeBorder().BorderLeftStyle = borderLeftStyleValue;
                }

                break;
            case CssPropertyId.BorderLeftWidth:
                var borderLeftWidthValue = ToLineWidth(value);
                if (Border.BorderLeftWidth != borderLeftWidthValue)
                {
                    ChangeBorder().BorderLeftWidth = borderLeftWidthValue;
                }

                break;
            case CssPropertyId.BorderRightColor:
                var borderRightColorValue = ToColor(value);
                if (Border.BorderRightColor != borderRightColorValue)
                {
                    ChangeBorder().BorderRightColor = borderRightColorValue;
                }

                break;
            case CssPropertyId.BorderRightStyle:
                var borderRightStyleValue = ToKeyword(value);
                if (Border.BorderRightStyle != borderRightStyleValue)
                {
                    ChangeBorder().BorderRightStyle = borderRightStyleValue;
                }

                break;
            case CssPropertyId.BorderRightWidth:
                var borderRightWidthValue = ToLineWidth(value);
                if (Border.BorderRightWidth != borderRightWidthValue)
                {
                    ChangeBorder().BorderRightWidth = borderRightWidthValue;
                }

                break;
            case CssPropertyId.BorderShape:
                var borderShapeValue = ToValue(value);
                if (!CssValue.AreEqual(Border.BorderShape, borderShapeValue))
                {
                    ChangeBorder().BorderShape = borderShapeValue;
                }

                break;
            case CssPropertyId.BorderTopColor:
                var borderTopColorValue = ToColor(value);
                if (Border.BorderTopColor != borderTopColorValue)
                {
                    ChangeBorder().BorderTopColor = borderTopColorValue;
                }

                break;
            case CssPropertyId.BorderTopLeftRadius:
                var borderTopLeftRadiusValue = ToValue(value);
                if (!CssValue.AreEqual(Border.BorderTopLeftRadius, borderTopLeftRadiusValue))
                {
                    ChangeBorder().BorderTopLeftRadius = borderTopLeftRadiusValue;
                }

                break;
            case CssPropertyId.BorderTopRightRadius:
                var borderTopRightRadiusValue = ToValue(value);
                if (!CssValue.AreEqual(Border.BorderTopRightRadius, borderTopRightRadiusValue))
                {
                    ChangeBorder().BorderTopRightRadius = borderTopRightRadiusValue;
                }

                break;
            case CssPropertyId.BorderTopStyle:
                var borderTopStyleValue = ToKeyword(value);
                if (Border.BorderTopStyle != borderTopStyleValue)
                {
                    ChangeBorder().BorderTopStyle = borderTopStyleValue;
                }

                break;
            case CssPropertyId.BorderTopWidth:
                var borderTopWidthValue = ToLineWidth(value);
                if (Border.BorderTopWidth != borderTopWidthValue)
                {
                    ChangeBorder().BorderTopWidth = borderTopWidthValue;
                }

                break;
            case CssPropertyId.Bottom:
                var bottomValue = ToLength(value);
                if (Box.Bottom != bottomValue)
                {
                    ChangeBox().Bottom = bottomValue;
                }

                break;
            case CssPropertyId.BoxDecorationBreak:
                var boxDecorationBreakValue = ToKeyword(value);
                if (Border.BoxDecorationBreak != boxDecorationBreakValue)
                {
                    ChangeBorder().BoxDecorationBreak = boxDecorationBreakValue;
                }

                break;
            case CssPropertyId.BoxShadow:
                var boxShadowValue = ToValue(value);
                if (!CssValue.AreEqual(Effect.BoxShadow, boxShadowValue))
                {
                    ChangeEffect().BoxShadow = boxShadowValue;
                }

                break;
            case CssPropertyId.BoxSizing:
                var boxSizingValue = ToKeyword(value);
                if (Box.BoxSizing != boxSizingValue)
                {
                    ChangeBox().BoxSizing = boxSizingValue;
                }

                break;
            case CssPropertyId.BreakAfter:
                var breakAfterValue = ToKeyword(value);
                if (Column.BreakAfter != breakAfterValue)
                {
                    ChangeColumn().BreakAfter = breakAfterValue;
                }

                break;
            case CssPropertyId.BreakBefore:
                var breakBeforeValue = ToKeyword(value);
                if (Column.BreakBefore != breakBeforeValue)
                {
                    ChangeColumn().BreakBefore = breakBeforeValue;
                }

                break;
            case CssPropertyId.BreakInside:
                var breakInsideValue = ToKeyword(value);
                if (Column.BreakInside != breakInsideValue)
                {
                    ChangeColumn().BreakInside = breakInsideValue;
                }

                break;
            case CssPropertyId.BufferedRendering:
                var bufferedRenderingValue = ToKeyword(value);
                if (Geometry.BufferedRendering != bufferedRenderingValue)
                {
                    ChangeGeometry().BufferedRendering = bufferedRenderingValue;
                }

                break;
            case CssPropertyId.CaptionSide:
                var captionSideValue = ToKeyword(value);
                if (List.CaptionSide != captionSideValue)
                {
                    ChangeList().CaptionSide = captionSideValue;
                }

                break;
            case CssPropertyId.CaretAnimation:
                var caretAnimationValue = ToKeyword(value);
                if (User.CaretAnimation != caretAnimationValue)
                {
                    ChangeUser().CaretAnimation = caretAnimationValue;
                }

                break;
            case CssPropertyId.CaretColor:
                var caretColorValue = ToValue(value);
                if (!CssValue.AreEqual(User.CaretColor, caretColorValue))
                {
                    ChangeUser().CaretColor = caretColorValue;
                }

                break;
            case CssPropertyId.CaretShape:
                var caretShapeValue = ToKeyword(value);
                if (User.CaretShape != caretShapeValue)
                {
                    ChangeUser().CaretShape = caretShapeValue;
                }

                break;
            case CssPropertyId.Clear:
                var clearValue = ToKeyword(value);
                if (Box.Clear != clearValue)
                {
                    ChangeBox().Clear = clearValue;
                }

                break;
            case CssPropertyId.Clip:
                var clipValue = ToValue(value);
                if (!CssValue.AreEqual(Effect.Clip, clipValue))
                {
                    ChangeEffect().Clip = clipValue;
                }

                break;
            case CssPropertyId.ClipPath:
                var clipPathValue = ToValue(value);
                if (!CssValue.AreEqual(Effect.ClipPath, clipPathValue))
                {
                    ChangeEffect().ClipPath = clipPathValue;
                }

                break;
            case CssPropertyId.ClipRule:
                var clipRuleValue = ToKeyword(value);
                if (Shape.ClipRule != clipRuleValue)
                {
                    ChangeShape().ClipRule = clipRuleValue;
                }

                break;
            case CssPropertyId.Color:
                var colorValue = ToColor(value);
                if (Text.Color != colorValue)
                {
                    ChangeText().Color = colorValue;
                }

                break;
            case CssPropertyId.ColorInterpolation:
                var colorInterpolationValue = ToKeyword(value);
                if (Shape.ColorInterpolation != colorInterpolationValue)
                {
                    ChangeShape().ColorInterpolation = colorInterpolationValue;
                }

                break;
            case CssPropertyId.ColorInterpolationFilters:
                var colorInterpolationFiltersValue = ToKeyword(value);
                if (Shape.ColorInterpolationFilters != colorInterpolationFiltersValue)
                {
                    ChangeShape().ColorInterpolationFilters = colorInterpolationFiltersValue;
                }

                break;
            case CssPropertyId.ColorRendering:
                var colorRenderingValue = ToKeyword(value);
                if (Shape.ColorRendering != colorRenderingValue)
                {
                    ChangeShape().ColorRendering = colorRenderingValue;
                }

                break;
            case CssPropertyId.ColorScheme:
                var colorSchemeValue = ToValue(value);
                if (!CssValue.AreEqual(User.ColorScheme, colorSchemeValue))
                {
                    ChangeUser().ColorScheme = colorSchemeValue;
                }

                break;
            case CssPropertyId.ColumnCount:
                var columnCountValue = ToLength(value);
                if (Column.ColumnCount != columnCountValue)
                {
                    ChangeColumn().ColumnCount = columnCountValue;
                }

                break;
            case CssPropertyId.ColumnFill:
                var columnFillValue = ToKeyword(value);
                if (Column.ColumnFill != columnFillValue)
                {
                    ChangeColumn().ColumnFill = columnFillValue;
                }

                break;
            case CssPropertyId.ColumnGap:
                var columnGapValue = ToLength(value);
                if (Flex.ColumnGap != columnGapValue)
                {
                    ChangeFlex().ColumnGap = columnGapValue;
                }

                break;
            case CssPropertyId.ColumnHeight:
                var columnHeightValue = ToLength(value);
                if (Column.ColumnHeight != columnHeightValue)
                {
                    ChangeColumn().ColumnHeight = columnHeightValue;
                }

                break;
            case CssPropertyId.ColumnRuleBreak:
                var columnRuleBreakValue = ToKeyword(value);
                if (Column.ColumnRuleBreak != columnRuleBreakValue)
                {
                    ChangeColumn().ColumnRuleBreak = columnRuleBreakValue;
                }

                break;
            case CssPropertyId.ColumnRuleColor:
                var columnRuleColorValue = ToValue(value);
                if (!CssValue.AreEqual(Column.ColumnRuleColor, columnRuleColorValue))
                {
                    ChangeColumn().ColumnRuleColor = columnRuleColorValue;
                }

                break;
            case CssPropertyId.ColumnRuleInsetCapEnd:
                var columnRuleInsetCapEndValue = ToValue(value);
                if (!CssValue.AreEqual(Column.ColumnRuleInsetCapEnd, columnRuleInsetCapEndValue))
                {
                    ChangeColumn().ColumnRuleInsetCapEnd = columnRuleInsetCapEndValue;
                }

                break;
            case CssPropertyId.ColumnRuleInsetCapStart:
                var columnRuleInsetCapStartValue = ToValue(value);
                if (!CssValue.AreEqual(Column.ColumnRuleInsetCapStart, columnRuleInsetCapStartValue))
                {
                    ChangeColumn().ColumnRuleInsetCapStart = columnRuleInsetCapStartValue;
                }

                break;
            case CssPropertyId.ColumnRuleInsetJunctionEnd:
                var columnRuleInsetJunctionEndValue = ToValue(value);
                if (!CssValue.AreEqual(Column.ColumnRuleInsetJunctionEnd, columnRuleInsetJunctionEndValue))
                {
                    ChangeColumn().ColumnRuleInsetJunctionEnd = columnRuleInsetJunctionEndValue;
                }

                break;
            case CssPropertyId.ColumnRuleInsetJunctionStart:
                var columnRuleInsetJunctionStartValue = ToValue(value);
                if (!CssValue.AreEqual(Column.ColumnRuleInsetJunctionStart, columnRuleInsetJunctionStartValue))
                {
                    ChangeColumn().ColumnRuleInsetJunctionStart = columnRuleInsetJunctionStartValue;
                }

                break;
            case CssPropertyId.ColumnRuleStyle:
                var columnRuleStyleValue = ToValue(value);
                if (!CssValue.AreEqual(Column.ColumnRuleStyle, columnRuleStyleValue))
                {
                    ChangeColumn().ColumnRuleStyle = columnRuleStyleValue;
                }

                break;
            case CssPropertyId.ColumnRuleVisibilityItems:
                var columnRuleVisibilityItemsValue = ToKeyword(value);
                if (Column.ColumnRuleVisibilityItems != columnRuleVisibilityItemsValue)
                {
                    ChangeColumn().ColumnRuleVisibilityItems = columnRuleVisibilityItemsValue;
                }

                break;
            case CssPropertyId.ColumnRuleWidth:
                var columnRuleWidthValue = ToLineWidths(value);
                if (!CssValue.AreEqual(Column.ColumnRuleWidth, columnRuleWidthValue))
                {
                    ChangeColumn().ColumnRuleWidth = columnRuleWidthValue;
                }

                break;
            case CssPropertyId.ColumnSpan:
                var columnSpanValue = ToKeyword(value);
                if (Column.ColumnSpan != columnSpanValue)
                {
                    ChangeColumn().ColumnSpan = columnSpanValue;
                }

                break;
            case CssPropertyId.ColumnWidth:
                var columnWidthValue = ToLength(value);
                if (Column.ColumnWidth != columnWidthValue)
                {
                    ChangeColumn().ColumnWidth = columnWidthValue;
                }

                break;
            case CssPropertyId.ColumnWrap:
                var columnWrapValue = ToKeyword(value);
                if (Column.ColumnWrap != columnWrapValue)
                {
                    ChangeColumn().ColumnWrap = columnWrapValue;
                }

                break;
            case CssPropertyId.Contain:
                var containValue = ToValue(value);
                if (!CssValue.AreEqual(Rare.Contain, containValue))
                {
                    ChangeRare().Contain = containValue;
                }

                break;
            case CssPropertyId.ContainIntrinsicHeight:
                var containIntrinsicHeightValue = ToValue(value);
                if (!CssValue.AreEqual(Box.ContainIntrinsicHeight, containIntrinsicHeightValue))
                {
                    ChangeBox().ContainIntrinsicHeight = containIntrinsicHeightValue;
                }

                break;
            case CssPropertyId.ContainIntrinsicWidth:
                var containIntrinsicWidthValue = ToValue(value);
                if (!CssValue.AreEqual(Box.ContainIntrinsicWidth, containIntrinsicWidthValue))
                {
                    ChangeBox().ContainIntrinsicWidth = containIntrinsicWidthValue;
                }

                break;
            case CssPropertyId.ContainerName:
                var containerNameValue = ToValue(value);
                if (!CssValue.AreEqual(Rare.ContainerName, containerNameValue))
                {
                    ChangeRare().ContainerName = containerNameValue;
                }

                break;
            case CssPropertyId.ContainerType:
                var containerTypeValue = ToValue(value);
                if (!CssValue.AreEqual(Rare.ContainerType, containerTypeValue))
                {
                    ChangeRare().ContainerType = containerTypeValue;
                }

                break;
            case CssPropertyId.Content:
                var contentValue = ToContent(value);
                if (!CssValue.AreEqual(Rare.Content, contentValue))
                {
                    ChangeRare().Content = contentValue;
                }

                break;
            case CssPropertyId.ContentVisibility:
                var contentVisibilityValue = ToKeyword(value);
                if (Rare.ContentVisibility != contentVisibilityValue)
                {
                    ChangeRare().ContentVisibility = contentVisibilityValue;
                }

                break;
            case CssPropertyId.CornerBottomLeftShape:
                var cornerBottomLeftShapeValue = ToCornerShape(value);
                if (!CssValue.AreEqual(Border.CornerBottomLeftShape, cornerBottomLeftShapeValue))
                {
                    ChangeBorder().CornerBottomLeftShape = cornerBottomLeftShapeValue;
                }

                break;
            case CssPropertyId.CornerBottomRightShape:
                var cornerBottomRightShapeValue = ToCornerShape(value);
                if (!CssValue.AreEqual(Border.CornerBottomRightShape, cornerBottomRightShapeValue))
                {
                    ChangeBorder().CornerBottomRightShape = cornerBottomRightShapeValue;
                }

                break;
            case CssPropertyId.CornerTopLeftShape:
                var cornerTopLeftShapeValue = ToCornerShape(value);
                if (!CssValue.AreEqual(Border.CornerTopLeftShape, cornerTopLeftShapeValue))
                {
                    ChangeBorder().CornerTopLeftShape = cornerTopLeftShapeValue;
                }

                break;
            case CssPropertyId.CornerTopRightShape:
                var cornerTopRightShapeValue = ToCornerShape(value);
                if (!CssValue.AreEqual(Border.CornerTopRightShape, cornerTopRightShapeValue))
                {
                    ChangeBorder().CornerTopRightShape = cornerTopRightShapeValue;
                }

                break;
            case CssPropertyId.CounterIncrement:
                var counterIncrementValue = ToValue(value);
                if (!CssValue.AreEqual(Rare.CounterIncrement, counterIncrementValue))
                {
                    ChangeRare().CounterIncrement = counterIncrementValue;
                }

                break;
            case CssPropertyId.CounterReset:
                var counterResetValue = ToValue(value);
                if (!CssValue.AreEqual(Rare.CounterReset, counterResetValue))
                {
                    ChangeRare().CounterReset = counterResetValue;
                }

                break;
            case CssPropertyId.CounterSet:
                var counterSetValue = ToValue(value);
                if (!CssValue.AreEqual(Rare.CounterSet, counterSetValue))
                {
                    ChangeRare().CounterSet = counterSetValue;
                }

                break;
            case CssPropertyId.Cursor:
                var cursorValue = ToCursor(value);
                if (!CssValue.AreEqual(User.Cursor, cursorValue))
                {
                    ChangeUser().Cursor = cursorValue;
                }

                break;
            case CssPropertyId.Cx:
                var cxValue = ToSvgLength(value);
                if (Geometry.Cx != cxValue)
                {
                    ChangeGeometry().Cx = cxValue;
                }

                break;
            case CssPropertyId.Cy:
                var cyValue = ToSvgLength(value);
                if (Geometry.Cy != cyValue)
                {
                    ChangeGeometry().Cy = cyValue;
                }

                break;
            case CssPropertyId.D:
                var dValue = ToValue(value);
                if (!CssValue.AreEqual(Geometry.D, dValue))
                {
                    ChangeGeometry().D = dValue;
                }

                break;
            case CssPropertyId.Direction:
                var directionValue = ToKeyword(value);
                if (Text.Direction != directionValue)
                {
                    ChangeText().Direction = directionValue;
                }

                break;
            case CssPropertyId.Display:
                var displayValue = ToDisplay(value);
                if (Box.Display != displayValue)
                {
                    ChangeBox().Display = displayValue;
                }

                break;
            case CssPropertyId.DominantBaseline:
                var dominantBaselineValue = ToKeyword(value);
                if (Shape.DominantBaseline != dominantBaselineValue)
                {
                    ChangeShape().DominantBaseline = dominantBaselineValue;
                }

                break;
            case CssPropertyId.DynamicRangeLimit:
                var dynamicRangeLimitValue = ToValue(value);
                if (!CssValue.AreEqual(User.DynamicRangeLimit, dynamicRangeLimitValue))
                {
                    ChangeUser().DynamicRangeLimit = dynamicRangeLimitValue;
                }

                break;
            case CssPropertyId.EmptyCells:
                var emptyCellsValue = ToKeyword(value);
                if (List.EmptyCells != emptyCellsValue)
                {
                    ChangeList().EmptyCells = emptyCellsValue;
                }

                break;
            case CssPropertyId.FieldSizing:
                var fieldSizingValue = ToKeyword(value);
                if (Rare.FieldSizing != fieldSizingValue)
                {
                    ChangeRare().FieldSizing = fieldSizingValue;
                }

                break;
            case CssPropertyId.Fill:
                var fillValue = ToValue(value);
                if (!CssValue.AreEqual(Shape.Fill, fillValue))
                {
                    ChangeShape().Fill = fillValue;
                }

                break;
            case CssPropertyId.FillOpacity:
                var fillOpacityValue = ToFraction(value);
                if (Shape.FillOpacity != fillOpacityValue)
                {
                    ChangeShape().FillOpacity = fillOpacityValue;
                }

                break;
            case CssPropertyId.FillRule:
                var fillRuleValue = ToKeyword(value);
                if (Shape.FillRule != fillRuleValue)
                {
                    ChangeShape().FillRule = fillRuleValue;
                }

                break;
            case CssPropertyId.Filter:
                var filterValue = ToValue(value);
                if (!CssValue.AreEqual(Effect.Filter, filterValue))
                {
                    ChangeEffect().Filter = filterValue;
                }

                break;
            case CssPropertyId.FlexBasis:
                var flexBasisValue = ToLength(value);
                if (Flex.FlexBasis != flexBasisValue)
                {
                    ChangeFlex().FlexBasis = flexBasisValue;
                }

                break;
            case CssPropertyId.FlexDirection:
                var flexDirectionValue = ToKeyword(value);
                if (Flex.FlexDirection != flexDirectionValue)
                {
                    ChangeFlex().FlexDirection = flexDirectionValue;
                }

                break;
            case CssPropertyId.FlexGrow:
                var flexGrowValue = ToNumber(value);
                if (Flex.FlexGrow != flexGrowValue)
                {
                    ChangeFlex().FlexGrow = flexGrowValue;
                }

                break;
            case CssPropertyId.FlexLineCount:
                var flexLineCountValue = ToInteger(value);
                if (Flex.FlexLineCount != flexLineCountValue)
                {
                    ChangeFlex().FlexLineCount = flexLineCountValue;
                }

                break;
            case CssPropertyId.FlexShrink:
                var flexShrinkValue = ToNumber(value);
                if (Flex.FlexShrink != flexShrinkValue)
                {
                    ChangeFlex().FlexShrink = flexShrinkValue;
                }

                break;
            case CssPropertyId.FlexWrap:
                var flexWrapValue = ToValue(value);
                if (!CssValue.AreEqual(Flex.FlexWrap, flexWrapValue))
                {
                    ChangeFlex().FlexWrap = flexWrapValue;
                }

                break;
            case CssPropertyId.Float:
                var floatValue = ToKeyword(value);
                if (Box.Float != floatValue)
                {
                    ChangeBox().Float = floatValue;
                }

                break;
            case CssPropertyId.FloodColor:
                var floodColorValue = ToColor(value);
                if (Geometry.FloodColor != floodColorValue)
                {
                    ChangeGeometry().FloodColor = floodColorValue;
                }

                break;
            case CssPropertyId.FloodOpacity:
                var floodOpacityValue = ToFraction(value);
                if (Geometry.FloodOpacity != floodOpacityValue)
                {
                    ChangeGeometry().FloodOpacity = floodOpacityValue;
                }

                break;
            case CssPropertyId.FontFamily:
                var fontFamilyValue = ToValue(value);
                if (!CssValue.AreEqual(Font.FontFamily, fontFamilyValue))
                {
                    ChangeFont().FontFamily = fontFamilyValue;
                }

                break;
            case CssPropertyId.FontFeatureSettings:
                var fontFeatureSettingsValue = ToFontSettings(value);
                if (!CssValue.AreEqual(Font.FontFeatureSettings, fontFeatureSettingsValue))
                {
                    ChangeFont().FontFeatureSettings = fontFeatureSettingsValue;
                }

                break;
            case CssPropertyId.FontKerning:
                var fontKerningValue = ToKeyword(value);
                if (Font.FontKerning != fontKerningValue)
                {
                    ChangeFont().FontKerning = fontKerningValue;
                }

                break;
            case CssPropertyId.FontLanguageOverride:
                var fontLanguageOverrideValue = ToValue(value);
                if (!CssValue.AreEqual(Font.FontLanguageOverride, fontLanguageOverrideValue))
                {
                    ChangeFont().FontLanguageOverride = fontLanguageOverrideValue;
                }

                break;
            case CssPropertyId.FontOpticalSizing:
                var fontOpticalSizingValue = ToKeyword(value);
                if (Font.FontOpticalSizing != fontOpticalSizingValue)
                {
                    ChangeFont().FontOpticalSizing = fontOpticalSizingValue;
                }

                break;
            case CssPropertyId.FontPalette:
                var fontPaletteValue = ToValue(value);
                if (!CssValue.AreEqual(Font.FontPalette, fontPaletteValue))
                {
                    ChangeFont().FontPalette = fontPaletteValue;
                }

                break;
            case CssPropertyId.FontSize:
                var fontSizeValue = ToFontSize(value);
                if (Font.FontSize != fontSizeValue)
                {
                    ChangeFont().FontSize = fontSizeValue;
                }

                break;
            case CssPropertyId.FontSizeAdjust:
                var fontSizeAdjustValue = ToValue(value);
                if (!CssValue.AreEqual(Font.FontSizeAdjust, fontSizeAdjustValue))
                {
                    ChangeFont().FontSizeAdjust = fontSizeAdjustValue;
                }

                break;
            case CssPropertyId.FontStretch:
                var fontStretchValue = ToFontStretch(value);
                if (Font.FontStretch != fontStretchValue)
                {
                    ChangeFont().FontStretch = fontStretchValue;
                }

                break;
            case CssPropertyId.FontStyle:
                var fontStyleValue = ToValue(value);
                if (!CssValue.AreEqual(Font.FontStyle, fontStyleValue))
                {
                    ChangeFont().FontStyle = fontStyleValue;
                }

                break;
            case CssPropertyId.FontSynthesisSmallCaps:
                var fontSynthesisSmallCapsValue = ToKeyword(value);
                if (Font.FontSynthesisSmallCaps != fontSynthesisSmallCapsValue)
                {
                    ChangeFont().FontSynthesisSmallCaps = fontSynthesisSmallCapsValue;
                }

                break;
            case CssPropertyId.FontSynthesisStyle:
                var fontSynthesisStyleValue = ToKeyword(value);
                if (Font.FontSynthesisStyle != fontSynthesisStyleValue)
                {
                    ChangeFont().FontSynthesisStyle = fontSynthesisStyleValue;
                }

                break;
            case CssPropertyId.FontSynthesisWeight:
                var fontSynthesisWeightValue = ToKeyword(value);
                if (Font.FontSynthesisWeight != fontSynthesisWeightValue)
                {
                    ChangeFont().FontSynthesisWeight = fontSynthesisWeightValue;
                }

                break;
            case CssPropertyId.FontVariantAlternates:
                var fontVariantAlternatesValue = ToFontVariants(value);
                if (!CssValue.AreEqual(Font.FontVariantAlternates, fontVariantAlternatesValue))
                {
                    ChangeFont().FontVariantAlternates = fontVariantAlternatesValue;
                }

                break;
            case CssPropertyId.FontVariantCaps:
                var fontVariantCapsValue = ToKeyword(value);
                if (Font.FontVariantCaps != fontVariantCapsValue)
                {
                    ChangeFont().FontVariantCaps = fontVariantCapsValue;
                }

                break;
            case CssPropertyId.FontVariantEastAsian:
                var fontVariantEastAsianValue = ToFontVariants(value);
                if (!CssValue.AreEqual(Font.FontVariantEastAsian, fontVariantEastAsianValue))
                {
                    ChangeFont().FontVariantEastAsian = fontVariantEastAsianValue;
                }

                break;
            case CssPropertyId.FontVariantEmoji:
                var fontVariantEmojiValue = ToKeyword(value);
                if (Font.FontVariantEmoji != fontVariantEmojiValue)
                {
                    ChangeFont().FontVariantEmoji = fontVariantEmojiValue;
                }

                break;
            case CssPropertyId.FontVariantLigatures:
                var fontVariantLigaturesValue = ToFontVariants(value);
                if (!CssValue.AreEqual(Font.FontVariantLigatures, fontVariantLigaturesValue))
                {
                    ChangeFont().FontVariantLigatures = fontVariantLigaturesValue;
                }

                break;
            case CssPropertyId.FontVariantNumeric:
                var fontVariantNumericValue = ToFontVariants(value);
                if (!CssValue.AreEqual(Font.FontVariantNumeric, fontVariantNumericValue))
                {
                    ChangeFont().FontVariantNumeric = fontVariantNumericValue;
                }

                break;
            case CssPropertyId.FontVariantPosition:
                var fontVariantPositionValue = ToKeyword(value);
                if (Font.FontVariantPosition != fontVariantPositionValue)
                {
                    ChangeFont().FontVariantPosition = fontVariantPositionValue;
                }

                break;
            case CssPropertyId.FontVariationSettings:
                var fontVariationSettingsValue = ToFontSettings(value);
                if (!CssValue.AreEqual(Font.FontVariationSettings, fontVariationSettingsValue))
                {
                    ChangeFont().FontVariationSettings = fontVariationSettingsValue;
                }

                break;
            case CssPropertyId.FontWeight:
                var fontWeightValue = ToFontWeight(value);
                if (Font.FontWeight != fontWeightValue)
                {
                    ChangeFont().FontWeight = fontWeightValue;
                }

                break;
            case CssPropertyId.ForcedColorAdjust:
                var forcedColorAdjustValue = ToKeyword(value);
                if (User.ForcedColorAdjust != forcedColorAdjustValue)
                {
                    ChangeUser().ForcedColorAdjust = forcedColorAdjustValue;
                }

                break;
            case CssPropertyId.FrameSizing:
                var frameSizingValue = ToKeyword(value);
                if (Rare.FrameSizing != frameSizingValue)
                {
                    ChangeRare().FrameSizing = frameSizingValue;
                }

                break;
            case CssPropertyId.GridAutoColumns:
                var gridAutoColumnsValue = ToValue(value);
                if (!CssValue.AreEqual(Flex.GridAutoColumns, gridAutoColumnsValue))
                {
                    ChangeFlex().GridAutoColumns = gridAutoColumnsValue;
                }

                break;
            case CssPropertyId.GridAutoFlow:
                var gridAutoFlowValue = ToValue(value);
                if (!CssValue.AreEqual(Flex.GridAutoFlow, gridAutoFlowValue))
                {
                    ChangeFlex().GridAutoFlow = gridAutoFlowValue;
                }

                break;
            case CssPropertyId.GridAutoRows:
                var gridAutoRowsValue = ToValue(value);
                if (!CssValue.AreEqual(Flex.GridAutoRows, gridAutoRowsValue))
                {
                    ChangeFlex().GridAutoRows = gridAutoRowsValue;
                }

                break;
            case CssPropertyId.GridColumnEnd:
                var gridColumnEndValue = ToValue(value);
                if (!CssValue.AreEqual(Flex.GridColumnEnd, gridColumnEndValue))
                {
                    ChangeFlex().GridColumnEnd = gridColumnEndValue;
                }

                break;
            case CssPropertyId.GridColumnStart:
                var gridColumnStartValue = ToValue(value);
                if (!CssValue.AreEqual(Flex.GridColumnStart, gridColumnStartValue))
                {
                    ChangeFlex().GridColumnStart = gridColumnStartValue;
                }

                break;
            case CssPropertyId.GridRowEnd:
                var gridRowEndValue = ToValue(value);
                if (!CssValue.AreEqual(Flex.GridRowEnd, gridRowEndValue))
                {
                    ChangeFlex().GridRowEnd = gridRowEndValue;
                }

                break;
            case CssPropertyId.GridRowStart:
                var gridRowStartValue = ToValue(value);
                if (!CssValue.AreEqual(Flex.GridRowStart, gridRowStartValue))
                {
                    ChangeFlex().GridRowStart = gridRowStartValue;
                }

                break;
            case CssPropertyId.GridTemplateAreas:
                var gridTemplateAreasValue = ToValue(value);
                if (!CssValue.AreEqual(Flex.GridTemplateAreas, gridTemplateAreasValue))
                {
                    ChangeFlex().GridTemplateAreas = gridTemplateAreasValue;
                }

                break;
            case CssPropertyId.GridTemplateColumns:
                var gridTemplateColumnsValue = ToValue(value);
                if (!CssValue.AreEqual(Flex.GridTemplateColumns, gridTemplateColumnsValue))
                {
                    ChangeFlex().GridTemplateColumns = gridTemplateColumnsValue;
                }

                break;
            case CssPropertyId.GridTemplateRows:
                var gridTemplateRowsValue = ToValue(value);
                if (!CssValue.AreEqual(Flex.GridTemplateRows, gridTemplateRowsValue))
                {
                    ChangeFlex().GridTemplateRows = gridTemplateRowsValue;
                }

                break;
            case CssPropertyId.Height:
                var heightValue = ToLength(value);
                if (Box.Height != heightValue)
                {
                    ChangeBox().Height = heightValue;
                }

                break;
            case CssPropertyId.HyphenateCharacter:
                var hyphenateCharacterValue = ToValue(value);
                if (!CssValue.AreEqual(Text.HyphenateCharacter, hyphenateCharacterValue))
                {
                    ChangeText().HyphenateCharacter = hyphenateCharacterValue;
                }

                break;
            case CssPropertyId.HyphenateLimitChars:
                var hyphenateLimitCharsValue = ToValue(value);
                if (!CssValue.AreEqual(Text.HyphenateLimitChars, hyphenateLimitCharsValue))
                {
                    ChangeText().HyphenateLimitChars = hyphenateLimitCharsValue;
                }

                break;
            case CssPropertyId.Hyphens:
                var hyphensValue = ToKeyword(value);
                if (Text.Hyphens != hyphensValue)
                {
                    ChangeText().Hyphens = hyphensValue;
                }

                break;
            case CssPropertyId.ImageOrientation:
                var imageOrientationValue = ToValue(value);
                if (!CssValue.AreEqual(Shape.ImageOrientation, imageOrientationValue))
                {
                    ChangeShape().ImageOrientation = imageOrientationValue;
                }

                break;
            case CssPropertyId.ImageRendering:
                var imageRenderingValue = ToKeyword(value);
                if (Shape.ImageRendering != imageRenderingValue)
                {
                    ChangeShape().ImageRendering = imageRenderingValue;
                }

                break;
            case CssPropertyId.InitialLetter:
                var initialLetterValue = ToValue(value);
                if (!CssValue.AreEqual(Rare.InitialLetter, initialLetterValue))
                {
                    ChangeRare().InitialLetter = initialLetterValue;
                }

                break;
            case CssPropertyId.Interactivity:
                var interactivityValue = ToKeyword(value);
                if (User.Interactivity != interactivityValue)
                {
                    ChangeUser().Interactivity = interactivityValue;
                }

                break;
            case CssPropertyId.InterestDelayEnd:
                var interestDelayEndValue = ToValue(value);
                if (!CssValue.AreEqual(Rare.InterestDelayEnd, interestDelayEndValue))
                {
                    ChangeRare().InterestDelayEnd = interestDelayEndValue;
                }

                break;
            case CssPropertyId.InterestDelayStart:
                var interestDelayStartValue = ToValue(value);
                if (!CssValue.AreEqual(Rare.InterestDelayStart, interestDelayStartValue))
                {
                    ChangeRare().InterestDelayStart = interestDelayStartValue;
                }

                break;
            case CssPropertyId.InterpolateSize:
                var interpolateSizeValue = ToKeyword(value);
                if (User.InterpolateSize != interpolateSizeValue)
                {
                    ChangeUser().InterpolateSize = interpolateSizeValue;
                }

                break;
            case CssPropertyId.Isolation:
                var isolationValue = ToKeyword(value);
                if (Effect.Isolation != isolationValue)
                {
                    ChangeEffect().Isolation = isolationValue;
                }

                break;
            case CssPropertyId.JustifyContent:
                var justifyContentValue = ToAlignment(value);
                if (!CssValue.AreEqual(Flex.JustifyContent, justifyContentValue))
                {
                    ChangeFlex().JustifyContent = justifyContentValue;
                }

                break;
            case CssPropertyId.JustifyItems:
                var justifyItemsValue = ToAlignment(value);
                if (!CssValue.AreEqual(Flex.JustifyItems, justifyItemsValue))
                {
                    ChangeFlex().JustifyItems = justifyItemsValue;
                }

                break;
            case CssPropertyId.JustifySelf:
                var justifySelfValue = ToAlignment(value);
                if (!CssValue.AreEqual(Flex.JustifySelf, justifySelfValue))
                {
                    ChangeFlex().JustifySelf = justifySelfValue;
                }

                break;
            case CssPropertyId.Left:
                var leftValue = ToLength(value);
                if (Box.Left != leftValue)
                {
                    ChangeBox().Left = leftValue;
                }

                break;
            case CssPropertyId.LetterSpacing:
                var letterSpacingValue = ToLetterSpacing(value);
                if (Font.LetterSpacing != letterSpacingValue)
                {
                    ChangeFont().LetterSpacing = letterSpacingValue;
                }

                break;
            case CssPropertyId.LightingColor:
                var lightingColorValue = ToColor(value);
                if (Geometry.LightingColor != lightingColorValue)
                {
                    ChangeGeometry().LightingColor = lightingColorValue;
                }

                break;
            case CssPropertyId.LineBreak:
                var lineBreakValue = ToKeyword(value);
                if (Text.LineBreak != lineBreakValue)
                {
                    ChangeText().LineBreak = lineBreakValue;
                }

                break;
            case CssPropertyId.LineHeight:
                var lineHeightValue = ToLineHeight(value);
                if (Text.LineHeight != lineHeightValue)
                {
                    ChangeText().LineHeight = lineHeightValue;
                }

                break;
            case CssPropertyId.ListStyleImage:
                var listStyleImageValue = ToValue(value);
                if (!CssValue.AreEqual(List.ListStyleImage, listStyleImageValue))
                {
                    ChangeList().ListStyleImage = listStyleImageValue;
                }

                break;
            case CssPropertyId.ListStylePosition:
                var listStylePositionValue = ToKeyword(value);
                if (List.ListStylePosition != listStylePositionValue)
                {
                    ChangeList().ListStylePosition = listStylePositionValue;
                }

                break;
            case CssPropertyId.ListStyleType:
                var listStyleTypeValue = ToValue(value);
                if (!CssValue.AreEqual(List.ListStyleType, listStyleTypeValue))
                {
                    ChangeList().ListStyleType = listStyleTypeValue;
                }

                break;
            case CssPropertyId.MarginBottom:
                var marginBottomValue = ToLength(value);
                if (Edge.MarginBottom != marginBottomValue)
                {
                    ChangeEdge().MarginBottom = marginBottomValue;
                }

                break;
            case CssPropertyId.MarginLeft:
                var marginLeftValue = ToLength(value);
                if (Edge.MarginLeft != marginLeftValue)
                {
                    ChangeEdge().MarginLeft = marginLeftValue;
                }

                break;
            case CssPropertyId.MarginRight:
                var marginRightValue = ToLength(value);
                if (Edge.MarginRight != marginRightValue)
                {
                    ChangeEdge().MarginRight = marginRightValue;
                }

                break;
            case CssPropertyId.MarginTop:
                var marginTopValue = ToLength(value);
                if (Edge.MarginTop != marginTopValue)
                {
                    ChangeEdge().MarginTop = marginTopValue;
                }

                break;
            case CssPropertyId.MarginTrim:
                var marginTrimValue = ToValue(value);
                if (!CssValue.AreEqual(Rare.MarginTrim, marginTrimValue))
                {
                    ChangeRare().MarginTrim = marginTrimValue;
                }

                break;
            case CssPropertyId.MarkerEnd:
                var markerEndValue = ToValue(value);
                if (!CssValue.AreEqual(Shape.MarkerEnd, markerEndValue))
                {
                    ChangeShape().MarkerEnd = markerEndValue;
                }

                break;
            case CssPropertyId.MarkerMid:
                var markerMidValue = ToValue(value);
                if (!CssValue.AreEqual(Shape.MarkerMid, markerMidValue))
                {
                    ChangeShape().MarkerMid = markerMidValue;
                }

                break;
            case CssPropertyId.MarkerStart:
                var markerStartValue = ToValue(value);
                if (!CssValue.AreEqual(Shape.MarkerStart, markerStartValue))
                {
                    ChangeShape().MarkerStart = markerStartValue;
                }

                break;
            case CssPropertyId.MaskClip:
                var maskClipValue = ToBoxes(value);
                if (!CssValue.AreEqual(Effect.MaskClip, maskClipValue))
                {
                    ChangeEffect().MaskClip = maskClipValue;
                }

                break;
            case CssPropertyId.MaskComposite:
                var maskCompositeValue = ToValue(value);
                if (!CssValue.AreEqual(Effect.MaskComposite, maskCompositeValue))
                {
                    ChangeEffect().MaskComposite = maskCompositeValue;
                }

                break;
            case CssPropertyId.MaskImage:
                var maskImageValue = ToValue(value);
                if (!CssValue.AreEqual(Effect.MaskImage, maskImageValue))
                {
                    ChangeEffect().MaskImage = maskImageValue;
                }

                break;
            case CssPropertyId.MaskMode:
                var maskModeValue = ToValue(value);
                if (!CssValue.AreEqual(Effect.MaskMode, maskModeValue))
                {
                    ChangeEffect().MaskMode = maskModeValue;
                }

                break;
            case CssPropertyId.MaskOrigin:
                var maskOriginValue = ToBoxes(value);
                if (!CssValue.AreEqual(Effect.MaskOrigin, maskOriginValue))
                {
                    ChangeEffect().MaskOrigin = maskOriginValue;
                }

                break;
            case CssPropertyId.MaskRepeat:
                var maskRepeatValue = ToValue(value);
                if (!CssValue.AreEqual(Effect.MaskRepeat, maskRepeatValue))
                {
                    ChangeEffect().MaskRepeat = maskRepeatValue;
                }

                break;
            case CssPropertyId.MaskSize:
                var maskSizeValue = ToImageSizes(value);
                if (!CssValue.AreEqual(Effect.MaskSize, maskSizeValue))
                {
                    ChangeEffect().MaskSize = maskSizeValue;
                }

                break;
            case CssPropertyId.MaskType:
                var maskTypeValue = ToKeyword(value);
                if (Effect.MaskType != maskTypeValue)
                {
                    ChangeEffect().MaskType = maskTypeValue;
                }

                break;
            case CssPropertyId.MathDepth:
                var mathDepthValue = ToMathDepth(value);
                if (User.MathDepth != mathDepthValue)
                {
                    ChangeUser().MathDepth = mathDepthValue;
                }

                break;
            case CssPropertyId.MathShift:
                var mathShiftValue = ToKeyword(value);
                if (User.MathShift != mathShiftValue)
                {
                    ChangeUser().MathShift = mathShiftValue;
                }

                break;
            case CssPropertyId.MathStyle:
                var mathStyleValue = ToKeyword(value);
                if (User.MathStyle != mathStyleValue)
                {
                    ChangeUser().MathStyle = mathStyleValue;
                }

                break;
            case CssPropertyId.MaxHeight:
                var maxHeightValue = ToLength(value);
                if (Box.MaxHeight != maxHeightValue)
                {
                    ChangeBox().MaxHeight = maxHeightValue;
                }

                break;
            case CssPropertyId.MaxWidth:
                var maxWidthValue = ToLength(value);
                if (Box.MaxWidth != maxWidthValue)
                {
                    ChangeBox().MaxWidth = maxWidthValue;
                }

                break;
            case CssPropertyId.MinHeight:
                var minHeightValue = ToLength(value);
                if (Box.MinHeight != minHeightValue)
                {
                    ChangeBox().MinHeight = minHeightValue;
                }

                break;
            case CssPropertyId.MinWidth:
                var minWidthValue = ToLength(value);
                if (Box.MinWidth != minWidthValue)
                {
                    ChangeBox().MinWidth = minWidthValue;
                }

                break;
            case CssPropertyId.MixBlendMode:
                var mixBlendModeValue = ToKeyword(value);
                if (Effect.MixBlendMode != mixBlendModeValue)
                {
                    ChangeEffect().MixBlendMode = mixBlendModeValue;
                }

                break;
            case CssPropertyId.ObjectFit:
                var objectFitValue = ToKeyword(value);
                if (Effect.ObjectFit != objectFitValue)
                {
                    ChangeEffect().ObjectFit = objectFitValue;
                }

                break;
            case CssPropertyId.ObjectPosition:
                var objectPositionValue = ToPosition(value);
                if (!CssValue.AreEqual(Effect.ObjectPosition, objectPositionValue))
                {
                    ChangeEffect().ObjectPosition = objectPositionValue;
                }

                break;
            case CssPropertyId.ObjectViewBox:
                var objectViewBoxValue = ToValue(value);
                if (!CssValue.AreEqual(Effect.ObjectViewBox, objectViewBoxValue))
                {
                    ChangeEffect().ObjectViewBox = objectViewBoxValue;
                }

                break;
            case CssPropertyId.OffsetAnchor:
                var offsetAnchorValue = ToPosition(value);
                if (!CssValue.AreEqual(Rare.OffsetAnchor, offsetAnchorValue))
                {
                    ChangeRare().OffsetAnchor = offsetAnchorValue;
                }

                break;
            case CssPropertyId.OffsetDistance:
                var offsetDistanceValue = ToValue(value);
                if (!CssValue.AreEqual(Rare.OffsetDistance, offsetDistanceValue))
                {
                    ChangeRare().OffsetDistance = offsetDistanceValue;
                }

                break;
            case CssPropertyId.OffsetPath:
                var offsetPathValue = ToValue(value);
                if (!CssValue.AreEqual(Rare.OffsetPath, offsetPathValue))
                {
                    ChangeRare().OffsetPath = offsetPathValue;
                }

                break;
            case CssPropertyId.OffsetPosition:
                var offsetPositionValue = ToPosition(value);
                if (!CssValue.AreEqual(Rare.OffsetPosition, offsetPositionValue))
                {
                    ChangeRare().OffsetPosition = offsetPositionValue;
                }

                break;
            case CssPropertyId.OffsetRotate:
                var offsetRotateValue = ToPathRotation(value);
                if (!CssValue.AreEqual(Rare.OffsetRotate, offsetRotateValue))
                {
                    ChangeRare().OffsetRotate = offsetRotateValue;
                }

                break;
            case CssPropertyId.Opacity:
                var opacityValue = ToFraction(value);
                if (Effect.Opacity != opacityValue)
                {
                    ChangeEffect().Opacity = opacityValue;
                }

                break;
            case CssPropertyId.Order:
                var orderValue = ToInteger(value);
                if (Flex.Order != orderValue)
                {
                    ChangeFlex().Order = orderValue;
                }

                break;
            case CssPropertyId.Orphans:
                var orphansValue = ToInteger(value);
                if (List.Orphans != orphansValue)
                {
                    ChangeList().Orphans = orphansValue;
                }

                break;
            case CssPropertyId.OutlineColor:
                var outlineColorValue = ToColor(value);
                if (Border.OutlineColor != outlineColorValue)
                {
                    ChangeBorder().OutlineColor = outlineColorValue;
                }

                break;
            case CssPropertyId.OutlineOffset:
                var outlineOffsetValue = ToLineDistance(value);
                if (Border.OutlineOffset != outlineOffsetValue)
                {
                    ChangeBorder().OutlineOffset = outlineOffsetValue;
                }

                break;
            case CssPropertyId.OutlineStyle:
                var outlineStyleValue = ToKeyword(value);
                if (Border.OutlineStyle != outlineStyleValue)
                {
                    ChangeBorder().OutlineStyle = outlineStyleValue;
                }

                break;
            case CssPropertyId.OutlineWidth:
                var outlineWidthValue = ToLineWidth(value);
                if (Border.OutlineWidth != outlineWidthValue)
                {
                    ChangeBorder().OutlineWidth = outlineWidthValue;
                }

                break;
            case CssPropertyId.OverflowAnchor:
                var overflowAnchorValue = ToKeyword(value);
                if (Scroll.OverflowAnchor != overflowAnchorValue)
                {
                    ChangeScroll().OverflowAnchor = overflowAnchorValue;
                }

                break;
            case CssPropertyId.OverflowClipMargin:
                var overflowClipMarginValue = ToValue(value);
                if (!CssValue.AreEqual(Scroll.OverflowClipMargin, overflowClipMarginValue))
                {
                    ChangeScroll().OverflowClipMargin = overflowClipMarginValue;
                }

                break;
            case CssPropertyId.OverflowWrap:
                var overflowWrapValue = ToKeyword(value);
                if (Text.OverflowWrap != overflowWrapValue)
                {
                    ChangeText().OverflowWrap = overflowWrapValue;
                }

                break;
            case CssPropertyId.OverflowX:
                var overflowXValue = ToKeyword(value);
                if (Box.OverflowX != overflowXValue)
                {
                    ChangeBox().OverflowX = overflowXValue;
                }

                break;
            case CssPropertyId.OverflowY:
                var overflowYValue = ToKeyword(value);
                if (Box.OverflowY != overflowYValue)
                {
                    ChangeBox().OverflowY = overflowYValue;
                }

                break;
            case CssPropertyId.Overlay:
                var overlayValue = ToKeyword(value);
                if (Rare.Overlay != overlayValue)
                {
                    ChangeRare().Overlay = overlayValue;
                }

                break;
            case CssPropertyId.OverscrollBehaviorX:
                var overscrollBehaviorXValue = ToKeyword(value);
                if (Scroll.OverscrollBehaviorX != overscrollBehaviorXValue)
                {
                    ChangeScroll().OverscrollBehaviorX = overscrollBehaviorXValue;
                }

                break;
            case CssPropertyId.OverscrollBehaviorY:
                var overscrollBehaviorYValue = ToKeyword(value);
                if (Scroll.OverscrollBehaviorY != overscrollBehaviorYValue)
                {
                    ChangeScroll().OverscrollBehaviorY = overscrollBehaviorYValue;
                }

                break;
            case CssPropertyId.PaddingBottom:
                var paddingBottomValue = ToLength(value);
                if (Edge.PaddingBottom != paddingBottomValue)
                {
                    ChangeEdge().PaddingBottom = paddingBottomValue;
                }

                break;
            case CssPropertyId.PaddingLeft:
                var paddingLeftValue = ToLength(value);
                if (Edge.PaddingLeft != paddingLeftValue)
                {
                    ChangeEdge().PaddingLeft = paddingLeftValue;
                }

                break;
            case CssPropertyId.PaddingRight:
                var paddingRightValue = ToLength(value);
                if (Edge.PaddingRight != paddingRightValue)
                {
                    ChangeEdge().PaddingRight = paddingRightValue;
                }

                break;
            case CssPropertyId.PaddingTop:
                var paddingTopValue = ToLength(value);
                if (Edge.PaddingTop != paddingTopValue)
                {
                    ChangeEdge().PaddingTop = paddingTopValue;
                }

                break;
            case CssPropertyId.Page:
                var pageValue = ToValue(value);
                if (!CssValue.AreEqual(Column.Page, pageValue))
                {
                    ChangeColumn().Page = pageValue;
                }

                break;
            case CssPropertyId.PageMarginSafety:
                var pageMarginSafetyValue = ToKeyword(value);
                if (Column.PageMarginSafety != pageMarginSafetyValue)
                {
                    ChangeColumn().PageMarginSafety = pageMarginSafetyValue;
                }

                break;
            case CssPropertyId.PageOrientation:
                var pageOrientationValue = ToKeyword(value);
                if (Column.PageOrientation != pageOrientationValue)
                {
                    ChangeColumn().PageOrientation = pageOrientationValue;
                }

                break;
            case CssPropertyId.PaintOrder:
                var paintOrderValue = ToValue(value);
                if (!CssValue.AreEqual(Shape.PaintOrder, paintOrderValue))
                {
                    ChangeShape().PaintOrder = paintOrderValue;
                }

                break;
            case CssPropertyId.Perspective:
                var perspectiveValue = ToValue(value);
                if (!CssValue.AreEqual(Effect.Perspective, perspectiveValue))
                {
                    ChangeEffect().Perspective = perspectiveValue;
                }

                break;
            case CssPropertyId.PerspectiveOrigin:
                var perspectiveOriginValue = ToPosition(value);
                if (!CssValue.AreEqual(Effect.PerspectiveOrigin, perspectiveOriginValue))
                {
                    ChangeEffect().PerspectiveOrigin = perspectiveOriginValue;
                }

                break;
            case CssPropertyId.PointerEvents:
                var pointerEventsValue = ToKeyword(value);
                if (User.PointerEvents != pointerEventsValue)
                {
                    ChangeUser().PointerEvents = pointerEventsValue;
                }

                break;
            case CssPropertyId.Position:
                var positionValue = ToKeyword(value);
                if (Box.Position != positionValue)
                {
                    ChangeBox().Position = positionValue;
                }

                break;
            case CssPropertyId.PositionAnchor:
                var positionAnchorValue = ToValue(value);
                if (!CssValue.AreEqual(Rare.PositionAnchor, positionAnchorValue))
                {
                    ChangeRare().PositionAnchor = positionAnchorValue;
                }

                break;
            case CssPropertyId.PositionArea:
                var positionAreaValue = ToValue(value);
                if (!CssValue.AreEqual(Rare.PositionArea, positionAreaValue))
                {
                    ChangeRare().PositionArea = positionAreaValue;
                }

                break;
            case CssPropertyId.PositionTryFallbacks:
                var positionTryFallbacksValue = ToValue(value);
                if (!CssValue.AreEqual(Rare.PositionTryFallbacks, positionTryFallbacksValue))
                {
                    ChangeRare().PositionTryFallbacks = positionTryFallbacksValue;
                }

                break;
            case CssPropertyId.PositionTryOrder:
                var positionTryOrderValue = ToKeyword(value);
                if (Rare.PositionTryOrder != positionTryOrderValue)
                {
                    ChangeRare().PositionTryOrder = positionTryOrderValue;
                }

                break;
            case CssPropertyId.PositionVisibility:
                var positionVisibilityValue = ToValue(value);
                if (!CssValue.AreEqual(Rare.PositionVisibility, positionVisibilityValue))
                {
                    ChangeRare().PositionVisibility = positionVisibilityValue;
                }

                break;
            case CssPropertyId.PrintColorAdjust:
                var printColorAdjustValue = ToKeyword(value);
                if (User.PrintColorAdjust != printColorAdjustValue)
                {
                    ChangeUser().PrintColorAdjust = printColorAdjustValue;
                }

                break;
            case CssPropertyId.Quotes:
                var quotesValue = ToValue(value);
                if (!CssValue.AreEqual(List.Quotes, quotesValue))
                {
                    ChangeList().Quotes = quotesValue;
                }

                break;
            case CssPropertyId.R:
                var rValue = ToSvgLength(value);
                if (Geometry.R != rValue)
                {
                    ChangeGeometry().R = rValue;
                }

                break;
            case CssPropertyId.ReadingFlow:
                var readingFlowValue = ToKeyword(value);
                if (Rare.ReadingFlow != readingFlowValue)
                {
                    ChangeRare().ReadingFlow = readingFlowValue;
                }

                break;
            case CssPropertyId.ReadingOrder:
                var readingOrderValue = ToInteger(value);
                if (Rare.ReadingOrder != readingOrderValue)
                {
                    ChangeRare().ReadingOrder = readingOrderValue;
                }

                break;
            case CssPropertyId.Resize:
                var resizeValue = ToKeyword(value);
                if (Rare.Resize != resizeValue)
                {
                    ChangeRare().Resize = resizeValue;
                }

                break;
            case CssPropertyId.Right:
                var rightValue = ToLength(value);
                if (Box.Right != rightValue)
                {
                    ChangeBox().Right = rightValue;
                }

                break;
            case CssPropertyId.Rotate:
                var rotateValue = ToValue(value);
                if (!CssValue.AreEqual(Effect.Rotate, rotateValue))
                {
                    ChangeEffect().Rotate = rotateValue;
                }

                break;
            case CssPropertyId.RowGap:
                var rowGapValue = ToLength(value);
                if (Flex.RowGap != rowGapValue)
                {
                    ChangeFlex().RowGap = rowGapValue;
                }

                break;
            case CssPropertyId.RowRuleBreak:
                var rowRuleBreakValue = ToKeyword(value);
                if (Column.RowRuleBreak != rowRuleBreakValue)
                {
                    ChangeColumn().RowRuleBreak = rowRuleBreakValue;
                }

                break;
            case CssPropertyId.RowRuleColor:
                var rowRuleColorValue = ToValue(value);
                if (!CssValue.AreEqual(Column.RowRuleColor, rowRuleColorValue))
                {
                    ChangeColumn().RowRuleColor = rowRuleColorValue;
                }

                break;
            case CssPropertyId.RowRuleInsetCapEnd:
                var rowRuleInsetCapEndValue = ToValue(value);
                if (!CssValue.AreEqual(Column.RowRuleInsetCapEnd, rowRuleInsetCapEndValue))
                {
                    ChangeColumn().RowRuleInsetCapEnd = rowRuleInsetCapEndValue;
                }

                break;
            case CssPropertyId.RowRuleInsetCapStart:
                var rowRuleInsetCapStartValue = ToValue(value);
                if (!CssValue.AreEqual(Column.RowRuleInsetCapStart, rowRuleInsetCapStartValue))
                {
                    ChangeColumn().RowRuleInsetCapStart = rowRuleInsetCapStartValue;
                }

                break;
            case CssPropertyId.RowRuleInsetJunctionEnd:
                var rowRuleInsetJunctionEndValue = ToValue(value);
                if (!CssValue.AreEqual(Column.RowRuleInsetJunctionEnd, rowRuleInsetJunctionEndValue))
                {
                    ChangeColumn().RowRuleInsetJunctionEnd = rowRuleInsetJunctionEndValue;
                }

                break;
            case CssPropertyId.RowRuleInsetJunctionStart:
                var rowRuleInsetJunctionStartValue = ToValue(value);
                if (!CssValue.AreEqual(Column.RowRuleInsetJunctionStart, rowRuleInsetJunctionStartValue))
                {
                    ChangeColumn().RowRuleInsetJunctionStart = rowRuleInsetJunctionStartValue;
                }

                break;
            case CssPropertyId.RowRuleStyle:
                var rowRuleStyleValue = ToValue(value);
                if (!CssValue.AreEqual(Column.RowRuleStyle, rowRuleStyleValue))
                {
                    ChangeColumn().RowRuleStyle = rowRuleStyleValue;
                }

                break;
            case CssPropertyId.RowRuleVisibilityItems:
                var rowRuleVisibilityItemsValue = ToKeyword(value);
                if (Column.RowRuleVisibilityItems != rowRuleVisibilityItemsValue)
                {
                    ChangeColumn().RowRuleVisibilityItems = rowRuleVisibilityItemsValue;
                }

                break;
            case CssPropertyId.RowRuleWidth:
                var rowRuleWidthValue = ToLineWidths(value);
                if (!CssValue.AreEqual(Column.RowRuleWidth, rowRuleWidthValue))
                {
                    ChangeColumn().RowRuleWidth = rowRuleWidthValue;
                }

                break;
            case CssPropertyId.RubyAlign:
                var rubyAlignValue = ToKeyword(value);
                if (Text.RubyAlign != rubyAlignValue)
                {
                    ChangeText().RubyAlign = rubyAlignValue;
                }

                break;
            case CssPropertyId.RubyOverhang:
                var rubyOverhangValue = ToValue(value);
                if (!CssValue.AreEqual(Text.RubyOverhang, rubyOverhangValue))
                {
                    ChangeText().RubyOverhang = rubyOverhangValue;
                }

                break;
            case CssPropertyId.RubyPosition:
                var rubyPositionValue = ToValue(value);
                if (!CssValue.AreEqual(Text.RubyPosition, rubyPositionValue))
                {
                    ChangeText().RubyPosition = rubyPositionValue;
                }

                break;
            case CssPropertyId.RuleOverlap:
                var ruleOverlapValue = ToKeyword(value);
                if (Column.RuleOverlap != ruleOverlapValue)
                {
                    ChangeColumn().RuleOverlap = ruleOverlapValue;
                }

                break;
            case CssPropertyId.Rx:
                var rxValue = ToSvgLength(value);
                if (Geometry.Rx != rxValue)
                {
                    ChangeGeometry().Rx = rxValue;
                }

                break;
            case CssPropertyId.Ry:
                var ryValue = ToSvgLength(value);
                if (Geometry.Ry != ryValue)
                {
                    ChangeGeometry().Ry = ryValue;
                }

                break;
            case CssPropertyId.Scale:
                var scaleValue = ToScale(value);
                if (!CssValue.AreEqual(Effect.Scale, scaleValue))
                {
                    ChangeEffect().Scale = scaleValue;
                }

                break;
            case CssPropertyId.ScrollAxisLock:
                var scrollAxisLockValue = ToKeyword(value);
                if (Scroll.ScrollAxisLock != scrollAxisLockValue)
                {
                    ChangeScroll().ScrollAxisLock = scrollAxisLockValue;
                }

                break;
            case CssPropertyId.ScrollBehavior:
                var scrollBehaviorValue = ToKeyword(value);
                if (Scroll.ScrollBehavior != scrollBehaviorValue)
                {
                    ChangeScroll().ScrollBehavior = scrollBehaviorValue;
                }

                break;
            case CssPropertyId.ScrollInitialTarget:
                var scrollInitialTargetValue = ToKeyword(value);
                if (Scroll.ScrollInitialTarget != scrollInitialTargetValue)
                {
                    ChangeScroll().ScrollInitialTarget = scrollInitialTargetValue;
                }

                break;
            case CssPropertyId.ScrollMarginBottom:
                var scrollMarginBottomValue = ToPixels(value);
                if (Scroll.ScrollMarginBottom != scrollMarginBottomValue)
                {
                    ChangeScroll().ScrollMarginBottom = scrollMarginBottomValue;
                }

                break;
            case CssPropertyId.ScrollMarginLeft:
                var scrollMarginLeftValue = ToPixels(value);
                if (Scroll.ScrollMarginLeft != scrollMarginLeftValue)
                {
                    ChangeScroll().ScrollMarginLeft = scrollMarginLeftValue;
                }

                break;
            case CssPropertyId.ScrollMarginRight:
                var scrollMarginRightValue = ToPixels(value);
                if (Scroll.ScrollMarginRight != scrollMarginRightValue)
                {
                    ChangeScroll().ScrollMarginRight = scrollMarginRightValue;
                }

                break;
            case CssPropertyId.ScrollMarginTop:
                var scrollMarginTopValue = ToPixels(value);
                if (Scroll.ScrollMarginTop != scrollMarginTopValue)
                {
                    ChangeScroll().ScrollMarginTop = scrollMarginTopValue;
                }

                break;
            case CssPropertyId.ScrollMarkerGroup:
                var scrollMarkerGroupValue = ToValue(value);
                if (!CssValue.AreEqual(Scroll.ScrollMarkerGroup, scrollMarkerGroupValue))
                {
                    ChangeScroll().ScrollMarkerGroup = scrollMarkerGroupValue;
                }

                break;
            case CssPropertyId.ScrollPaddingBottom:
                var scrollPaddingBottomValue = ToLength(value);
                if (Scroll.ScrollPaddingBottom != scrollPaddingBottomValue)
                {
                    ChangeScroll().ScrollPaddingBottom = scrollPaddingBottomValue;
                }

                break;
            case CssPropertyId.ScrollPaddingLeft:
                var scrollPaddingLeftValue = ToLength(value);
                if (Scroll.ScrollPaddingLeft != scrollPaddingLeftValue)
                {
                    ChangeScroll().ScrollPaddingLeft = scrollPaddingLeftValue;
                }

                break;
            case CssPropertyId.ScrollPaddingRight:
                var scrollPaddingRightValue = ToLength(value);
                if (Scroll.ScrollPaddingRight != scrollPaddingRightValue)
                {
                    ChangeScroll().ScrollPaddingRight = scrollPaddingRightValue;
                }

                break;
            case CssPropertyId.ScrollPaddingTop:
                var scrollPaddingTopValue = ToLength(value);
                if (Scroll.ScrollPaddingTop != scrollPaddingTopValue)
                {
                    ChangeScroll().ScrollPaddingTop = scrollPaddingTopValue;
                }

                break;
            case CssPropertyId.ScrollSnapAlign:
                var scrollSnapAlignValue = ToValue(value);
                if (!CssValue.AreEqual(Scroll.ScrollSnapAlign, scrollSnapAlignValue))
                {
                    ChangeScroll().ScrollSnapAlign = scrollSnapAlignValue;
                }

                break;
            case CssPropertyId.ScrollSnapStop:
                var scrollSnapStopValue = ToKeyword(value);
                if (Scroll.ScrollSnapStop != scrollSnapStopValue)
                {
                    ChangeScroll().ScrollSnapStop = scrollSnapStopValue;
                }

                break;
            case CssPropertyId.ScrollSnapType:
                var scrollSnapTypeValue = ToValue(value);
                if (!CssValue.AreEqual(Scroll.ScrollSnapType, scrollSnapTypeValue))
                {
                    ChangeScroll().ScrollSnapType = scrollSnapTypeValue;
                }

                break;
            case CssPropertyId.ScrollTargetGroup:
                var scrollTargetGroupValue = ToKeyword(value);
                if (Scroll.ScrollTargetGroup != scrollTargetGroupValue)
                {
                    ChangeScroll().ScrollTargetGroup = scrollTargetGroupValue;
                }

                break;
            case CssPropertyId.ScrollTimelineAxis:
                var scrollTimelineAxisValue = ToValue(value);
                if (!CssValue.AreEqual(Scroll.ScrollTimelineAxis, scrollTimelineAxisValue))
                {
                    ChangeScroll().ScrollTimelineAxis = scrollTimelineAxisValue;
                }

                break;
            case CssPropertyId.ScrollTimelineName:
                var scrollTimelineNameValue = ToValue(value);
                if (!CssValue.AreEqual(Scroll.ScrollTimelineName, scrollTimelineNameValue))
                {
                    ChangeScroll().ScrollTimelineName = scrollTimelineNameValue;
                }

                break;
            case CssPropertyId.ScrollbarColor:
                var scrollbarColorValue = ToValue(value);
                if (!CssValue.AreEqual(User.ScrollbarColor, scrollbarColorValue))
                {
                    ChangeUser().ScrollbarColor = scrollbarColorValue;
                }

                break;
            case CssPropertyId.ScrollbarGutter:
                var scrollbarGutterValue = ToValue(value);
                if (!CssValue.AreEqual(Scroll.ScrollbarGutter, scrollbarGutterValue))
                {
                    ChangeScroll().ScrollbarGutter = scrollbarGutterValue;
                }

                break;
            case CssPropertyId.ScrollbarWidth:
                var scrollbarWidthValue = ToKeyword(value);
                if (Scroll.ScrollbarWidth != scrollbarWidthValue)
                {
                    ChangeScroll().ScrollbarWidth = scrollbarWidthValue;
                }

                break;
            case CssPropertyId.ShapeImageThreshold:
                var shapeImageThresholdValue = ToFraction(value);
                if (Rare.ShapeImageThreshold != shapeImageThresholdValue)
                {
                    ChangeRare().ShapeImageThreshold = shapeImageThresholdValue;
                }

                break;
            case CssPropertyId.ShapeMargin:
                var shapeMarginValue = ToValue(value);
                if (!CssValue.AreEqual(Rare.ShapeMargin, shapeMarginValue))
                {
                    ChangeRare().ShapeMargin = shapeMarginValue;
                }

                break;
            case CssPropertyId.ShapeOutside:
                var shapeOutsideValue = ToValue(value);
                if (!CssValue.AreEqual(Rare.ShapeOutside, shapeOutsideValue))
                {
                    ChangeRare().ShapeOutside = shapeOutsideValue;
                }

                break;
            case CssPropertyId.ShapeRendering:
                var shapeRenderingValue = ToKeyword(value);
                if (Shape.ShapeRendering != shapeRenderingValue)
                {
                    ChangeShape().ShapeRendering = shapeRenderingValue;
                }

                break;
            case CssPropertyId.Size:
                var sizeValue = ToValue(value);
                if (!CssValue.AreEqual(Column.Size, sizeValue))
                {
                    ChangeColumn().Size = sizeValue;
                }

                break;
            case CssPropertyId.Speak:
                var speakValue = ToKeyword(value);
                if (User.Speak != speakValue)
                {
                    ChangeUser().Speak = speakValue;
                }

                break;
            case CssPropertyId.StopColor:
                var stopColorValue = ToColor(value);
                if (Geometry.StopColor != stopColorValue)
                {
                    ChangeGeometry().StopColor = stopColorValue;
                }

                break;
            case CssPropertyId.StopOpacity:
                var stopOpacityValue = ToFraction(value);
                if (Geometry.StopOpacity != stopOpacityValue)
                {
                    ChangeGeometry().StopOpacity = stopOpacityValue;
                }

                break;
            case CssPropertyId.Stroke:
                var strokeValue = ToValue(value);
                if (!CssValue.AreEqual(Shape.Stroke, strokeValue))
                {
                    ChangeShape().Stroke = strokeValue;
                }

                break;
            case CssPropertyId.StrokeDasharray:
                var strokeDasharrayValue = ToDashes(value);
                if (!CssValue.AreEqual(Shape.StrokeDasharray, strokeDasharrayValue))
                {
                    ChangeShape().StrokeDasharray = strokeDasharrayValue;
                }

                break;
            case CssPropertyId.StrokeDashoffset:
                var strokeDashoffsetValue = ToSvgLength(value);
                if (Shape.StrokeDashoffset != strokeDashoffsetValue)
                {
                    ChangeShape().StrokeDashoffset = strokeDashoffsetValue;
                }

                break;
            case CssPropertyId.StrokeLinecap:
                var strokeLinecapValue = ToKeyword(value);
                if (Shape.StrokeLinecap != strokeLinecapValue)
                {
                    ChangeShape().StrokeLinecap = strokeLinecapValue;
                }

                break;
            case CssPropertyId.StrokeLinejoin:
                var strokeLinejoinValue = ToKeyword(value);
                if (Shape.StrokeLinejoin != strokeLinejoinValue)
                {
                    ChangeShape().StrokeLinejoin = strokeLinejoinValue;
                }

                break;
            case CssPropertyId.StrokeMiterlimit:
                var strokeMiterlimitValue = ToNumber(value);
                if (Shape.StrokeMiterlimit != strokeMiterlimitValue)
                {
                    ChangeShape().StrokeMiterlimit = strokeMiterlimitValue;
                }

                break;
            case CssPropertyId.StrokeOpacity:
                var strokeOpacityValue = ToFraction(value);
                if (Shape.StrokeOpacity != strokeOpacityValue)
                {
                    ChangeShape().StrokeOpacity = strokeOpacityValue;
                }

                break;
            case CssPropertyId.StrokeWidth:
                var strokeWidthValue = ToSvgLength(value);
                if (Shape.StrokeWidth != strokeWidthValue)
                {
                    ChangeShape().StrokeWidth = strokeWidthValue;
                }

                break;
            case CssPropertyId.TabSize:
                var tabSizeValue = ToLength(value);
                if (Text.TabSize != tabSizeValue)
                {
                    ChangeText().TabSize = tabSizeValue;
                }

                break;
            case CssPropertyId.TableLayout:
                var tableLayoutValue = ToKeyword(value);
                if (Box.TableLayout != tableLayoutValue)
                {
                    ChangeBox().TableLayout = tableLayoutValue;
                }

                break;
            case CssPropertyId.TextAlign:
                var textAlignValue = ToKeyword(value);
                if (Text.TextAlign != textAlignValue)
                {
                    ChangeText().TextAlign = textAlignValue;
                }

                break;
            case CssPropertyId.TextAlignLast:
                var textAlignLastValue = ToKeyword(value);
                if (Text.TextAlignLast != textAlignLastValue)
                {
                    ChangeText().TextAlignLast = textAlignLastValue;
                }

                break;
            case CssPropertyId.TextAnchor:
                var textAnchorValue = ToKeyword(value);
                if (Shape.TextAnchor != textAnchorValue)
                {
                    ChangeShape().TextAnchor = textAnchorValue;
                }

                break;
            case CssPropertyId.TextAutospace:
                var textAutospaceValue = ToKeyword(value);
                if (Text.TextAutospace != textAutospaceValue)
                {
                    ChangeText().TextAutospace = textAutospaceValue;
                }

                break;
            case CssPropertyId.TextBoxEdge:
                var textBoxEdgeValue = ToValue(value);
                if (!CssValue.AreEqual(Text.TextBoxEdge, textBoxEdgeValue))
                {
                    ChangeText().TextBoxEdge = textBoxEdgeValue;
                }

                break;
            case CssPropertyId.TextBoxTrim:
                var textBoxTrimValue = ToKeyword(value);
                if (Rare.TextBoxTrim != textBoxTrimValue)
                {
                    ChangeRare().TextBoxTrim = textBoxTrimValue;
                }

                break;
            case CssPropertyId.TextCombineUpright:
                var textCombineUprightValue = ToKeyword(value);
                if (Text.TextCombineUpright != textCombineUprightValue)
                {
                    ChangeText().TextCombineUpright = textCombineUprightValue;
                }

                break;
            case CssPropertyId.TextDecorationColor:
                var textDecorationColorValue = ToColor(value);
                if (Decoration.TextDecorationColor != textDecorationColorValue)
                {
                    ChangeDecoration().TextDecorationColor = textDecorationColorValue;
                }

                break;
            case CssPropertyId.TextDecorationInset:
                var textDecorationInsetValue = ToValue(value);
                if (!CssValue.AreEqual(Decoration.TextDecorationInset, textDecorationInsetValue))
                {
                    ChangeDecoration().TextDecorationInset = textDecorationInsetValue;
                }

                break;
            case CssPropertyId.TextDecorationLine:
                var textDecorationLineValue = ToLines(value);
                if (Decoration.TextDecorationLine != textDecorationLineValue)
                {
                    ChangeDecoration().TextDecorationLine = textDecorationLineValue;
                }

                break;
            case CssPropertyId.TextDecorationSkipInk:
                var textDecorationSkipInkValue = ToKeyword(value);
                if (Text.TextDecorationSkipInk != textDecorationSkipInkValue)
                {
                    ChangeText().TextDecorationSkipInk = textDecorationSkipInkValue;
                }

                break;
            case CssPropertyId.TextDecorationStyle:
                var textDecorationStyleValue = ToKeyword(value);
                if (Decoration.TextDecorationStyle != textDecorationStyleValue)
                {
                    ChangeDecoration().TextDecorationStyle = textDecorationStyleValue;
                }

                break;
            case CssPropertyId.TextDecorationThickness:
                var textDecorationThicknessValue = ToLength(value);
                if (Decoration.TextDecorationThickness != textDecorationThicknessValue)
                {
                    ChangeDecoration().TextDecorationThickness = textDecorationThicknessValue;
                }

                break;
            case CssPropertyId.TextEmphasisColor:
                var textEmphasisColorValue = ToColor(value);
                if (Text.TextEmphasisColor != textEmphasisColorValue)
                {
                    ChangeText().TextEmphasisColor = textEmphasisColorValue;
                }

                break;
            case CssPropertyId.TextEmphasisPosition:
                var textEmphasisPositionValue = ToEmphasisPosition(value);
                if (!CssValue.AreEqual(Text.TextEmphasisPosition, textEmphasisPositionValue))
                {
                    ChangeText().TextEmphasisPosition = textEmphasisPositionValue;
                }

                break;
            case CssPropertyId.TextEmphasisStyle:
                var textEmphasisStyleValue = ToEmphasis(value);
                if (!CssValue.AreEqual(Text.TextEmphasisStyle, textEmphasisStyleValue))
                {
                    ChangeText().TextEmphasisStyle = textEmphasisStyleValue;
                }

                break;
            case CssPropertyId.TextFit:
                var textFitValue = ToValue(value);
                if (!CssValue.AreEqual(Text.TextFit, textFitValue))
                {
                    ChangeText().TextFit = textFitValue;
                }

                break;
            case CssPropertyId.TextIndent:
                var textIndentValue = ToValue(value);
                if (!CssValue.AreEqual(Text.TextIndent, textIndentValue))
                {
                    ChangeText().TextIndent = textIndentValue;
                }

                break;
            case CssPropertyId.TextJustify:
                var textJustifyValue = ToKeyword(value);
                if (Text.TextJustify != textJustifyValue)
                {
                    ChangeText().TextJustify = textJustifyValue;
                }

                break;
            case CssPropertyId.TextOrientation:
                var textOrientationValue = ToKeyword(value);
                if (Text.TextOrientation != textOrientationValue)
                {
                    ChangeText().TextOrientation = textOrientationValue;
                }

                break;
            case CssPropertyId.TextOverflow:
                var textOverflowValue = ToValue(value);
                if (!CssValue.AreEqual(Box.TextOverflow, textOverflowValue))
                {
                    ChangeBox().TextOverflow = textOverflowValue;
                }

                break;
            case CssPropertyId.TextRendering:
                var textRenderingValue = ToKeyword(value);
                if (Font.TextRendering != textRenderingValue)
                {
                    ChangeFont().TextRendering = textRenderingValue;
                }

                break;
            case CssPropertyId.TextShadow:
                var textShadowValue = ToValue(value);
                if (!CssValue.AreEqual(Text.TextShadow, textShadowValue))
                {
                    ChangeText().TextShadow = textShadowValue;
                }

                break;
            case CssPropertyId.TextSizeAdjust:
                var textSizeAdjustValue = ToTextAdjustment(value);
                if (Font.TextSizeAdjust != textSizeAdjustValue)
                {
                    ChangeFont().TextSizeAdjust = textSizeAdjustValue;
                }

                break;
            case CssPropertyId.TextSpacingTrim:
                var textSpacingTrimValue = ToKeyword(value);
                if (Font.TextSpacingTrim != textSpacingTrimValue)
                {
                    ChangeFont().TextSpacingTrim = textSpacingTrimValue;
                }

                break;
            case CssPropertyId.TextTransform:
                var textTransformValue = ToKeyword(value);
                if (Text.TextTransform != textTransformValue)
                {
                    ChangeText().TextTransform = textTransformValue;
                }

                break;
            case CssPropertyId.TextUnderlineOffset:
                var textUnderlineOffsetValue = ToLength(value);
                if (Text.TextUnderlineOffset != textUnderlineOffsetValue)
                {
                    ChangeText().TextUnderlineOffset = textUnderlineOffsetValue;
                }

                break;
            case CssPropertyId.TextUnderlinePosition:
                var textUnderlinePositionValue = ToValue(value);
                if (!CssValue.AreEqual(Text.TextUnderlinePosition, textUnderlinePositionValue))
                {
                    ChangeText().TextUnderlinePosition = textUnderlinePositionValue;
                }

                break;
            case CssPropertyId.TextWrapMode:
                var textWrapModeValue = ToKeyword(value);
                if (Text.TextWrapMode != textWrapModeValue)
                {
                    ChangeText().TextWrapMode = textWrapModeValue;
                }

                break;
            case CssPropertyId.TextWrapStyle:
                var textWrapStyleValue = ToKeyword(value);
                if (Text.TextWrapStyle != textWrapStyleValue)
                {
                    ChangeText().TextWrapStyle = textWrapStyleValue;
                }

                break;
            case CssPropertyId.TimelineScope:
                var timelineScopeValue = ToValue(value);
                if (!CssValue.AreEqual(Motion.TimelineScope, timelineScopeValue))
                {
                    ChangeMotion().TimelineScope = timelineScopeValue;
                }

                break;
            case CssPropertyId.TimelineTriggerActivationRangeEnd:
                var timelineTriggerActivationRangeEndValue = ToValue(value);
                if (!CssValue.AreEqual(Motion.TimelineTriggerActivationRangeEnd, timelineTriggerActivationRangeEndValue))
                {
                    ChangeMotion().TimelineTriggerActivationRangeEnd = timelineTriggerActivationRangeEndValue;
                }

                break;
            case CssPropertyId.TimelineTriggerActivationRangeStart:
                var timelineTriggerActivationRangeStartValue = ToValue(value);
                if (!CssValue.AreEqual(Motion.TimelineTriggerActivationRangeStart, timelineTriggerActivationRangeStartValue))
                {
                    ChangeMotion().TimelineTriggerActivationRangeStart = timelineTriggerActivationRangeStartValue;
                }

                break;
            case CssPropertyId.TimelineTriggerActiveRangeEnd:
                var timelineTriggerActiveRangeEndValue = ToValue(value);
                if (!CssValue.AreEqual(Motion.TimelineTriggerActiveRangeEnd, timelineTriggerActiveRangeEndValue))
                {
                    ChangeMotion().TimelineTriggerActiveRangeEnd = timelineTriggerActiveRangeEndValue;
                }

                break;
            case CssPropertyId.TimelineTriggerActiveRangeStart:
                var timelineTriggerActiveRangeStartValue = ToValue(value);
                if (!CssValue.AreEqual(Motion.TimelineTriggerActiveRangeStart, timelineTriggerActiveRangeStartValue))
                {
                    ChangeMotion().TimelineTriggerActiveRangeStart = timelineTriggerActiveRangeStartValue;
                }

                break;
            case CssPropertyId.TimelineTriggerName:
                var timelineTriggerNameValue = ToValue(value);
                if (!CssValue.AreEqual(Motion.TimelineTriggerName, timelineTriggerNameValue))
                {
                    ChangeMotion().TimelineTriggerName = timelineTriggerNameValue;
                }

                break;
            case CssPropertyId.TimelineTriggerSource:
                var timelineTriggerSourceValue = ToValue(value);
                if (!CssValue.AreEqual(Motion.TimelineTriggerSource, timelineTriggerSourceValue))
                {
                    ChangeMotion().TimelineTriggerSource = timelineTriggerSourceValue;
                }

                break;
            case CssPropertyId.Top:
                var topValue = ToLength(value);
                if (Box.Top != topValue)
                {
                    ChangeBox().Top = topValue;
                }

                break;
            case CssPropertyId.TouchAction:
                var touchActionValue = ToValue(value);
                if (!CssValue.AreEqual(Rare.TouchAction, touchActionValue))
                {
                    ChangeRare().TouchAction = touchActionValue;
                }

                break;
            case CssPropertyId.Transform:
                var transformValue = ToValue(value);
                if (!CssValue.AreEqual(Effect.Transform, transformValue))
                {
                    ChangeEffect().Transform = transformValue;
                }

                break;
            case CssPropertyId.TransformBox:
                var transformBoxValue = ToKeyword(value);
                if (Effect.TransformBox != transformBoxValue)
                {
                    ChangeEffect().TransformBox = transformBoxValue;
                }

                break;
            case CssPropertyId.TransformOrigin:
                var transformOriginValue = ToPosition(value);
                if (!CssValue.AreEqual(Effect.TransformOrigin, transformOriginValue))
                {
                    ChangeEffect().TransformOrigin = transformOriginValue;
                }

                break;
            case CssPropertyId.TransformStyle:
                var transformStyleValue = ToKeyword(value);
                if (Effect.TransformStyle != transformStyleValue)
                {
                    ChangeEffect().TransformStyle = transformStyleValue;
                }

                break;
            case CssPropertyId.TransitionBehavior:
                var transitionBehaviorValue = ToValue(value);
                if (!CssValue.AreEqual(Motion.TransitionBehavior, transitionBehaviorValue))
                {
                    ChangeMotion().TransitionBehavior = transitionBehaviorValue;
                }

                break;
            case CssPropertyId.TransitionDelay:
                var transitionDelayValue = ToValue(value);
                if (!CssValue.AreEqual(Motion.TransitionDelay, transitionDelayValue))
                {
                    ChangeMotion().TransitionDelay = transitionDelayValue;
                }

                break;
            case CssPropertyId.TransitionDuration:
                var transitionDurationValue = ToValue(value);
                if (!CssValue.AreEqual(Motion.TransitionDuration, transitionDurationValue))
                {
                    ChangeMotion().TransitionDuration = transitionDurationValue;
                }

                break;
            case CssPropertyId.TransitionProperty:
                var transitionPropertyValue = ToValue(value);
                if (!CssValue.AreEqual(Motion.TransitionProperty, transitionPropertyValue))
                {
                    ChangeMotion().TransitionProperty = transitionPropertyValue;
                }

                break;
            case CssPropertyId.TransitionTimingFunction:
                var transitionTimingFunctionValue = ToValue(value);
                if (!CssValue.AreEqual(Motion.TransitionTimingFunction, transitionTimingFunctionValue))
                {
                    ChangeMotion().TransitionTimingFunction = transitionTimingFunctionValue;
                }

                break;
            case CssPropertyId.Translate:
                var translateValue = ToValue(value);
                if (!CssValue.AreEqual(Effect.Translate, translateValue))
                {
                    ChangeEffect().Translate = translateValue;
                }

                break;
            case CssPropertyId.TriggerScope:
                var triggerScopeValue = ToValue(value);
                if (!CssValue.AreEqual(Rare.TriggerScope, triggerScopeValue))
                {
                    ChangeRare().TriggerScope = triggerScopeValue;
                }

                break;
            case CssPropertyId.UnicodeBidi:
                var unicodeBidiValue = ToKeyword(value);
                if (Box.UnicodeBidi != unicodeBidiValue)
                {
                    ChangeBox().UnicodeBidi = unicodeBidiValue;
                }

                break;
            case CssPropertyId.UserSelect:
                var userSelectValue = ToKeyword(value);
                if (User.UserSelect != userSelectValue)
                {
                    ChangeUser().UserSelect = userSelectValue;
                }

                break;
            case CssPropertyId.VectorEffect:
                var vectorEffectValue = ToKeyword(value);
                if (Geometry.VectorEffect != vectorEffectValue)
                {
                    ChangeGeometry().VectorEffect = vectorEffectValue;
                }

                break;
            case CssPropertyId.VerticalAlign:
                var verticalAlignValue = ToLength(value);
                if (Box.VerticalAlign != verticalAlignValue)
                {
                    ChangeBox().VerticalAlign = verticalAlignValue;
                }

                break;
            case CssPropertyId.ViewTimelineAxis:
                var viewTimelineAxisValue = ToValue(value);
                if (!CssValue.AreEqual(Motion.ViewTimelineAxis, viewTimelineAxisValue))
                {
                    ChangeMotion().ViewTimelineAxis = viewTimelineAxisValue;
                }

                break;
            case CssPropertyId.ViewTimelineInset:
                var viewTimelineInsetValue = ToValue(value);
                if (!CssValue.AreEqual(Motion.ViewTimelineInset, viewTimelineInsetValue))
                {
                    ChangeMotion().ViewTimelineInset = viewTimelineInsetValue;
                }

                break;
            case CssPropertyId.ViewTimelineName:
                var viewTimelineNameValue = ToValue(value);
                if (!CssValue.AreEqual(Motion.ViewTimelineName, viewTimelineNameValue))
                {
                    ChangeMotion().ViewTimelineName = viewTimelineNameValue;
                }

                break;
            case CssPropertyId.ViewTransitionClass:
                var viewTransitionClassValue = ToValue(value);
                if (!CssValue.AreEqual(Motion.ViewTransitionClass, viewTransitionClassValue))
                {
                    ChangeMotion().ViewTransitionClass = viewTransitionClassValue;
                }

                break;
            case CssPropertyId.ViewTransitionGroup:
                var viewTransitionGroupValue = ToValue(value);
                if (!CssValue.AreEqual(Motion.ViewTransitionGroup, viewTransitionGroupValue))
                {
                    ChangeMotion().ViewTransitionGroup = viewTransitionGroupValue;
                }

                break;
            case CssPropertyId.ViewTransitionName:
                var viewTransitionNameValue = ToValue(value);
                if (!CssValue.AreEqual(Motion.ViewTransitionName, viewTransitionNameValue))
                {
                    ChangeMotion().ViewTransitionName = viewTransitionNameValue;
                }

                break;
            case CssPropertyId.ViewTransitionScope:
                var viewTransitionScopeValue = ToKeyword(value);
                if (Motion.ViewTransitionScope != viewTransitionScopeValue)
                {
                    ChangeMotion().ViewTransitionScope = viewTransitionScopeValue;
                }

                break;
            case CssPropertyId.Visibility:
                var visibilityValue = ToKeyword(value);
                if (Text.Visibility != visibilityValue)
                {
                    ChangeText().Visibility = visibilityValue;
                }

                break;
            case CssPropertyId.WhiteSpaceCollapse:
                var whiteSpaceCollapseValue = ToKeyword(value);
                if (Text.WhiteSpaceCollapse != whiteSpaceCollapseValue)
                {
                    ChangeText().WhiteSpaceCollapse = whiteSpaceCollapseValue;
                }

                break;
            case CssPropertyId.Widows:
                var widowsValue = ToInteger(value);
                if (List.Widows != widowsValue)
                {
                    ChangeList().Widows = widowsValue;
                }

                break;
            case CssPropertyId.Width:
                var widthValue = ToLength(value);
                if (Box.Width != widthValue)
                {
                    ChangeBox().Width = widthValue;
                }

                break;
            case CssPropertyId.WillChange:
                var willChangeValue = ToValue(value);
                if (!CssValue.AreEqual(Effect.WillChange, willChangeValue))
                {
                    ChangeEffect().WillChange = willChangeValue;
                }

                break;
            case CssPropertyId.WindowDrag:
                var windowDragValue = ToKeyword(value);
                if (User.WindowDrag != windowDragValue)
                {
                    ChangeUser().WindowDrag = windowDragValue;
                }

                break;
            case CssPropertyId.WordBreak:
                var wordBreakValue = ToKeyword(value);
                if (Text.WordBreak != wordBreakValue)
                {
                    ChangeText().WordBreak = wordBreakValue;
                }

                break;
            case CssPropertyId.WordSpacing:
                var wordSpacingValue = ToSpacing(value);
                if (Font.WordSpacing != wordSpacingValue)
                {
                    ChangeFont().WordSpacing = wordSpacingValue;
                }

                break;
            case CssPropertyId.WritingMode:
                var writingModeValue = ToKeyword(value);
                if (Text.WritingMode != writingModeValue)
                {
                    ChangeText().WritingMode = writingModeValue;
                }

                break;
            case CssPropertyId.X:
                var xValue = ToSvgLength(value);
                if (Geometry.X != xValue)
                {
                    ChangeGeometry().X = xValue;
                }

                break;
            case CssPropertyId.Y:
                var yValue = ToSvgLength(value);
                if (Geometry.Y != yValue)
                {
                    ChangeGeometry().Y = yValue;
                }

                break;
            case CssPropertyId.ZIndex:
                var zIndexValue = ToWholeNumber(value);
                if (Box.ZIndex != zIndexValue)
                {
                    ChangeBox().ZIndex = zIndexValue;
                }

                break;
            case CssPropertyId.Zoom:
                var zoomValue = ToZoom(value);
                if (Box.Zoom != zoomValue)
                {
                    ChangeBox().Zoom = zoomValue;
                }

                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(property), property, "The style does not store the property.");
        }
    }

    private void CopyValue(CssPropertyId property, ComputedStyle source)
    {
        switch (property)
        {
            case CssPropertyId.WebkitBorderHorizontalSpacing:
                var webkitBorderHorizontalSpacingValue = source.List.WebkitBorderHorizontalSpacing;
                if (List.WebkitBorderHorizontalSpacing != webkitBorderHorizontalSpacingValue)
                {
                    ChangeList().WebkitBorderHorizontalSpacing = webkitBorderHorizontalSpacingValue;
                }

                break;
            case CssPropertyId.WebkitBorderImage:
                var webkitBorderImageValue = source.Border.WebkitBorderImage;
                if (!CssValue.AreEqual(Border.WebkitBorderImage, webkitBorderImageValue))
                {
                    ChangeBorder().WebkitBorderImage = webkitBorderImageValue;
                }

                break;
            case CssPropertyId.WebkitBorderVerticalSpacing:
                var webkitBorderVerticalSpacingValue = source.List.WebkitBorderVerticalSpacing;
                if (List.WebkitBorderVerticalSpacing != webkitBorderVerticalSpacingValue)
                {
                    ChangeList().WebkitBorderVerticalSpacing = webkitBorderVerticalSpacingValue;
                }

                break;
            case CssPropertyId.WebkitBoxAlign:
                var webkitBoxAlignValue = source.Flex.WebkitBoxAlign;
                if (Flex.WebkitBoxAlign != webkitBoxAlignValue)
                {
                    ChangeFlex().WebkitBoxAlign = webkitBoxAlignValue;
                }

                break;
            case CssPropertyId.WebkitBoxDirection:
                var webkitBoxDirectionValue = source.Flex.WebkitBoxDirection;
                if (Flex.WebkitBoxDirection != webkitBoxDirectionValue)
                {
                    ChangeFlex().WebkitBoxDirection = webkitBoxDirectionValue;
                }

                break;
            case CssPropertyId.WebkitBoxFlex:
                var webkitBoxFlexValue = source.Flex.WebkitBoxFlex;
                if (Flex.WebkitBoxFlex != webkitBoxFlexValue)
                {
                    ChangeFlex().WebkitBoxFlex = webkitBoxFlexValue;
                }

                break;
            case CssPropertyId.WebkitBoxOrdinalGroup:
                var webkitBoxOrdinalGroupValue = source.Flex.WebkitBoxOrdinalGroup;
                if (Flex.WebkitBoxOrdinalGroup != webkitBoxOrdinalGroupValue)
                {
                    ChangeFlex().WebkitBoxOrdinalGroup = webkitBoxOrdinalGroupValue;
                }

                break;
            case CssPropertyId.WebkitBoxOrient:
                var webkitBoxOrientValue = source.Flex.WebkitBoxOrient;
                if (Flex.WebkitBoxOrient != webkitBoxOrientValue)
                {
                    ChangeFlex().WebkitBoxOrient = webkitBoxOrientValue;
                }

                break;
            case CssPropertyId.WebkitBoxPack:
                var webkitBoxPackValue = source.Flex.WebkitBoxPack;
                if (Flex.WebkitBoxPack != webkitBoxPackValue)
                {
                    ChangeFlex().WebkitBoxPack = webkitBoxPackValue;
                }

                break;
            case CssPropertyId.WebkitBoxReflect:
                var webkitBoxReflectValue = source.Rare.WebkitBoxReflect;
                if (!CssValue.AreEqual(Rare.WebkitBoxReflect, webkitBoxReflectValue))
                {
                    ChangeRare().WebkitBoxReflect = webkitBoxReflectValue;
                }

                break;
            case CssPropertyId.WebkitFontSmoothing:
                var webkitFontSmoothingValue = source.Font.WebkitFontSmoothing;
                if (Font.WebkitFontSmoothing != webkitFontSmoothingValue)
                {
                    ChangeFont().WebkitFontSmoothing = webkitFontSmoothingValue;
                }

                break;
            case CssPropertyId.WebkitLineClamp:
                var webkitLineClampValue = source.Box.WebkitLineClamp;
                if (Box.WebkitLineClamp != webkitLineClampValue)
                {
                    ChangeBox().WebkitLineClamp = webkitLineClampValue;
                }

                break;
            case CssPropertyId.WebkitLocale:
                var webkitLocaleValue = source.Font.WebkitLocale;
                if (!CssValue.AreEqual(Font.WebkitLocale, webkitLocaleValue))
                {
                    ChangeFont().WebkitLocale = webkitLocaleValue;
                }

                break;
            case CssPropertyId.WebkitMaskBoxImageOutset:
                var webkitMaskBoxImageOutsetValue = source.Effect.WebkitMaskBoxImageOutset;
                if (!CssValue.AreEqual(Effect.WebkitMaskBoxImageOutset, webkitMaskBoxImageOutsetValue))
                {
                    ChangeEffect().WebkitMaskBoxImageOutset = webkitMaskBoxImageOutsetValue;
                }

                break;
            case CssPropertyId.WebkitMaskBoxImageRepeat:
                var webkitMaskBoxImageRepeatValue = source.Effect.WebkitMaskBoxImageRepeat;
                if (!CssValue.AreEqual(Effect.WebkitMaskBoxImageRepeat, webkitMaskBoxImageRepeatValue))
                {
                    ChangeEffect().WebkitMaskBoxImageRepeat = webkitMaskBoxImageRepeatValue;
                }

                break;
            case CssPropertyId.WebkitMaskBoxImageSlice:
                var webkitMaskBoxImageSliceValue = source.Effect.WebkitMaskBoxImageSlice;
                if (!CssValue.AreEqual(Effect.WebkitMaskBoxImageSlice, webkitMaskBoxImageSliceValue))
                {
                    ChangeEffect().WebkitMaskBoxImageSlice = webkitMaskBoxImageSliceValue;
                }

                break;
            case CssPropertyId.WebkitMaskBoxImageSource:
                var webkitMaskBoxImageSourceValue = source.Effect.WebkitMaskBoxImageSource;
                if (!CssValue.AreEqual(Effect.WebkitMaskBoxImageSource, webkitMaskBoxImageSourceValue))
                {
                    ChangeEffect().WebkitMaskBoxImageSource = webkitMaskBoxImageSourceValue;
                }

                break;
            case CssPropertyId.WebkitMaskBoxImageWidth:
                var webkitMaskBoxImageWidthValue = source.Effect.WebkitMaskBoxImageWidth;
                if (!CssValue.AreEqual(Effect.WebkitMaskBoxImageWidth, webkitMaskBoxImageWidthValue))
                {
                    ChangeEffect().WebkitMaskBoxImageWidth = webkitMaskBoxImageWidthValue;
                }

                break;
            case CssPropertyId.WebkitMaskPositionX:
                var webkitMaskPositionXValue = source.Effect.WebkitMaskPositionX;
                if (!CssValue.AreEqual(Effect.WebkitMaskPositionX, webkitMaskPositionXValue))
                {
                    ChangeEffect().WebkitMaskPositionX = webkitMaskPositionXValue;
                }

                break;
            case CssPropertyId.WebkitMaskPositionY:
                var webkitMaskPositionYValue = source.Effect.WebkitMaskPositionY;
                if (!CssValue.AreEqual(Effect.WebkitMaskPositionY, webkitMaskPositionYValue))
                {
                    ChangeEffect().WebkitMaskPositionY = webkitMaskPositionYValue;
                }

                break;
            case CssPropertyId.WebkitPerspectiveOriginX:
                var webkitPerspectiveOriginXValue = source.Rare.WebkitPerspectiveOriginX;
                if (!CssValue.AreEqual(Rare.WebkitPerspectiveOriginX, webkitPerspectiveOriginXValue))
                {
                    ChangeRare().WebkitPerspectiveOriginX = webkitPerspectiveOriginXValue;
                }

                break;
            case CssPropertyId.WebkitPerspectiveOriginY:
                var webkitPerspectiveOriginYValue = source.Rare.WebkitPerspectiveOriginY;
                if (!CssValue.AreEqual(Rare.WebkitPerspectiveOriginY, webkitPerspectiveOriginYValue))
                {
                    ChangeRare().WebkitPerspectiveOriginY = webkitPerspectiveOriginYValue;
                }

                break;
            case CssPropertyId.WebkitRtlOrdering:
                var webkitRtlOrderingValue = source.User.WebkitRtlOrdering;
                if (User.WebkitRtlOrdering != webkitRtlOrderingValue)
                {
                    ChangeUser().WebkitRtlOrdering = webkitRtlOrderingValue;
                }

                break;
            case CssPropertyId.WebkitTapHighlightColor:
                var webkitTapHighlightColorValue = source.User.WebkitTapHighlightColor;
                if (User.WebkitTapHighlightColor != webkitTapHighlightColorValue)
                {
                    ChangeUser().WebkitTapHighlightColor = webkitTapHighlightColorValue;
                }

                break;
            case CssPropertyId.WebkitTextDecorationsInEffect:
                var webkitTextDecorationsInEffectValue = source.Text.WebkitTextDecorationsInEffect;
                if (Text.WebkitTextDecorationsInEffect != webkitTextDecorationsInEffectValue)
                {
                    ChangeText().WebkitTextDecorationsInEffect = webkitTextDecorationsInEffectValue;
                }

                break;
            case CssPropertyId.WebkitTextFillColor:
                var webkitTextFillColorValue = source.Text.WebkitTextFillColor;
                if (Text.WebkitTextFillColor != webkitTextFillColorValue)
                {
                    ChangeText().WebkitTextFillColor = webkitTextFillColorValue;
                }

                break;
            case CssPropertyId.WebkitTextSecurity:
                var webkitTextSecurityValue = source.Text.WebkitTextSecurity;
                if (Text.WebkitTextSecurity != webkitTextSecurityValue)
                {
                    ChangeText().WebkitTextSecurity = webkitTextSecurityValue;
                }

                break;
            case CssPropertyId.WebkitTextStrokeColor:
                var webkitTextStrokeColorValue = source.Text.WebkitTextStrokeColor;
                if (Text.WebkitTextStrokeColor != webkitTextStrokeColorValue)
                {
                    ChangeText().WebkitTextStrokeColor = webkitTextStrokeColorValue;
                }

                break;
            case CssPropertyId.WebkitTextStrokeWidth:
                var webkitTextStrokeWidthValue = source.Text.WebkitTextStrokeWidth;
                if (Text.WebkitTextStrokeWidth != webkitTextStrokeWidthValue)
                {
                    ChangeText().WebkitTextStrokeWidth = webkitTextStrokeWidthValue;
                }

                break;
            case CssPropertyId.WebkitTransformOriginX:
                var webkitTransformOriginXValue = source.Rare.WebkitTransformOriginX;
                if (!CssValue.AreEqual(Rare.WebkitTransformOriginX, webkitTransformOriginXValue))
                {
                    ChangeRare().WebkitTransformOriginX = webkitTransformOriginXValue;
                }

                break;
            case CssPropertyId.WebkitTransformOriginY:
                var webkitTransformOriginYValue = source.Rare.WebkitTransformOriginY;
                if (!CssValue.AreEqual(Rare.WebkitTransformOriginY, webkitTransformOriginYValue))
                {
                    ChangeRare().WebkitTransformOriginY = webkitTransformOriginYValue;
                }

                break;
            case CssPropertyId.WebkitTransformOriginZ:
                var webkitTransformOriginZValue = source.Rare.WebkitTransformOriginZ;
                if (!CssValue.AreEqual(Rare.WebkitTransformOriginZ, webkitTransformOriginZValue))
                {
                    ChangeRare().WebkitTransformOriginZ = webkitTransformOriginZValue;
                }

                break;
            case CssPropertyId.WebkitUserDrag:
                var webkitUserDragValue = source.Rare.WebkitUserDrag;
                if (Rare.WebkitUserDrag != webkitUserDragValue)
                {
                    ChangeRare().WebkitUserDrag = webkitUserDragValue;
                }

                break;
            case CssPropertyId.WebkitUserModify:
                var webkitUserModifyValue = source.User.WebkitUserModify;
                if (User.WebkitUserModify != webkitUserModifyValue)
                {
                    ChangeUser().WebkitUserModify = webkitUserModifyValue;
                }

                break;
            case CssPropertyId.AccentColor:
                var accentColorValue = source.User.AccentColor;
                if (!CssValue.AreEqual(User.AccentColor, accentColorValue))
                {
                    ChangeUser().AccentColor = accentColorValue;
                }

                break;
            case CssPropertyId.AlignContent:
                var alignContentValue = source.Flex.AlignContent;
                if (!CssValue.AreEqual(Flex.AlignContent, alignContentValue))
                {
                    ChangeFlex().AlignContent = alignContentValue;
                }

                break;
            case CssPropertyId.AlignItems:
                var alignItemsValue = source.Flex.AlignItems;
                if (!CssValue.AreEqual(Flex.AlignItems, alignItemsValue))
                {
                    ChangeFlex().AlignItems = alignItemsValue;
                }

                break;
            case CssPropertyId.AlignSelf:
                var alignSelfValue = source.Flex.AlignSelf;
                if (!CssValue.AreEqual(Flex.AlignSelf, alignSelfValue))
                {
                    ChangeFlex().AlignSelf = alignSelfValue;
                }

                break;
            case CssPropertyId.AlignmentBaseline:
                var alignmentBaselineValue = source.Geometry.AlignmentBaseline;
                if (Geometry.AlignmentBaseline != alignmentBaselineValue)
                {
                    ChangeGeometry().AlignmentBaseline = alignmentBaselineValue;
                }

                break;
            case CssPropertyId.AnchorName:
                var anchorNameValue = source.Rare.AnchorName;
                if (!CssValue.AreEqual(Rare.AnchorName, anchorNameValue))
                {
                    ChangeRare().AnchorName = anchorNameValue;
                }

                break;
            case CssPropertyId.AnchorScope:
                var anchorScopeValue = source.Rare.AnchorScope;
                if (!CssValue.AreEqual(Rare.AnchorScope, anchorScopeValue))
                {
                    ChangeRare().AnchorScope = anchorScopeValue;
                }

                break;
            case CssPropertyId.AnimationComposition:
                var animationCompositionValue = source.Motion.AnimationComposition;
                if (!CssValue.AreEqual(Motion.AnimationComposition, animationCompositionValue))
                {
                    ChangeMotion().AnimationComposition = animationCompositionValue;
                }

                break;
            case CssPropertyId.AnimationDelay:
                var animationDelayValue = source.Motion.AnimationDelay;
                if (!CssValue.AreEqual(Motion.AnimationDelay, animationDelayValue))
                {
                    ChangeMotion().AnimationDelay = animationDelayValue;
                }

                break;
            case CssPropertyId.AnimationDirection:
                var animationDirectionValue = source.Motion.AnimationDirection;
                if (!CssValue.AreEqual(Motion.AnimationDirection, animationDirectionValue))
                {
                    ChangeMotion().AnimationDirection = animationDirectionValue;
                }

                break;
            case CssPropertyId.AnimationDuration:
                var animationDurationValue = source.Motion.AnimationDuration;
                if (!CssValue.AreEqual(Motion.AnimationDuration, animationDurationValue))
                {
                    ChangeMotion().AnimationDuration = animationDurationValue;
                }

                break;
            case CssPropertyId.AnimationFillMode:
                var animationFillModeValue = source.Motion.AnimationFillMode;
                if (!CssValue.AreEqual(Motion.AnimationFillMode, animationFillModeValue))
                {
                    ChangeMotion().AnimationFillMode = animationFillModeValue;
                }

                break;
            case CssPropertyId.AnimationIterationCount:
                var animationIterationCountValue = source.Motion.AnimationIterationCount;
                if (!CssValue.AreEqual(Motion.AnimationIterationCount, animationIterationCountValue))
                {
                    ChangeMotion().AnimationIterationCount = animationIterationCountValue;
                }

                break;
            case CssPropertyId.AnimationName:
                var animationNameValue = source.Motion.AnimationName;
                if (!CssValue.AreEqual(Motion.AnimationName, animationNameValue))
                {
                    ChangeMotion().AnimationName = animationNameValue;
                }

                break;
            case CssPropertyId.AnimationPlayState:
                var animationPlayStateValue = source.Motion.AnimationPlayState;
                if (!CssValue.AreEqual(Motion.AnimationPlayState, animationPlayStateValue))
                {
                    ChangeMotion().AnimationPlayState = animationPlayStateValue;
                }

                break;
            case CssPropertyId.AnimationRangeEnd:
                var animationRangeEndValue = source.Motion.AnimationRangeEnd;
                if (!CssValue.AreEqual(Motion.AnimationRangeEnd, animationRangeEndValue))
                {
                    ChangeMotion().AnimationRangeEnd = animationRangeEndValue;
                }

                break;
            case CssPropertyId.AnimationRangeStart:
                var animationRangeStartValue = source.Motion.AnimationRangeStart;
                if (!CssValue.AreEqual(Motion.AnimationRangeStart, animationRangeStartValue))
                {
                    ChangeMotion().AnimationRangeStart = animationRangeStartValue;
                }

                break;
            case CssPropertyId.AnimationTimeline:
                var animationTimelineValue = source.Motion.AnimationTimeline;
                if (!CssValue.AreEqual(Motion.AnimationTimeline, animationTimelineValue))
                {
                    ChangeMotion().AnimationTimeline = animationTimelineValue;
                }

                break;
            case CssPropertyId.AnimationTimingFunction:
                var animationTimingFunctionValue = source.Motion.AnimationTimingFunction;
                if (!CssValue.AreEqual(Motion.AnimationTimingFunction, animationTimingFunctionValue))
                {
                    ChangeMotion().AnimationTimingFunction = animationTimingFunctionValue;
                }

                break;
            case CssPropertyId.AnimationTrigger:
                var animationTriggerValue = source.Motion.AnimationTrigger;
                if (!CssValue.AreEqual(Motion.AnimationTrigger, animationTriggerValue))
                {
                    ChangeMotion().AnimationTrigger = animationTriggerValue;
                }

                break;
            case CssPropertyId.Appearance:
                var appearanceValue = source.Rare.Appearance;
                if (Rare.Appearance != appearanceValue)
                {
                    ChangeRare().Appearance = appearanceValue;
                }

                break;
            case CssPropertyId.AspectRatio:
                var aspectRatioValue = source.Box.AspectRatio;
                if (!CssValue.AreEqual(Box.AspectRatio, aspectRatioValue))
                {
                    ChangeBox().AspectRatio = aspectRatioValue;
                }

                break;
            case CssPropertyId.BackdropFilter:
                var backdropFilterValue = source.Effect.BackdropFilter;
                if (!CssValue.AreEqual(Effect.BackdropFilter, backdropFilterValue))
                {
                    ChangeEffect().BackdropFilter = backdropFilterValue;
                }

                break;
            case CssPropertyId.BackfaceVisibility:
                var backfaceVisibilityValue = source.Effect.BackfaceVisibility;
                if (Effect.BackfaceVisibility != backfaceVisibilityValue)
                {
                    ChangeEffect().BackfaceVisibility = backfaceVisibilityValue;
                }

                break;
            case CssPropertyId.BackgroundAttachment:
                var backgroundAttachmentValue = source.Background.BackgroundAttachment;
                if (!CssValue.AreEqual(Background.BackgroundAttachment, backgroundAttachmentValue))
                {
                    ChangeBackground().BackgroundAttachment = backgroundAttachmentValue;
                }

                break;
            case CssPropertyId.BackgroundBlendMode:
                var backgroundBlendModeValue = source.Background.BackgroundBlendMode;
                if (!CssValue.AreEqual(Background.BackgroundBlendMode, backgroundBlendModeValue))
                {
                    ChangeBackground().BackgroundBlendMode = backgroundBlendModeValue;
                }

                break;
            case CssPropertyId.BackgroundClip:
                var backgroundClipValue = source.Background.BackgroundClip;
                if (!CssValue.AreEqual(Background.BackgroundClip, backgroundClipValue))
                {
                    ChangeBackground().BackgroundClip = backgroundClipValue;
                }

                break;
            case CssPropertyId.BackgroundColor:
                var backgroundColorValue = source.Background.BackgroundColor;
                if (Background.BackgroundColor != backgroundColorValue)
                {
                    ChangeBackground().BackgroundColor = backgroundColorValue;
                }

                break;
            case CssPropertyId.BackgroundImage:
                var backgroundImageValue = source.Background.BackgroundImage;
                if (!CssValue.AreEqual(Background.BackgroundImage, backgroundImageValue))
                {
                    ChangeBackground().BackgroundImage = backgroundImageValue;
                }

                break;
            case CssPropertyId.BackgroundOrigin:
                var backgroundOriginValue = source.Background.BackgroundOrigin;
                if (!CssValue.AreEqual(Background.BackgroundOrigin, backgroundOriginValue))
                {
                    ChangeBackground().BackgroundOrigin = backgroundOriginValue;
                }

                break;
            case CssPropertyId.BackgroundPositionX:
                var backgroundPositionXValue = source.Background.BackgroundPositionX;
                if (!CssValue.AreEqual(Background.BackgroundPositionX, backgroundPositionXValue))
                {
                    ChangeBackground().BackgroundPositionX = backgroundPositionXValue;
                }

                break;
            case CssPropertyId.BackgroundPositionY:
                var backgroundPositionYValue = source.Background.BackgroundPositionY;
                if (!CssValue.AreEqual(Background.BackgroundPositionY, backgroundPositionYValue))
                {
                    ChangeBackground().BackgroundPositionY = backgroundPositionYValue;
                }

                break;
            case CssPropertyId.BackgroundRepeat:
                var backgroundRepeatValue = source.Background.BackgroundRepeat;
                if (!CssValue.AreEqual(Background.BackgroundRepeat, backgroundRepeatValue))
                {
                    ChangeBackground().BackgroundRepeat = backgroundRepeatValue;
                }

                break;
            case CssPropertyId.BackgroundSize:
                var backgroundSizeValue = source.Background.BackgroundSize;
                if (!CssValue.AreEqual(Background.BackgroundSize, backgroundSizeValue))
                {
                    ChangeBackground().BackgroundSize = backgroundSizeValue;
                }

                break;
            case CssPropertyId.BaselineShift:
                var baselineShiftValue = source.Geometry.BaselineShift;
                if (Geometry.BaselineShift != baselineShiftValue)
                {
                    ChangeGeometry().BaselineShift = baselineShiftValue;
                }

                break;
            case CssPropertyId.BaselineSource:
                var baselineSourceValue = source.Geometry.BaselineSource;
                if (Geometry.BaselineSource != baselineSourceValue)
                {
                    ChangeGeometry().BaselineSource = baselineSourceValue;
                }

                break;
            case CssPropertyId.BorderBottomColor:
                var borderBottomColorValue = source.Border.BorderBottomColor;
                if (Border.BorderBottomColor != borderBottomColorValue)
                {
                    ChangeBorder().BorderBottomColor = borderBottomColorValue;
                }

                break;
            case CssPropertyId.BorderBottomLeftRadius:
                var borderBottomLeftRadiusValue = source.Border.BorderBottomLeftRadius;
                if (!CssValue.AreEqual(Border.BorderBottomLeftRadius, borderBottomLeftRadiusValue))
                {
                    ChangeBorder().BorderBottomLeftRadius = borderBottomLeftRadiusValue;
                }

                break;
            case CssPropertyId.BorderBottomRightRadius:
                var borderBottomRightRadiusValue = source.Border.BorderBottomRightRadius;
                if (!CssValue.AreEqual(Border.BorderBottomRightRadius, borderBottomRightRadiusValue))
                {
                    ChangeBorder().BorderBottomRightRadius = borderBottomRightRadiusValue;
                }

                break;
            case CssPropertyId.BorderBottomStyle:
                var borderBottomStyleValue = source.Border.BorderBottomStyle;
                if (Border.BorderBottomStyle != borderBottomStyleValue)
                {
                    ChangeBorder().BorderBottomStyle = borderBottomStyleValue;
                }

                break;
            case CssPropertyId.BorderBottomWidth:
                var borderBottomWidthValue = source.Border.BorderBottomWidth;
                if (Border.BorderBottomWidth != borderBottomWidthValue)
                {
                    ChangeBorder().BorderBottomWidth = borderBottomWidthValue;
                }

                break;
            case CssPropertyId.BorderCollapse:
                var borderCollapseValue = source.List.BorderCollapse;
                if (List.BorderCollapse != borderCollapseValue)
                {
                    ChangeList().BorderCollapse = borderCollapseValue;
                }

                break;
            case CssPropertyId.BorderImageOutset:
                var borderImageOutsetValue = source.Border.BorderImageOutset;
                if (!CssValue.AreEqual(Border.BorderImageOutset, borderImageOutsetValue))
                {
                    ChangeBorder().BorderImageOutset = borderImageOutsetValue;
                }

                break;
            case CssPropertyId.BorderImageRepeat:
                var borderImageRepeatValue = source.Border.BorderImageRepeat;
                if (!CssValue.AreEqual(Border.BorderImageRepeat, borderImageRepeatValue))
                {
                    ChangeBorder().BorderImageRepeat = borderImageRepeatValue;
                }

                break;
            case CssPropertyId.BorderImageSlice:
                var borderImageSliceValue = source.Border.BorderImageSlice;
                if (!CssValue.AreEqual(Border.BorderImageSlice, borderImageSliceValue))
                {
                    ChangeBorder().BorderImageSlice = borderImageSliceValue;
                }

                break;
            case CssPropertyId.BorderImageSource:
                var borderImageSourceValue = source.Border.BorderImageSource;
                if (!CssValue.AreEqual(Border.BorderImageSource, borderImageSourceValue))
                {
                    ChangeBorder().BorderImageSource = borderImageSourceValue;
                }

                break;
            case CssPropertyId.BorderImageWidth:
                var borderImageWidthValue = source.Border.BorderImageWidth;
                if (!CssValue.AreEqual(Border.BorderImageWidth, borderImageWidthValue))
                {
                    ChangeBorder().BorderImageWidth = borderImageWidthValue;
                }

                break;
            case CssPropertyId.BorderLeftColor:
                var borderLeftColorValue = source.Border.BorderLeftColor;
                if (Border.BorderLeftColor != borderLeftColorValue)
                {
                    ChangeBorder().BorderLeftColor = borderLeftColorValue;
                }

                break;
            case CssPropertyId.BorderLeftStyle:
                var borderLeftStyleValue = source.Border.BorderLeftStyle;
                if (Border.BorderLeftStyle != borderLeftStyleValue)
                {
                    ChangeBorder().BorderLeftStyle = borderLeftStyleValue;
                }

                break;
            case CssPropertyId.BorderLeftWidth:
                var borderLeftWidthValue = source.Border.BorderLeftWidth;
                if (Border.BorderLeftWidth != borderLeftWidthValue)
                {
                    ChangeBorder().BorderLeftWidth = borderLeftWidthValue;
                }

                break;
            case CssPropertyId.BorderRightColor:
                var borderRightColorValue = source.Border.BorderRightColor;
                if (Border.BorderRightColor != borderRightColorValue)
                {
                    ChangeBorder().BorderRightColor = borderRightColorValue;
                }

                break;
            case CssPropertyId.BorderRightStyle:
                var borderRightStyleValue = source.Border.BorderRightStyle;
                if (Border.BorderRightStyle != borderRightStyleValue)
                {
                    ChangeBorder().BorderRightStyle = borderRightStyleValue;
                }

                break;
            case CssPropertyId.BorderRightWidth:
                var borderRightWidthValue = source.Border.BorderRightWidth;
                if (Border.BorderRightWidth != borderRightWidthValue)
                {
                    ChangeBorder().BorderRightWidth = borderRightWidthValue;
                }

                break;
            case CssPropertyId.BorderShape:
                var borderShapeValue = source.Border.BorderShape;
                if (!CssValue.AreEqual(Border.BorderShape, borderShapeValue))
                {
                    ChangeBorder().BorderShape = borderShapeValue;
                }

                break;
            case CssPropertyId.BorderTopColor:
                var borderTopColorValue = source.Border.BorderTopColor;
                if (Border.BorderTopColor != borderTopColorValue)
                {
                    ChangeBorder().BorderTopColor = borderTopColorValue;
                }

                break;
            case CssPropertyId.BorderTopLeftRadius:
                var borderTopLeftRadiusValue = source.Border.BorderTopLeftRadius;
                if (!CssValue.AreEqual(Border.BorderTopLeftRadius, borderTopLeftRadiusValue))
                {
                    ChangeBorder().BorderTopLeftRadius = borderTopLeftRadiusValue;
                }

                break;
            case CssPropertyId.BorderTopRightRadius:
                var borderTopRightRadiusValue = source.Border.BorderTopRightRadius;
                if (!CssValue.AreEqual(Border.BorderTopRightRadius, borderTopRightRadiusValue))
                {
                    ChangeBorder().BorderTopRightRadius = borderTopRightRadiusValue;
                }

                break;
            case CssPropertyId.BorderTopStyle:
                var borderTopStyleValue = source.Border.BorderTopStyle;
                if (Border.BorderTopStyle != borderTopStyleValue)
                {
                    ChangeBorder().BorderTopStyle = borderTopStyleValue;
                }

                break;
            case CssPropertyId.BorderTopWidth:
                var borderTopWidthValue = source.Border.BorderTopWidth;
                if (Border.BorderTopWidth != borderTopWidthValue)
                {
                    ChangeBorder().BorderTopWidth = borderTopWidthValue;
                }

                break;
            case CssPropertyId.Bottom:
                var bottomValue = source.Box.Bottom;
                if (Box.Bottom != bottomValue)
                {
                    ChangeBox().Bottom = bottomValue;
                }

                break;
            case CssPropertyId.BoxDecorationBreak:
                var boxDecorationBreakValue = source.Border.BoxDecorationBreak;
                if (Border.BoxDecorationBreak != boxDecorationBreakValue)
                {
                    ChangeBorder().BoxDecorationBreak = boxDecorationBreakValue;
                }

                break;
            case CssPropertyId.BoxShadow:
                var boxShadowValue = source.Effect.BoxShadow;
                if (!CssValue.AreEqual(Effect.BoxShadow, boxShadowValue))
                {
                    ChangeEffect().BoxShadow = boxShadowValue;
                }

                break;
            case CssPropertyId.BoxSizing:
                var boxSizingValue = source.Box.BoxSizing;
                if (Box.BoxSizing != boxSizingValue)
                {
                    ChangeBox().BoxSizing = boxSizingValue;
                }

                break;
            case CssPropertyId.BreakAfter:
                var breakAfterValue = source.Column.BreakAfter;
                if (Column.BreakAfter != breakAfterValue)
                {
                    ChangeColumn().BreakAfter = breakAfterValue;
                }

                break;
            case CssPropertyId.BreakBefore:
                var breakBeforeValue = source.Column.BreakBefore;
                if (Column.BreakBefore != breakBeforeValue)
                {
                    ChangeColumn().BreakBefore = breakBeforeValue;
                }

                break;
            case CssPropertyId.BreakInside:
                var breakInsideValue = source.Column.BreakInside;
                if (Column.BreakInside != breakInsideValue)
                {
                    ChangeColumn().BreakInside = breakInsideValue;
                }

                break;
            case CssPropertyId.BufferedRendering:
                var bufferedRenderingValue = source.Geometry.BufferedRendering;
                if (Geometry.BufferedRendering != bufferedRenderingValue)
                {
                    ChangeGeometry().BufferedRendering = bufferedRenderingValue;
                }

                break;
            case CssPropertyId.CaptionSide:
                var captionSideValue = source.List.CaptionSide;
                if (List.CaptionSide != captionSideValue)
                {
                    ChangeList().CaptionSide = captionSideValue;
                }

                break;
            case CssPropertyId.CaretAnimation:
                var caretAnimationValue = source.User.CaretAnimation;
                if (User.CaretAnimation != caretAnimationValue)
                {
                    ChangeUser().CaretAnimation = caretAnimationValue;
                }

                break;
            case CssPropertyId.CaretColor:
                var caretColorValue = source.User.CaretColor;
                if (!CssValue.AreEqual(User.CaretColor, caretColorValue))
                {
                    ChangeUser().CaretColor = caretColorValue;
                }

                break;
            case CssPropertyId.CaretShape:
                var caretShapeValue = source.User.CaretShape;
                if (User.CaretShape != caretShapeValue)
                {
                    ChangeUser().CaretShape = caretShapeValue;
                }

                break;
            case CssPropertyId.Clear:
                var clearValue = source.Box.Clear;
                if (Box.Clear != clearValue)
                {
                    ChangeBox().Clear = clearValue;
                }

                break;
            case CssPropertyId.Clip:
                var clipValue = source.Effect.Clip;
                if (!CssValue.AreEqual(Effect.Clip, clipValue))
                {
                    ChangeEffect().Clip = clipValue;
                }

                break;
            case CssPropertyId.ClipPath:
                var clipPathValue = source.Effect.ClipPath;
                if (!CssValue.AreEqual(Effect.ClipPath, clipPathValue))
                {
                    ChangeEffect().ClipPath = clipPathValue;
                }

                break;
            case CssPropertyId.ClipRule:
                var clipRuleValue = source.Shape.ClipRule;
                if (Shape.ClipRule != clipRuleValue)
                {
                    ChangeShape().ClipRule = clipRuleValue;
                }

                break;
            case CssPropertyId.Color:
                var colorValue = source.Text.Color;
                if (Text.Color != colorValue)
                {
                    ChangeText().Color = colorValue;
                }

                break;
            case CssPropertyId.ColorInterpolation:
                var colorInterpolationValue = source.Shape.ColorInterpolation;
                if (Shape.ColorInterpolation != colorInterpolationValue)
                {
                    ChangeShape().ColorInterpolation = colorInterpolationValue;
                }

                break;
            case CssPropertyId.ColorInterpolationFilters:
                var colorInterpolationFiltersValue = source.Shape.ColorInterpolationFilters;
                if (Shape.ColorInterpolationFilters != colorInterpolationFiltersValue)
                {
                    ChangeShape().ColorInterpolationFilters = colorInterpolationFiltersValue;
                }

                break;
            case CssPropertyId.ColorRendering:
                var colorRenderingValue = source.Shape.ColorRendering;
                if (Shape.ColorRendering != colorRenderingValue)
                {
                    ChangeShape().ColorRendering = colorRenderingValue;
                }

                break;
            case CssPropertyId.ColorScheme:
                var colorSchemeValue = source.User.ColorScheme;
                if (!CssValue.AreEqual(User.ColorScheme, colorSchemeValue))
                {
                    ChangeUser().ColorScheme = colorSchemeValue;
                }

                break;
            case CssPropertyId.ColumnCount:
                var columnCountValue = source.Column.ColumnCount;
                if (Column.ColumnCount != columnCountValue)
                {
                    ChangeColumn().ColumnCount = columnCountValue;
                }

                break;
            case CssPropertyId.ColumnFill:
                var columnFillValue = source.Column.ColumnFill;
                if (Column.ColumnFill != columnFillValue)
                {
                    ChangeColumn().ColumnFill = columnFillValue;
                }

                break;
            case CssPropertyId.ColumnGap:
                var columnGapValue = source.Flex.ColumnGap;
                if (Flex.ColumnGap != columnGapValue)
                {
                    ChangeFlex().ColumnGap = columnGapValue;
                }

                break;
            case CssPropertyId.ColumnHeight:
                var columnHeightValue = source.Column.ColumnHeight;
                if (Column.ColumnHeight != columnHeightValue)
                {
                    ChangeColumn().ColumnHeight = columnHeightValue;
                }

                break;
            case CssPropertyId.ColumnRuleBreak:
                var columnRuleBreakValue = source.Column.ColumnRuleBreak;
                if (Column.ColumnRuleBreak != columnRuleBreakValue)
                {
                    ChangeColumn().ColumnRuleBreak = columnRuleBreakValue;
                }

                break;
            case CssPropertyId.ColumnRuleColor:
                var columnRuleColorValue = source.Column.ColumnRuleColor;
                if (!CssValue.AreEqual(Column.ColumnRuleColor, columnRuleColorValue))
                {
                    ChangeColumn().ColumnRuleColor = columnRuleColorValue;
                }

                break;
            case CssPropertyId.ColumnRuleInsetCapEnd:
                var columnRuleInsetCapEndValue = source.Column.ColumnRuleInsetCapEnd;
                if (!CssValue.AreEqual(Column.ColumnRuleInsetCapEnd, columnRuleInsetCapEndValue))
                {
                    ChangeColumn().ColumnRuleInsetCapEnd = columnRuleInsetCapEndValue;
                }

                break;
            case CssPropertyId.ColumnRuleInsetCapStart:
                var columnRuleInsetCapStartValue = source.Column.ColumnRuleInsetCapStart;
                if (!CssValue.AreEqual(Column.ColumnRuleInsetCapStart, columnRuleInsetCapStartValue))
                {
                    ChangeColumn().ColumnRuleInsetCapStart = columnRuleInsetCapStartValue;
                }

                break;
            case CssPropertyId.ColumnRuleInsetJunctionEnd:
                var columnRuleInsetJunctionEndValue = source.Column.ColumnRuleInsetJunctionEnd;
                if (!CssValue.AreEqual(Column.ColumnRuleInsetJunctionEnd, columnRuleInsetJunctionEndValue))
                {
                    ChangeColumn().ColumnRuleInsetJunctionEnd = columnRuleInsetJunctionEndValue;
                }

                break;
            case CssPropertyId.ColumnRuleInsetJunctionStart:
                var columnRuleInsetJunctionStartValue = source.Column.ColumnRuleInsetJunctionStart;
                if (!CssValue.AreEqual(Column.ColumnRuleInsetJunctionStart, columnRuleInsetJunctionStartValue))
                {
                    ChangeColumn().ColumnRuleInsetJunctionStart = columnRuleInsetJunctionStartValue;
                }

                break;
            case CssPropertyId.ColumnRuleStyle:
                var columnRuleStyleValue = source.Column.ColumnRuleStyle;
                if (!CssValue.AreEqual(Column.ColumnRuleStyle, columnRuleStyleValue))
                {
                    ChangeColumn().ColumnRuleStyle = columnRuleStyleValue;
                }

                break;
            case CssPropertyId.ColumnRuleVisibilityItems:
                var columnRuleVisibilityItemsValue = source.Column.ColumnRuleVisibilityItems;
                if (Column.ColumnRuleVisibilityItems != columnRuleVisibilityItemsValue)
                {
                    ChangeColumn().ColumnRuleVisibilityItems = columnRuleVisibilityItemsValue;
                }

                break;
            case CssPropertyId.ColumnRuleWidth:
                var columnRuleWidthValue = source.Column.ColumnRuleWidth;
                if (!CssValue.AreEqual(Column.ColumnRuleWidth, columnRuleWidthValue))
                {
                    ChangeColumn().ColumnRuleWidth = columnRuleWidthValue;
                }

                break;
            case CssPropertyId.ColumnSpan:
                var columnSpanValue = source.Column.ColumnSpan;
                if (Column.ColumnSpan != columnSpanValue)
                {
                    ChangeColumn().ColumnSpan = columnSpanValue;
                }

                break;
            case CssPropertyId.ColumnWidth:
                var columnWidthValue = source.Column.ColumnWidth;
                if (Column.ColumnWidth != columnWidthValue)
                {
                    ChangeColumn().ColumnWidth = columnWidthValue;
                }

                break;
            case CssPropertyId.ColumnWrap:
                var columnWrapValue = source.Column.ColumnWrap;
                if (Column.ColumnWrap != columnWrapValue)
                {
                    ChangeColumn().ColumnWrap = columnWrapValue;
                }

                break;
            case CssPropertyId.Contain:
                var containValue = source.Rare.Contain;
                if (!CssValue.AreEqual(Rare.Contain, containValue))
                {
                    ChangeRare().Contain = containValue;
                }

                break;
            case CssPropertyId.ContainIntrinsicHeight:
                var containIntrinsicHeightValue = source.Box.ContainIntrinsicHeight;
                if (!CssValue.AreEqual(Box.ContainIntrinsicHeight, containIntrinsicHeightValue))
                {
                    ChangeBox().ContainIntrinsicHeight = containIntrinsicHeightValue;
                }

                break;
            case CssPropertyId.ContainIntrinsicWidth:
                var containIntrinsicWidthValue = source.Box.ContainIntrinsicWidth;
                if (!CssValue.AreEqual(Box.ContainIntrinsicWidth, containIntrinsicWidthValue))
                {
                    ChangeBox().ContainIntrinsicWidth = containIntrinsicWidthValue;
                }

                break;
            case CssPropertyId.ContainerName:
                var containerNameValue = source.Rare.ContainerName;
                if (!CssValue.AreEqual(Rare.ContainerName, containerNameValue))
                {
                    ChangeRare().ContainerName = containerNameValue;
                }

                break;
            case CssPropertyId.ContainerType:
                var containerTypeValue = source.Rare.ContainerType;
                if (!CssValue.AreEqual(Rare.ContainerType, containerTypeValue))
                {
                    ChangeRare().ContainerType = containerTypeValue;
                }

                break;
            case CssPropertyId.Content:
                var contentValue = source.Rare.Content;
                if (!CssValue.AreEqual(Rare.Content, contentValue))
                {
                    ChangeRare().Content = contentValue;
                }

                break;
            case CssPropertyId.ContentVisibility:
                var contentVisibilityValue = source.Rare.ContentVisibility;
                if (Rare.ContentVisibility != contentVisibilityValue)
                {
                    ChangeRare().ContentVisibility = contentVisibilityValue;
                }

                break;
            case CssPropertyId.CornerBottomLeftShape:
                var cornerBottomLeftShapeValue = source.Border.CornerBottomLeftShape;
                if (!CssValue.AreEqual(Border.CornerBottomLeftShape, cornerBottomLeftShapeValue))
                {
                    ChangeBorder().CornerBottomLeftShape = cornerBottomLeftShapeValue;
                }

                break;
            case CssPropertyId.CornerBottomRightShape:
                var cornerBottomRightShapeValue = source.Border.CornerBottomRightShape;
                if (!CssValue.AreEqual(Border.CornerBottomRightShape, cornerBottomRightShapeValue))
                {
                    ChangeBorder().CornerBottomRightShape = cornerBottomRightShapeValue;
                }

                break;
            case CssPropertyId.CornerTopLeftShape:
                var cornerTopLeftShapeValue = source.Border.CornerTopLeftShape;
                if (!CssValue.AreEqual(Border.CornerTopLeftShape, cornerTopLeftShapeValue))
                {
                    ChangeBorder().CornerTopLeftShape = cornerTopLeftShapeValue;
                }

                break;
            case CssPropertyId.CornerTopRightShape:
                var cornerTopRightShapeValue = source.Border.CornerTopRightShape;
                if (!CssValue.AreEqual(Border.CornerTopRightShape, cornerTopRightShapeValue))
                {
                    ChangeBorder().CornerTopRightShape = cornerTopRightShapeValue;
                }

                break;
            case CssPropertyId.CounterIncrement:
                var counterIncrementValue = source.Rare.CounterIncrement;
                if (!CssValue.AreEqual(Rare.CounterIncrement, counterIncrementValue))
                {
                    ChangeRare().CounterIncrement = counterIncrementValue;
                }

                break;
            case CssPropertyId.CounterReset:
                var counterResetValue = source.Rare.CounterReset;
                if (!CssValue.AreEqual(Rare.CounterReset, counterResetValue))
                {
                    ChangeRare().CounterReset = counterResetValue;
                }

                break;
            case CssPropertyId.CounterSet:
                var counterSetValue = source.Rare.CounterSet;
                if (!CssValue.AreEqual(Rare.CounterSet, counterSetValue))
                {
                    ChangeRare().CounterSet = counterSetValue;
                }

                break;
            case CssPropertyId.Cursor:
                var cursorValue = source.User.Cursor;
                if (!CssValue.AreEqual(User.Cursor, cursorValue))
                {
                    ChangeUser().Cursor = cursorValue;
                }

                break;
            case CssPropertyId.Cx:
                var cxValue = source.Geometry.Cx;
                if (Geometry.Cx != cxValue)
                {
                    ChangeGeometry().Cx = cxValue;
                }

                break;
            case CssPropertyId.Cy:
                var cyValue = source.Geometry.Cy;
                if (Geometry.Cy != cyValue)
                {
                    ChangeGeometry().Cy = cyValue;
                }

                break;
            case CssPropertyId.D:
                var dValue = source.Geometry.D;
                if (!CssValue.AreEqual(Geometry.D, dValue))
                {
                    ChangeGeometry().D = dValue;
                }

                break;
            case CssPropertyId.Direction:
                var directionValue = source.Text.Direction;
                if (Text.Direction != directionValue)
                {
                    ChangeText().Direction = directionValue;
                }

                break;
            case CssPropertyId.Display:
                var displayValue = source.Box.Display;
                if (Box.Display != displayValue)
                {
                    ChangeBox().Display = displayValue;
                }

                break;
            case CssPropertyId.DominantBaseline:
                var dominantBaselineValue = source.Shape.DominantBaseline;
                if (Shape.DominantBaseline != dominantBaselineValue)
                {
                    ChangeShape().DominantBaseline = dominantBaselineValue;
                }

                break;
            case CssPropertyId.DynamicRangeLimit:
                var dynamicRangeLimitValue = source.User.DynamicRangeLimit;
                if (!CssValue.AreEqual(User.DynamicRangeLimit, dynamicRangeLimitValue))
                {
                    ChangeUser().DynamicRangeLimit = dynamicRangeLimitValue;
                }

                break;
            case CssPropertyId.EmptyCells:
                var emptyCellsValue = source.List.EmptyCells;
                if (List.EmptyCells != emptyCellsValue)
                {
                    ChangeList().EmptyCells = emptyCellsValue;
                }

                break;
            case CssPropertyId.FieldSizing:
                var fieldSizingValue = source.Rare.FieldSizing;
                if (Rare.FieldSizing != fieldSizingValue)
                {
                    ChangeRare().FieldSizing = fieldSizingValue;
                }

                break;
            case CssPropertyId.Fill:
                var fillValue = source.Shape.Fill;
                if (!CssValue.AreEqual(Shape.Fill, fillValue))
                {
                    ChangeShape().Fill = fillValue;
                }

                break;
            case CssPropertyId.FillOpacity:
                var fillOpacityValue = source.Shape.FillOpacity;
                if (Shape.FillOpacity != fillOpacityValue)
                {
                    ChangeShape().FillOpacity = fillOpacityValue;
                }

                break;
            case CssPropertyId.FillRule:
                var fillRuleValue = source.Shape.FillRule;
                if (Shape.FillRule != fillRuleValue)
                {
                    ChangeShape().FillRule = fillRuleValue;
                }

                break;
            case CssPropertyId.Filter:
                var filterValue = source.Effect.Filter;
                if (!CssValue.AreEqual(Effect.Filter, filterValue))
                {
                    ChangeEffect().Filter = filterValue;
                }

                break;
            case CssPropertyId.FlexBasis:
                var flexBasisValue = source.Flex.FlexBasis;
                if (Flex.FlexBasis != flexBasisValue)
                {
                    ChangeFlex().FlexBasis = flexBasisValue;
                }

                break;
            case CssPropertyId.FlexDirection:
                var flexDirectionValue = source.Flex.FlexDirection;
                if (Flex.FlexDirection != flexDirectionValue)
                {
                    ChangeFlex().FlexDirection = flexDirectionValue;
                }

                break;
            case CssPropertyId.FlexGrow:
                var flexGrowValue = source.Flex.FlexGrow;
                if (Flex.FlexGrow != flexGrowValue)
                {
                    ChangeFlex().FlexGrow = flexGrowValue;
                }

                break;
            case CssPropertyId.FlexLineCount:
                var flexLineCountValue = source.Flex.FlexLineCount;
                if (Flex.FlexLineCount != flexLineCountValue)
                {
                    ChangeFlex().FlexLineCount = flexLineCountValue;
                }

                break;
            case CssPropertyId.FlexShrink:
                var flexShrinkValue = source.Flex.FlexShrink;
                if (Flex.FlexShrink != flexShrinkValue)
                {
                    ChangeFlex().FlexShrink = flexShrinkValue;
                }

                break;
            case CssPropertyId.FlexWrap:
                var flexWrapValue = source.Flex.FlexWrap;
                if (!CssValue.AreEqual(Flex.FlexWrap, flexWrapValue))
                {
                    ChangeFlex().FlexWrap = flexWrapValue;
                }

                break;
            case CssPropertyId.Float:
                var floatValue = source.Box.Float;
                if (Box.Float != floatValue)
                {
                    ChangeBox().Float = floatValue;
                }

                break;
            case CssPropertyId.FloodColor:
                var floodColorValue = source.Geometry.FloodColor;
                if (Geometry.FloodColor != floodColorValue)
                {
                    ChangeGeometry().FloodColor = floodColorValue;
                }

                break;
            case CssPropertyId.FloodOpacity:
                var floodOpacityValue = source.Geometry.FloodOpacity;
                if (Geometry.FloodOpacity != floodOpacityValue)
                {
                    ChangeGeometry().FloodOpacity = floodOpacityValue;
                }

                break;
            case CssPropertyId.FontFamily:
                var fontFamilyValue = source.Font.FontFamily;
                if (!CssValue.AreEqual(Font.FontFamily, fontFamilyValue))
                {
                    ChangeFont().FontFamily = fontFamilyValue;
                }

                break;
            case CssPropertyId.FontFeatureSettings:
                var fontFeatureSettingsValue = source.Font.FontFeatureSettings;
                if (!CssValue.AreEqual(Font.FontFeatureSettings, fontFeatureSettingsValue))
                {
                    ChangeFont().FontFeatureSettings = fontFeatureSettingsValue;
                }

                break;
            case CssPropertyId.FontKerning:
                var fontKerningValue = source.Font.FontKerning;
                if (Font.FontKerning != fontKerningValue)
                {
                    ChangeFont().FontKerning = fontKerningValue;
                }

                break;
            case CssPropertyId.FontLanguageOverride:
                var fontLanguageOverrideValue = source.Font.FontLanguageOverride;
                if (!CssValue.AreEqual(Font.FontLanguageOverride, fontLanguageOverrideValue))
                {
                    ChangeFont().FontLanguageOverride = fontLanguageOverrideValue;
                }

                break;
            case CssPropertyId.FontOpticalSizing:
                var fontOpticalSizingValue = source.Font.FontOpticalSizing;
                if (Font.FontOpticalSizing != fontOpticalSizingValue)
                {
                    ChangeFont().FontOpticalSizing = fontOpticalSizingValue;
                }

                break;
            case CssPropertyId.FontPalette:
                var fontPaletteValue = source.Font.FontPalette;
                if (!CssValue.AreEqual(Font.FontPalette, fontPaletteValue))
                {
                    ChangeFont().FontPalette = fontPaletteValue;
                }

                break;
            case CssPropertyId.FontSize:
                var fontSizeValue = source.Font.FontSize;
                if (Font.FontSize != fontSizeValue)
                {
                    ChangeFont().FontSize = fontSizeValue;
                }

                break;
            case CssPropertyId.FontSizeAdjust:
                var fontSizeAdjustValue = source.Font.FontSizeAdjust;
                if (!CssValue.AreEqual(Font.FontSizeAdjust, fontSizeAdjustValue))
                {
                    ChangeFont().FontSizeAdjust = fontSizeAdjustValue;
                }

                break;
            case CssPropertyId.FontStretch:
                var fontStretchValue = source.Font.FontStretch;
                if (Font.FontStretch != fontStretchValue)
                {
                    ChangeFont().FontStretch = fontStretchValue;
                }

                break;
            case CssPropertyId.FontStyle:
                var fontStyleValue = source.Font.FontStyle;
                if (!CssValue.AreEqual(Font.FontStyle, fontStyleValue))
                {
                    ChangeFont().FontStyle = fontStyleValue;
                }

                break;
            case CssPropertyId.FontSynthesisSmallCaps:
                var fontSynthesisSmallCapsValue = source.Font.FontSynthesisSmallCaps;
                if (Font.FontSynthesisSmallCaps != fontSynthesisSmallCapsValue)
                {
                    ChangeFont().FontSynthesisSmallCaps = fontSynthesisSmallCapsValue;
                }

                break;
            case CssPropertyId.FontSynthesisStyle:
                var fontSynthesisStyleValue = source.Font.FontSynthesisStyle;
                if (Font.FontSynthesisStyle != fontSynthesisStyleValue)
                {
                    ChangeFont().FontSynthesisStyle = fontSynthesisStyleValue;
                }

                break;
            case CssPropertyId.FontSynthesisWeight:
                var fontSynthesisWeightValue = source.Font.FontSynthesisWeight;
                if (Font.FontSynthesisWeight != fontSynthesisWeightValue)
                {
                    ChangeFont().FontSynthesisWeight = fontSynthesisWeightValue;
                }

                break;
            case CssPropertyId.FontVariantAlternates:
                var fontVariantAlternatesValue = source.Font.FontVariantAlternates;
                if (!CssValue.AreEqual(Font.FontVariantAlternates, fontVariantAlternatesValue))
                {
                    ChangeFont().FontVariantAlternates = fontVariantAlternatesValue;
                }

                break;
            case CssPropertyId.FontVariantCaps:
                var fontVariantCapsValue = source.Font.FontVariantCaps;
                if (Font.FontVariantCaps != fontVariantCapsValue)
                {
                    ChangeFont().FontVariantCaps = fontVariantCapsValue;
                }

                break;
            case CssPropertyId.FontVariantEastAsian:
                var fontVariantEastAsianValue = source.Font.FontVariantEastAsian;
                if (!CssValue.AreEqual(Font.FontVariantEastAsian, fontVariantEastAsianValue))
                {
                    ChangeFont().FontVariantEastAsian = fontVariantEastAsianValue;
                }

                break;
            case CssPropertyId.FontVariantEmoji:
                var fontVariantEmojiValue = source.Font.FontVariantEmoji;
                if (Font.FontVariantEmoji != fontVariantEmojiValue)
                {
                    ChangeFont().FontVariantEmoji = fontVariantEmojiValue;
                }

                break;
            case CssPropertyId.FontVariantLigatures:
                var fontVariantLigaturesValue = source.Font.FontVariantLigatures;
                if (!CssValue.AreEqual(Font.FontVariantLigatures, fontVariantLigaturesValue))
                {
                    ChangeFont().FontVariantLigatures = fontVariantLigaturesValue;
                }

                break;
            case CssPropertyId.FontVariantNumeric:
                var fontVariantNumericValue = source.Font.FontVariantNumeric;
                if (!CssValue.AreEqual(Font.FontVariantNumeric, fontVariantNumericValue))
                {
                    ChangeFont().FontVariantNumeric = fontVariantNumericValue;
                }

                break;
            case CssPropertyId.FontVariantPosition:
                var fontVariantPositionValue = source.Font.FontVariantPosition;
                if (Font.FontVariantPosition != fontVariantPositionValue)
                {
                    ChangeFont().FontVariantPosition = fontVariantPositionValue;
                }

                break;
            case CssPropertyId.FontVariationSettings:
                var fontVariationSettingsValue = source.Font.FontVariationSettings;
                if (!CssValue.AreEqual(Font.FontVariationSettings, fontVariationSettingsValue))
                {
                    ChangeFont().FontVariationSettings = fontVariationSettingsValue;
                }

                break;
            case CssPropertyId.FontWeight:
                var fontWeightValue = source.Font.FontWeight;
                if (Font.FontWeight != fontWeightValue)
                {
                    ChangeFont().FontWeight = fontWeightValue;
                }

                break;
            case CssPropertyId.ForcedColorAdjust:
                var forcedColorAdjustValue = source.User.ForcedColorAdjust;
                if (User.ForcedColorAdjust != forcedColorAdjustValue)
                {
                    ChangeUser().ForcedColorAdjust = forcedColorAdjustValue;
                }

                break;
            case CssPropertyId.FrameSizing:
                var frameSizingValue = source.Rare.FrameSizing;
                if (Rare.FrameSizing != frameSizingValue)
                {
                    ChangeRare().FrameSizing = frameSizingValue;
                }

                break;
            case CssPropertyId.GridAutoColumns:
                var gridAutoColumnsValue = source.Flex.GridAutoColumns;
                if (!CssValue.AreEqual(Flex.GridAutoColumns, gridAutoColumnsValue))
                {
                    ChangeFlex().GridAutoColumns = gridAutoColumnsValue;
                }

                break;
            case CssPropertyId.GridAutoFlow:
                var gridAutoFlowValue = source.Flex.GridAutoFlow;
                if (!CssValue.AreEqual(Flex.GridAutoFlow, gridAutoFlowValue))
                {
                    ChangeFlex().GridAutoFlow = gridAutoFlowValue;
                }

                break;
            case CssPropertyId.GridAutoRows:
                var gridAutoRowsValue = source.Flex.GridAutoRows;
                if (!CssValue.AreEqual(Flex.GridAutoRows, gridAutoRowsValue))
                {
                    ChangeFlex().GridAutoRows = gridAutoRowsValue;
                }

                break;
            case CssPropertyId.GridColumnEnd:
                var gridColumnEndValue = source.Flex.GridColumnEnd;
                if (!CssValue.AreEqual(Flex.GridColumnEnd, gridColumnEndValue))
                {
                    ChangeFlex().GridColumnEnd = gridColumnEndValue;
                }

                break;
            case CssPropertyId.GridColumnStart:
                var gridColumnStartValue = source.Flex.GridColumnStart;
                if (!CssValue.AreEqual(Flex.GridColumnStart, gridColumnStartValue))
                {
                    ChangeFlex().GridColumnStart = gridColumnStartValue;
                }

                break;
            case CssPropertyId.GridRowEnd:
                var gridRowEndValue = source.Flex.GridRowEnd;
                if (!CssValue.AreEqual(Flex.GridRowEnd, gridRowEndValue))
                {
                    ChangeFlex().GridRowEnd = gridRowEndValue;
                }

                break;
            case CssPropertyId.GridRowStart:
                var gridRowStartValue = source.Flex.GridRowStart;
                if (!CssValue.AreEqual(Flex.GridRowStart, gridRowStartValue))
                {
                    ChangeFlex().GridRowStart = gridRowStartValue;
                }

                break;
            case CssPropertyId.GridTemplateAreas:
                var gridTemplateAreasValue = source.Flex.GridTemplateAreas;
                if (!CssValue.AreEqual(Flex.GridTemplateAreas, gridTemplateAreasValue))
                {
                    ChangeFlex().GridTemplateAreas = gridTemplateAreasValue;
                }

                break;
            case CssPropertyId.GridTemplateColumns:
                var gridTemplateColumnsValue = source.Flex.GridTemplateColumns;
                if (!CssValue.AreEqual(Flex.GridTemplateColumns, gridTemplateColumnsValue))
                {
                    ChangeFlex().GridTemplateColumns = gridTemplateColumnsValue;
                }

                break;
            case CssPropertyId.GridTemplateRows:
                var gridTemplateRowsValue = source.Flex.GridTemplateRows;
                if (!CssValue.AreEqual(Flex.GridTemplateRows, gridTemplateRowsValue))
                {
                    ChangeFlex().GridTemplateRows = gridTemplateRowsValue;
                }

                break;
            case CssPropertyId.Height:
                var heightValue = source.Box.Height;
                if (Box.Height != heightValue)
                {
                    ChangeBox().Height = heightValue;
                }

                break;
            case CssPropertyId.HyphenateCharacter:
                var hyphenateCharacterValue = source.Text.HyphenateCharacter;
                if (!CssValue.AreEqual(Text.HyphenateCharacter, hyphenateCharacterValue))
                {
                    ChangeText().HyphenateCharacter = hyphenateCharacterValue;
                }

                break;
            case CssPropertyId.HyphenateLimitChars:
                var hyphenateLimitCharsValue = source.Text.HyphenateLimitChars;
                if (!CssValue.AreEqual(Text.HyphenateLimitChars, hyphenateLimitCharsValue))
                {
                    ChangeText().HyphenateLimitChars = hyphenateLimitCharsValue;
                }

                break;
            case CssPropertyId.Hyphens:
                var hyphensValue = source.Text.Hyphens;
                if (Text.Hyphens != hyphensValue)
                {
                    ChangeText().Hyphens = hyphensValue;
                }

                break;
            case CssPropertyId.ImageOrientation:
                var imageOrientationValue = source.Shape.ImageOrientation;
                if (!CssValue.AreEqual(Shape.ImageOrientation, imageOrientationValue))
                {
                    ChangeShape().ImageOrientation = imageOrientationValue;
                }

                break;
            case CssPropertyId.ImageRendering:
                var imageRenderingValue = source.Shape.ImageRendering;
                if (Shape.ImageRendering != imageRenderingValue)
                {
                    ChangeShape().ImageRendering = imageRenderingValue;
                }

                break;
            case CssPropertyId.InitialLetter:
                var initialLetterValue = source.Rare.InitialLetter;
                if (!CssValue.AreEqual(Rare.InitialLetter, initialLetterValue))
                {
                    ChangeRare().InitialLetter = initialLetterValue;
                }

                break;
            case CssPropertyId.Interactivity:
                var interactivityValue = source.User.Interactivity;
                if (User.Interactivity != interactivityValue)
                {
                    ChangeUser().Interactivity = interactivityValue;
                }

                break;
            case CssPropertyId.InterestDelayEnd:
                var interestDelayEndValue = source.Rare.InterestDelayEnd;
                if (!CssValue.AreEqual(Rare.InterestDelayEnd, interestDelayEndValue))
                {
                    ChangeRare().InterestDelayEnd = interestDelayEndValue;
                }

                break;
            case CssPropertyId.InterestDelayStart:
                var interestDelayStartValue = source.Rare.InterestDelayStart;
                if (!CssValue.AreEqual(Rare.InterestDelayStart, interestDelayStartValue))
                {
                    ChangeRare().InterestDelayStart = interestDelayStartValue;
                }

                break;
            case CssPropertyId.InterpolateSize:
                var interpolateSizeValue = source.User.InterpolateSize;
                if (User.InterpolateSize != interpolateSizeValue)
                {
                    ChangeUser().InterpolateSize = interpolateSizeValue;
                }

                break;
            case CssPropertyId.Isolation:
                var isolationValue = source.Effect.Isolation;
                if (Effect.Isolation != isolationValue)
                {
                    ChangeEffect().Isolation = isolationValue;
                }

                break;
            case CssPropertyId.JustifyContent:
                var justifyContentValue = source.Flex.JustifyContent;
                if (!CssValue.AreEqual(Flex.JustifyContent, justifyContentValue))
                {
                    ChangeFlex().JustifyContent = justifyContentValue;
                }

                break;
            case CssPropertyId.JustifyItems:
                var justifyItemsValue = source.Flex.JustifyItems;
                if (!CssValue.AreEqual(Flex.JustifyItems, justifyItemsValue))
                {
                    ChangeFlex().JustifyItems = justifyItemsValue;
                }

                break;
            case CssPropertyId.JustifySelf:
                var justifySelfValue = source.Flex.JustifySelf;
                if (!CssValue.AreEqual(Flex.JustifySelf, justifySelfValue))
                {
                    ChangeFlex().JustifySelf = justifySelfValue;
                }

                break;
            case CssPropertyId.Left:
                var leftValue = source.Box.Left;
                if (Box.Left != leftValue)
                {
                    ChangeBox().Left = leftValue;
                }

                break;
            case CssPropertyId.LetterSpacing:
                var letterSpacingValue = source.Font.LetterSpacing;
                if (Font.LetterSpacing != letterSpacingValue)
                {
                    ChangeFont().LetterSpacing = letterSpacingValue;
                }

                break;
            case CssPropertyId.LightingColor:
                var lightingColorValue = source.Geometry.LightingColor;
                if (Geometry.LightingColor != lightingColorValue)
                {
                    ChangeGeometry().LightingColor = lightingColorValue;
                }

                break;
            case CssPropertyId.LineBreak:
                var lineBreakValue = source.Text.LineBreak;
                if (Text.LineBreak != lineBreakValue)
                {
                    ChangeText().LineBreak = lineBreakValue;
                }

                break;
            case CssPropertyId.LineHeight:
                var lineHeightValue = source.Text.LineHeight;
                if (Text.LineHeight != lineHeightValue)
                {
                    ChangeText().LineHeight = lineHeightValue;
                }

                break;
            case CssPropertyId.ListStyleImage:
                var listStyleImageValue = source.List.ListStyleImage;
                if (!CssValue.AreEqual(List.ListStyleImage, listStyleImageValue))
                {
                    ChangeList().ListStyleImage = listStyleImageValue;
                }

                break;
            case CssPropertyId.ListStylePosition:
                var listStylePositionValue = source.List.ListStylePosition;
                if (List.ListStylePosition != listStylePositionValue)
                {
                    ChangeList().ListStylePosition = listStylePositionValue;
                }

                break;
            case CssPropertyId.ListStyleType:
                var listStyleTypeValue = source.List.ListStyleType;
                if (!CssValue.AreEqual(List.ListStyleType, listStyleTypeValue))
                {
                    ChangeList().ListStyleType = listStyleTypeValue;
                }

                break;
            case CssPropertyId.MarginBottom:
                var marginBottomValue = source.Edge.MarginBottom;
                if (Edge.MarginBottom != marginBottomValue)
                {
                    ChangeEdge().MarginBottom = marginBottomValue;
                }

                break;
            case CssPropertyId.MarginLeft:
                var marginLeftValue = source.Edge.MarginLeft;
                if (Edge.MarginLeft != marginLeftValue)
                {
                    ChangeEdge().MarginLeft = marginLeftValue;
                }

                break;
            case CssPropertyId.MarginRight:
                var marginRightValue = source.Edge.MarginRight;
                if (Edge.MarginRight != marginRightValue)
                {
                    ChangeEdge().MarginRight = marginRightValue;
                }

                break;
            case CssPropertyId.MarginTop:
                var marginTopValue = source.Edge.MarginTop;
                if (Edge.MarginTop != marginTopValue)
                {
                    ChangeEdge().MarginTop = marginTopValue;
                }

                break;
            case CssPropertyId.MarginTrim:
                var marginTrimValue = source.Rare.MarginTrim;
                if (!CssValue.AreEqual(Rare.MarginTrim, marginTrimValue))
                {
                    ChangeRare().MarginTrim = marginTrimValue;
                }

                break;
            case CssPropertyId.MarkerEnd:
                var markerEndValue = source.Shape.MarkerEnd;
                if (!CssValue.AreEqual(Shape.MarkerEnd, markerEndValue))
                {
                    ChangeShape().MarkerEnd = markerEndValue;
                }

                break;
            case CssPropertyId.MarkerMid:
                var markerMidValue = source.Shape.MarkerMid;
                if (!CssValue.AreEqual(Shape.MarkerMid, markerMidValue))
                {
                    ChangeShape().MarkerMid = markerMidValue;
                }

                break;
            case CssPropertyId.MarkerStart:
                var markerStartValue = source.Shape.MarkerStart;
                if (!CssValue.AreEqual(Shape.MarkerStart, markerStartValue))
                {
                    ChangeShape().MarkerStart = markerStartValue;
                }

                break;
            case CssPropertyId.MaskClip:
                var maskClipValue = source.Effect.MaskClip;
                if (!CssValue.AreEqual(Effect.MaskClip, maskClipValue))
                {
                    ChangeEffect().MaskClip = maskClipValue;
                }

                break;
            case CssPropertyId.MaskComposite:
                var maskCompositeValue = source.Effect.MaskComposite;
                if (!CssValue.AreEqual(Effect.MaskComposite, maskCompositeValue))
                {
                    ChangeEffect().MaskComposite = maskCompositeValue;
                }

                break;
            case CssPropertyId.MaskImage:
                var maskImageValue = source.Effect.MaskImage;
                if (!CssValue.AreEqual(Effect.MaskImage, maskImageValue))
                {
                    ChangeEffect().MaskImage = maskImageValue;
                }

                break;
            case CssPropertyId.MaskMode:
                var maskModeValue = source.Effect.MaskMode;
                if (!CssValue.AreEqual(Effect.MaskMode, maskModeValue))
                {
                    ChangeEffect().MaskMode = maskModeValue;
                }

                break;
            case CssPropertyId.MaskOrigin:
                var maskOriginValue = source.Effect.MaskOrigin;
                if (!CssValue.AreEqual(Effect.MaskOrigin, maskOriginValue))
                {
                    ChangeEffect().MaskOrigin = maskOriginValue;
                }

                break;
            case CssPropertyId.MaskRepeat:
                var maskRepeatValue = source.Effect.MaskRepeat;
                if (!CssValue.AreEqual(Effect.MaskRepeat, maskRepeatValue))
                {
                    ChangeEffect().MaskRepeat = maskRepeatValue;
                }

                break;
            case CssPropertyId.MaskSize:
                var maskSizeValue = source.Effect.MaskSize;
                if (!CssValue.AreEqual(Effect.MaskSize, maskSizeValue))
                {
                    ChangeEffect().MaskSize = maskSizeValue;
                }

                break;
            case CssPropertyId.MaskType:
                var maskTypeValue = source.Effect.MaskType;
                if (Effect.MaskType != maskTypeValue)
                {
                    ChangeEffect().MaskType = maskTypeValue;
                }

                break;
            case CssPropertyId.MathDepth:
                var mathDepthValue = source.User.MathDepth;
                if (User.MathDepth != mathDepthValue)
                {
                    ChangeUser().MathDepth = mathDepthValue;
                }

                break;
            case CssPropertyId.MathShift:
                var mathShiftValue = source.User.MathShift;
                if (User.MathShift != mathShiftValue)
                {
                    ChangeUser().MathShift = mathShiftValue;
                }

                break;
            case CssPropertyId.MathStyle:
                var mathStyleValue = source.User.MathStyle;
                if (User.MathStyle != mathStyleValue)
                {
                    ChangeUser().MathStyle = mathStyleValue;
                }

                break;
            case CssPropertyId.MaxHeight:
                var maxHeightValue = source.Box.MaxHeight;
                if (Box.MaxHeight != maxHeightValue)
                {
                    ChangeBox().MaxHeight = maxHeightValue;
                }

                break;
            case CssPropertyId.MaxWidth:
                var maxWidthValue = source.Box.MaxWidth;
                if (Box.MaxWidth != maxWidthValue)
                {
                    ChangeBox().MaxWidth = maxWidthValue;
                }

                break;
            case CssPropertyId.MinHeight:
                var minHeightValue = source.Box.MinHeight;
                if (Box.MinHeight != minHeightValue)
                {
                    ChangeBox().MinHeight = minHeightValue;
                }

                break;
            case CssPropertyId.MinWidth:
                var minWidthValue = source.Box.MinWidth;
                if (Box.MinWidth != minWidthValue)
                {
                    ChangeBox().MinWidth = minWidthValue;
                }

                break;
            case CssPropertyId.MixBlendMode:
                var mixBlendModeValue = source.Effect.MixBlendMode;
                if (Effect.MixBlendMode != mixBlendModeValue)
                {
                    ChangeEffect().MixBlendMode = mixBlendModeValue;
                }

                break;
            case CssPropertyId.ObjectFit:
                var objectFitValue = source.Effect.ObjectFit;
                if (Effect.ObjectFit != objectFitValue)
                {
                    ChangeEffect().ObjectFit = objectFitValue;
                }

                break;
            case CssPropertyId.ObjectPosition:
                var objectPositionValue = source.Effect.ObjectPosition;
                if (!CssValue.AreEqual(Effect.ObjectPosition, objectPositionValue))
                {
                    ChangeEffect().ObjectPosition = objectPositionValue;
                }

                break;
            case CssPropertyId.ObjectViewBox:
                var objectViewBoxValue = source.Effect.ObjectViewBox;
                if (!CssValue.AreEqual(Effect.ObjectViewBox, objectViewBoxValue))
                {
                    ChangeEffect().ObjectViewBox = objectViewBoxValue;
                }

                break;
            case CssPropertyId.OffsetAnchor:
                var offsetAnchorValue = source.Rare.OffsetAnchor;
                if (!CssValue.AreEqual(Rare.OffsetAnchor, offsetAnchorValue))
                {
                    ChangeRare().OffsetAnchor = offsetAnchorValue;
                }

                break;
            case CssPropertyId.OffsetDistance:
                var offsetDistanceValue = source.Rare.OffsetDistance;
                if (!CssValue.AreEqual(Rare.OffsetDistance, offsetDistanceValue))
                {
                    ChangeRare().OffsetDistance = offsetDistanceValue;
                }

                break;
            case CssPropertyId.OffsetPath:
                var offsetPathValue = source.Rare.OffsetPath;
                if (!CssValue.AreEqual(Rare.OffsetPath, offsetPathValue))
                {
                    ChangeRare().OffsetPath = offsetPathValue;
                }

                break;
            case CssPropertyId.OffsetPosition:
                var offsetPositionValue = source.Rare.OffsetPosition;
                if (!CssValue.AreEqual(Rare.OffsetPosition, offsetPositionValue))
                {
                    ChangeRare().OffsetPosition = offsetPositionValue;
                }

                break;
            case CssPropertyId.OffsetRotate:
                var offsetRotateValue = source.Rare.OffsetRotate;
                if (!CssValue.AreEqual(Rare.OffsetRotate, offsetRotateValue))
                {
                    ChangeRare().OffsetRotate = offsetRotateValue;
                }

                break;
            case CssPropertyId.Opacity:
                var opacityValue = source.Effect.Opacity;
                if (Effect.Opacity != opacityValue)
                {
                    ChangeEffect().Opacity = opacityValue;
                }

                break;
            case CssPropertyId.Order:
                var orderValue = source.Flex.Order;
                if (Flex.Order != orderValue)
                {
                    ChangeFlex().Order = orderValue;
                }

                break;
            case CssPropertyId.Orphans:
                var orphansValue = source.List.Orphans;
                if (List.Orphans != orphansValue)
                {
                    ChangeList().Orphans = orphansValue;
                }

                break;
            case CssPropertyId.OutlineColor:
                var outlineColorValue = source.Border.OutlineColor;
                if (Border.OutlineColor != outlineColorValue)
                {
                    ChangeBorder().OutlineColor = outlineColorValue;
                }

                break;
            case CssPropertyId.OutlineOffset:
                var outlineOffsetValue = source.Border.OutlineOffset;
                if (Border.OutlineOffset != outlineOffsetValue)
                {
                    ChangeBorder().OutlineOffset = outlineOffsetValue;
                }

                break;
            case CssPropertyId.OutlineStyle:
                var outlineStyleValue = source.Border.OutlineStyle;
                if (Border.OutlineStyle != outlineStyleValue)
                {
                    ChangeBorder().OutlineStyle = outlineStyleValue;
                }

                break;
            case CssPropertyId.OutlineWidth:
                var outlineWidthValue = source.Border.OutlineWidth;
                if (Border.OutlineWidth != outlineWidthValue)
                {
                    ChangeBorder().OutlineWidth = outlineWidthValue;
                }

                break;
            case CssPropertyId.OverflowAnchor:
                var overflowAnchorValue = source.Scroll.OverflowAnchor;
                if (Scroll.OverflowAnchor != overflowAnchorValue)
                {
                    ChangeScroll().OverflowAnchor = overflowAnchorValue;
                }

                break;
            case CssPropertyId.OverflowClipMargin:
                var overflowClipMarginValue = source.Scroll.OverflowClipMargin;
                if (!CssValue.AreEqual(Scroll.OverflowClipMargin, overflowClipMarginValue))
                {
                    ChangeScroll().OverflowClipMargin = overflowClipMarginValue;
                }

                break;
            case CssPropertyId.OverflowWrap:
                var overflowWrapValue = source.Text.OverflowWrap;
                if (Text.OverflowWrap != overflowWrapValue)
                {
                    ChangeText().OverflowWrap = overflowWrapValue;
                }

                break;
            case CssPropertyId.OverflowX:
                var overflowXValue = source.Box.OverflowX;
                if (Box.OverflowX != overflowXValue)
                {
                    ChangeBox().OverflowX = overflowXValue;
                }

                break;
            case CssPropertyId.OverflowY:
                var overflowYValue = source.Box.OverflowY;
                if (Box.OverflowY != overflowYValue)
                {
                    ChangeBox().OverflowY = overflowYValue;
                }

                break;
            case CssPropertyId.Overlay:
                var overlayValue = source.Rare.Overlay;
                if (Rare.Overlay != overlayValue)
                {
                    ChangeRare().Overlay = overlayValue;
                }

                break;
            case CssPropertyId.OverscrollBehaviorX:
                var overscrollBehaviorXValue = source.Scroll.OverscrollBehaviorX;
                if (Scroll.OverscrollBehaviorX != overscrollBehaviorXValue)
                {
                    ChangeScroll().OverscrollBehaviorX = overscrollBehaviorXValue;
                }

                break;
            case CssPropertyId.OverscrollBehaviorY:
                var overscrollBehaviorYValue = source.Scroll.OverscrollBehaviorY;
                if (Scroll.OverscrollBehaviorY != overscrollBehaviorYValue)
                {
                    ChangeScroll().OverscrollBehaviorY = overscrollBehaviorYValue;
                }

                break;
            case CssPropertyId.PaddingBottom:
                var paddingBottomValue = source.Edge.PaddingBottom;
                if (Edge.PaddingBottom != paddingBottomValue)
                {
                    ChangeEdge().PaddingBottom = paddingBottomValue;
                }

                break;
            case CssPropertyId.PaddingLeft:
                var paddingLeftValue = source.Edge.PaddingLeft;
                if (Edge.PaddingLeft != paddingLeftValue)
                {
                    ChangeEdge().PaddingLeft = paddingLeftValue;
                }

                break;
            case CssPropertyId.PaddingRight:
                var paddingRightValue = source.Edge.PaddingRight;
                if (Edge.PaddingRight != paddingRightValue)
                {
                    ChangeEdge().PaddingRight = paddingRightValue;
                }

                break;
            case CssPropertyId.PaddingTop:
                var paddingTopValue = source.Edge.PaddingTop;
                if (Edge.PaddingTop != paddingTopValue)
                {
                    ChangeEdge().PaddingTop = paddingTopValue;
                }

                break;
            case CssPropertyId.Page:
                var pageValue = source.Column.Page;
                if (!CssValue.AreEqual(Column.Page, pageValue))
                {
                    ChangeColumn().Page = pageValue;
                }

                break;
            case CssPropertyId.PageMarginSafety:
                var pageMarginSafetyValue = source.Column.PageMarginSafety;
                if (Column.PageMarginSafety != pageMarginSafetyValue)
                {
                    ChangeColumn().PageMarginSafety = pageMarginSafetyValue;
                }

                break;
            case CssPropertyId.PageOrientation:
                var pageOrientationValue = source.Column.PageOrientation;
                if (Column.PageOrientation != pageOrientationValue)
                {
                    ChangeColumn().PageOrientation = pageOrientationValue;
                }

                break;
            case CssPropertyId.PaintOrder:
                var paintOrderValue = source.Shape.PaintOrder;
                if (!CssValue.AreEqual(Shape.PaintOrder, paintOrderValue))
                {
                    ChangeShape().PaintOrder = paintOrderValue;
                }

                break;
            case CssPropertyId.Perspective:
                var perspectiveValue = source.Effect.Perspective;
                if (!CssValue.AreEqual(Effect.Perspective, perspectiveValue))
                {
                    ChangeEffect().Perspective = perspectiveValue;
                }

                break;
            case CssPropertyId.PerspectiveOrigin:
                var perspectiveOriginValue = source.Effect.PerspectiveOrigin;
                if (!CssValue.AreEqual(Effect.PerspectiveOrigin, perspectiveOriginValue))
                {
                    ChangeEffect().PerspectiveOrigin = perspectiveOriginValue;
                }

                break;
            case CssPropertyId.PointerEvents:
                var pointerEventsValue = source.User.PointerEvents;
                if (User.PointerEvents != pointerEventsValue)
                {
                    ChangeUser().PointerEvents = pointerEventsValue;
                }

                break;
            case CssPropertyId.Position:
                var positionValue = source.Box.Position;
                if (Box.Position != positionValue)
                {
                    ChangeBox().Position = positionValue;
                }

                break;
            case CssPropertyId.PositionAnchor:
                var positionAnchorValue = source.Rare.PositionAnchor;
                if (!CssValue.AreEqual(Rare.PositionAnchor, positionAnchorValue))
                {
                    ChangeRare().PositionAnchor = positionAnchorValue;
                }

                break;
            case CssPropertyId.PositionArea:
                var positionAreaValue = source.Rare.PositionArea;
                if (!CssValue.AreEqual(Rare.PositionArea, positionAreaValue))
                {
                    ChangeRare().PositionArea = positionAreaValue;
                }

                break;
            case CssPropertyId.PositionTryFallbacks:
                var positionTryFallbacksValue = source.Rare.PositionTryFallbacks;
                if (!CssValue.AreEqual(Rare.PositionTryFallbacks, positionTryFallbacksValue))
                {
                    ChangeRare().PositionTryFallbacks = positionTryFallbacksValue;
                }

                break;
            case CssPropertyId.PositionTryOrder:
                var positionTryOrderValue = source.Rare.PositionTryOrder;
                if (Rare.PositionTryOrder != positionTryOrderValue)
                {
                    ChangeRare().PositionTryOrder = positionTryOrderValue;
                }

                break;
            case CssPropertyId.PositionVisibility:
                var positionVisibilityValue = source.Rare.PositionVisibility;
                if (!CssValue.AreEqual(Rare.PositionVisibility, positionVisibilityValue))
                {
                    ChangeRare().PositionVisibility = positionVisibilityValue;
                }

                break;
            case CssPropertyId.PrintColorAdjust:
                var printColorAdjustValue = source.User.PrintColorAdjust;
                if (User.PrintColorAdjust != printColorAdjustValue)
                {
                    ChangeUser().PrintColorAdjust = printColorAdjustValue;
                }

                break;
            case CssPropertyId.Quotes:
                var quotesValue = source.List.Quotes;
                if (!CssValue.AreEqual(List.Quotes, quotesValue))
                {
                    ChangeList().Quotes = quotesValue;
                }

                break;
            case CssPropertyId.R:
                var rValue = source.Geometry.R;
                if (Geometry.R != rValue)
                {
                    ChangeGeometry().R = rValue;
                }

                break;
            case CssPropertyId.ReadingFlow:
                var readingFlowValue = source.Rare.ReadingFlow;
                if (Rare.ReadingFlow != readingFlowValue)
                {
                    ChangeRare().ReadingFlow = readingFlowValue;
                }

                break;
            case CssPropertyId.ReadingOrder:
                var readingOrderValue = source.Rare.ReadingOrder;
                if (Rare.ReadingOrder != readingOrderValue)
                {
                    ChangeRare().ReadingOrder = readingOrderValue;
                }

                break;
            case CssPropertyId.Resize:
                var resizeValue = source.Rare.Resize;
                if (Rare.Resize != resizeValue)
                {
                    ChangeRare().Resize = resizeValue;
                }

                break;
            case CssPropertyId.Right:
                var rightValue = source.Box.Right;
                if (Box.Right != rightValue)
                {
                    ChangeBox().Right = rightValue;
                }

                break;
            case CssPropertyId.Rotate:
                var rotateValue = source.Effect.Rotate;
                if (!CssValue.AreEqual(Effect.Rotate, rotateValue))
                {
                    ChangeEffect().Rotate = rotateValue;
                }

                break;
            case CssPropertyId.RowGap:
                var rowGapValue = source.Flex.RowGap;
                if (Flex.RowGap != rowGapValue)
                {
                    ChangeFlex().RowGap = rowGapValue;
                }

                break;
            case CssPropertyId.RowRuleBreak:
                var rowRuleBreakValue = source.Column.RowRuleBreak;
                if (Column.RowRuleBreak != rowRuleBreakValue)
                {
                    ChangeColumn().RowRuleBreak = rowRuleBreakValue;
                }

                break;
            case CssPropertyId.RowRuleColor:
                var rowRuleColorValue = source.Column.RowRuleColor;
                if (!CssValue.AreEqual(Column.RowRuleColor, rowRuleColorValue))
                {
                    ChangeColumn().RowRuleColor = rowRuleColorValue;
                }

                break;
            case CssPropertyId.RowRuleInsetCapEnd:
                var rowRuleInsetCapEndValue = source.Column.RowRuleInsetCapEnd;
                if (!CssValue.AreEqual(Column.RowRuleInsetCapEnd, rowRuleInsetCapEndValue))
                {
                    ChangeColumn().RowRuleInsetCapEnd = rowRuleInsetCapEndValue;
                }

                break;
            case CssPropertyId.RowRuleInsetCapStart:
                var rowRuleInsetCapStartValue = source.Column.RowRuleInsetCapStart;
                if (!CssValue.AreEqual(Column.RowRuleInsetCapStart, rowRuleInsetCapStartValue))
                {
                    ChangeColumn().RowRuleInsetCapStart = rowRuleInsetCapStartValue;
                }

                break;
            case CssPropertyId.RowRuleInsetJunctionEnd:
                var rowRuleInsetJunctionEndValue = source.Column.RowRuleInsetJunctionEnd;
                if (!CssValue.AreEqual(Column.RowRuleInsetJunctionEnd, rowRuleInsetJunctionEndValue))
                {
                    ChangeColumn().RowRuleInsetJunctionEnd = rowRuleInsetJunctionEndValue;
                }

                break;
            case CssPropertyId.RowRuleInsetJunctionStart:
                var rowRuleInsetJunctionStartValue = source.Column.RowRuleInsetJunctionStart;
                if (!CssValue.AreEqual(Column.RowRuleInsetJunctionStart, rowRuleInsetJunctionStartValue))
                {
                    ChangeColumn().RowRuleInsetJunctionStart = rowRuleInsetJunctionStartValue;
                }

                break;
            case CssPropertyId.RowRuleStyle:
                var rowRuleStyleValue = source.Column.RowRuleStyle;
                if (!CssValue.AreEqual(Column.RowRuleStyle, rowRuleStyleValue))
                {
                    ChangeColumn().RowRuleStyle = rowRuleStyleValue;
                }

                break;
            case CssPropertyId.RowRuleVisibilityItems:
                var rowRuleVisibilityItemsValue = source.Column.RowRuleVisibilityItems;
                if (Column.RowRuleVisibilityItems != rowRuleVisibilityItemsValue)
                {
                    ChangeColumn().RowRuleVisibilityItems = rowRuleVisibilityItemsValue;
                }

                break;
            case CssPropertyId.RowRuleWidth:
                var rowRuleWidthValue = source.Column.RowRuleWidth;
                if (!CssValue.AreEqual(Column.RowRuleWidth, rowRuleWidthValue))
                {
                    ChangeColumn().RowRuleWidth = rowRuleWidthValue;
                }

                break;
            case CssPropertyId.RubyAlign:
                var rubyAlignValue = source.Text.RubyAlign;
                if (Text.RubyAlign != rubyAlignValue)
                {
                    ChangeText().RubyAlign = rubyAlignValue;
                }

                break;
            case CssPropertyId.RubyOverhang:
                var rubyOverhangValue = source.Text.RubyOverhang;
                if (!CssValue.AreEqual(Text.RubyOverhang, rubyOverhangValue))
                {
                    ChangeText().RubyOverhang = rubyOverhangValue;
                }

                break;
            case CssPropertyId.RubyPosition:
                var rubyPositionValue = source.Text.RubyPosition;
                if (!CssValue.AreEqual(Text.RubyPosition, rubyPositionValue))
                {
                    ChangeText().RubyPosition = rubyPositionValue;
                }

                break;
            case CssPropertyId.RuleOverlap:
                var ruleOverlapValue = source.Column.RuleOverlap;
                if (Column.RuleOverlap != ruleOverlapValue)
                {
                    ChangeColumn().RuleOverlap = ruleOverlapValue;
                }

                break;
            case CssPropertyId.Rx:
                var rxValue = source.Geometry.Rx;
                if (Geometry.Rx != rxValue)
                {
                    ChangeGeometry().Rx = rxValue;
                }

                break;
            case CssPropertyId.Ry:
                var ryValue = source.Geometry.Ry;
                if (Geometry.Ry != ryValue)
                {
                    ChangeGeometry().Ry = ryValue;
                }

                break;
            case CssPropertyId.Scale:
                var scaleValue = source.Effect.Scale;
                if (!CssValue.AreEqual(Effect.Scale, scaleValue))
                {
                    ChangeEffect().Scale = scaleValue;
                }

                break;
            case CssPropertyId.ScrollAxisLock:
                var scrollAxisLockValue = source.Scroll.ScrollAxisLock;
                if (Scroll.ScrollAxisLock != scrollAxisLockValue)
                {
                    ChangeScroll().ScrollAxisLock = scrollAxisLockValue;
                }

                break;
            case CssPropertyId.ScrollBehavior:
                var scrollBehaviorValue = source.Scroll.ScrollBehavior;
                if (Scroll.ScrollBehavior != scrollBehaviorValue)
                {
                    ChangeScroll().ScrollBehavior = scrollBehaviorValue;
                }

                break;
            case CssPropertyId.ScrollInitialTarget:
                var scrollInitialTargetValue = source.Scroll.ScrollInitialTarget;
                if (Scroll.ScrollInitialTarget != scrollInitialTargetValue)
                {
                    ChangeScroll().ScrollInitialTarget = scrollInitialTargetValue;
                }

                break;
            case CssPropertyId.ScrollMarginBottom:
                var scrollMarginBottomValue = source.Scroll.ScrollMarginBottom;
                if (Scroll.ScrollMarginBottom != scrollMarginBottomValue)
                {
                    ChangeScroll().ScrollMarginBottom = scrollMarginBottomValue;
                }

                break;
            case CssPropertyId.ScrollMarginLeft:
                var scrollMarginLeftValue = source.Scroll.ScrollMarginLeft;
                if (Scroll.ScrollMarginLeft != scrollMarginLeftValue)
                {
                    ChangeScroll().ScrollMarginLeft = scrollMarginLeftValue;
                }

                break;
            case CssPropertyId.ScrollMarginRight:
                var scrollMarginRightValue = source.Scroll.ScrollMarginRight;
                if (Scroll.ScrollMarginRight != scrollMarginRightValue)
                {
                    ChangeScroll().ScrollMarginRight = scrollMarginRightValue;
                }

                break;
            case CssPropertyId.ScrollMarginTop:
                var scrollMarginTopValue = source.Scroll.ScrollMarginTop;
                if (Scroll.ScrollMarginTop != scrollMarginTopValue)
                {
                    ChangeScroll().ScrollMarginTop = scrollMarginTopValue;
                }

                break;
            case CssPropertyId.ScrollMarkerGroup:
                var scrollMarkerGroupValue = source.Scroll.ScrollMarkerGroup;
                if (!CssValue.AreEqual(Scroll.ScrollMarkerGroup, scrollMarkerGroupValue))
                {
                    ChangeScroll().ScrollMarkerGroup = scrollMarkerGroupValue;
                }

                break;
            case CssPropertyId.ScrollPaddingBottom:
                var scrollPaddingBottomValue = source.Scroll.ScrollPaddingBottom;
                if (Scroll.ScrollPaddingBottom != scrollPaddingBottomValue)
                {
                    ChangeScroll().ScrollPaddingBottom = scrollPaddingBottomValue;
                }

                break;
            case CssPropertyId.ScrollPaddingLeft:
                var scrollPaddingLeftValue = source.Scroll.ScrollPaddingLeft;
                if (Scroll.ScrollPaddingLeft != scrollPaddingLeftValue)
                {
                    ChangeScroll().ScrollPaddingLeft = scrollPaddingLeftValue;
                }

                break;
            case CssPropertyId.ScrollPaddingRight:
                var scrollPaddingRightValue = source.Scroll.ScrollPaddingRight;
                if (Scroll.ScrollPaddingRight != scrollPaddingRightValue)
                {
                    ChangeScroll().ScrollPaddingRight = scrollPaddingRightValue;
                }

                break;
            case CssPropertyId.ScrollPaddingTop:
                var scrollPaddingTopValue = source.Scroll.ScrollPaddingTop;
                if (Scroll.ScrollPaddingTop != scrollPaddingTopValue)
                {
                    ChangeScroll().ScrollPaddingTop = scrollPaddingTopValue;
                }

                break;
            case CssPropertyId.ScrollSnapAlign:
                var scrollSnapAlignValue = source.Scroll.ScrollSnapAlign;
                if (!CssValue.AreEqual(Scroll.ScrollSnapAlign, scrollSnapAlignValue))
                {
                    ChangeScroll().ScrollSnapAlign = scrollSnapAlignValue;
                }

                break;
            case CssPropertyId.ScrollSnapStop:
                var scrollSnapStopValue = source.Scroll.ScrollSnapStop;
                if (Scroll.ScrollSnapStop != scrollSnapStopValue)
                {
                    ChangeScroll().ScrollSnapStop = scrollSnapStopValue;
                }

                break;
            case CssPropertyId.ScrollSnapType:
                var scrollSnapTypeValue = source.Scroll.ScrollSnapType;
                if (!CssValue.AreEqual(Scroll.ScrollSnapType, scrollSnapTypeValue))
                {
                    ChangeScroll().ScrollSnapType = scrollSnapTypeValue;
                }

                break;
            case CssPropertyId.ScrollTargetGroup:
                var scrollTargetGroupValue = source.Scroll.ScrollTargetGroup;
                if (Scroll.ScrollTargetGroup != scrollTargetGroupValue)
                {
                    ChangeScroll().ScrollTargetGroup = scrollTargetGroupValue;
                }

                break;
            case CssPropertyId.ScrollTimelineAxis:
                var scrollTimelineAxisValue = source.Scroll.ScrollTimelineAxis;
                if (!CssValue.AreEqual(Scroll.ScrollTimelineAxis, scrollTimelineAxisValue))
                {
                    ChangeScroll().ScrollTimelineAxis = scrollTimelineAxisValue;
                }

                break;
            case CssPropertyId.ScrollTimelineName:
                var scrollTimelineNameValue = source.Scroll.ScrollTimelineName;
                if (!CssValue.AreEqual(Scroll.ScrollTimelineName, scrollTimelineNameValue))
                {
                    ChangeScroll().ScrollTimelineName = scrollTimelineNameValue;
                }

                break;
            case CssPropertyId.ScrollbarColor:
                var scrollbarColorValue = source.User.ScrollbarColor;
                if (!CssValue.AreEqual(User.ScrollbarColor, scrollbarColorValue))
                {
                    ChangeUser().ScrollbarColor = scrollbarColorValue;
                }

                break;
            case CssPropertyId.ScrollbarGutter:
                var scrollbarGutterValue = source.Scroll.ScrollbarGutter;
                if (!CssValue.AreEqual(Scroll.ScrollbarGutter, scrollbarGutterValue))
                {
                    ChangeScroll().ScrollbarGutter = scrollbarGutterValue;
                }

                break;
            case CssPropertyId.ScrollbarWidth:
                var scrollbarWidthValue = source.Scroll.ScrollbarWidth;
                if (Scroll.ScrollbarWidth != scrollbarWidthValue)
                {
                    ChangeScroll().ScrollbarWidth = scrollbarWidthValue;
                }

                break;
            case CssPropertyId.ShapeImageThreshold:
                var shapeImageThresholdValue = source.Rare.ShapeImageThreshold;
                if (Rare.ShapeImageThreshold != shapeImageThresholdValue)
                {
                    ChangeRare().ShapeImageThreshold = shapeImageThresholdValue;
                }

                break;
            case CssPropertyId.ShapeMargin:
                var shapeMarginValue = source.Rare.ShapeMargin;
                if (!CssValue.AreEqual(Rare.ShapeMargin, shapeMarginValue))
                {
                    ChangeRare().ShapeMargin = shapeMarginValue;
                }

                break;
            case CssPropertyId.ShapeOutside:
                var shapeOutsideValue = source.Rare.ShapeOutside;
                if (!CssValue.AreEqual(Rare.ShapeOutside, shapeOutsideValue))
                {
                    ChangeRare().ShapeOutside = shapeOutsideValue;
                }

                break;
            case CssPropertyId.ShapeRendering:
                var shapeRenderingValue = source.Shape.ShapeRendering;
                if (Shape.ShapeRendering != shapeRenderingValue)
                {
                    ChangeShape().ShapeRendering = shapeRenderingValue;
                }

                break;
            case CssPropertyId.Size:
                var sizeValue = source.Column.Size;
                if (!CssValue.AreEqual(Column.Size, sizeValue))
                {
                    ChangeColumn().Size = sizeValue;
                }

                break;
            case CssPropertyId.Speak:
                var speakValue = source.User.Speak;
                if (User.Speak != speakValue)
                {
                    ChangeUser().Speak = speakValue;
                }

                break;
            case CssPropertyId.StopColor:
                var stopColorValue = source.Geometry.StopColor;
                if (Geometry.StopColor != stopColorValue)
                {
                    ChangeGeometry().StopColor = stopColorValue;
                }

                break;
            case CssPropertyId.StopOpacity:
                var stopOpacityValue = source.Geometry.StopOpacity;
                if (Geometry.StopOpacity != stopOpacityValue)
                {
                    ChangeGeometry().StopOpacity = stopOpacityValue;
                }

                break;
            case CssPropertyId.Stroke:
                var strokeValue = source.Shape.Stroke;
                if (!CssValue.AreEqual(Shape.Stroke, strokeValue))
                {
                    ChangeShape().Stroke = strokeValue;
                }

                break;
            case CssPropertyId.StrokeDasharray:
                var strokeDasharrayValue = source.Shape.StrokeDasharray;
                if (!CssValue.AreEqual(Shape.StrokeDasharray, strokeDasharrayValue))
                {
                    ChangeShape().StrokeDasharray = strokeDasharrayValue;
                }

                break;
            case CssPropertyId.StrokeDashoffset:
                var strokeDashoffsetValue = source.Shape.StrokeDashoffset;
                if (Shape.StrokeDashoffset != strokeDashoffsetValue)
                {
                    ChangeShape().StrokeDashoffset = strokeDashoffsetValue;
                }

                break;
            case CssPropertyId.StrokeLinecap:
                var strokeLinecapValue = source.Shape.StrokeLinecap;
                if (Shape.StrokeLinecap != strokeLinecapValue)
                {
                    ChangeShape().StrokeLinecap = strokeLinecapValue;
                }

                break;
            case CssPropertyId.StrokeLinejoin:
                var strokeLinejoinValue = source.Shape.StrokeLinejoin;
                if (Shape.StrokeLinejoin != strokeLinejoinValue)
                {
                    ChangeShape().StrokeLinejoin = strokeLinejoinValue;
                }

                break;
            case CssPropertyId.StrokeMiterlimit:
                var strokeMiterlimitValue = source.Shape.StrokeMiterlimit;
                if (Shape.StrokeMiterlimit != strokeMiterlimitValue)
                {
                    ChangeShape().StrokeMiterlimit = strokeMiterlimitValue;
                }

                break;
            case CssPropertyId.StrokeOpacity:
                var strokeOpacityValue = source.Shape.StrokeOpacity;
                if (Shape.StrokeOpacity != strokeOpacityValue)
                {
                    ChangeShape().StrokeOpacity = strokeOpacityValue;
                }

                break;
            case CssPropertyId.StrokeWidth:
                var strokeWidthValue = source.Shape.StrokeWidth;
                if (Shape.StrokeWidth != strokeWidthValue)
                {
                    ChangeShape().StrokeWidth = strokeWidthValue;
                }

                break;
            case CssPropertyId.TabSize:
                var tabSizeValue = source.Text.TabSize;
                if (Text.TabSize != tabSizeValue)
                {
                    ChangeText().TabSize = tabSizeValue;
                }

                break;
            case CssPropertyId.TableLayout:
                var tableLayoutValue = source.Box.TableLayout;
                if (Box.TableLayout != tableLayoutValue)
                {
                    ChangeBox().TableLayout = tableLayoutValue;
                }

                break;
            case CssPropertyId.TextAlign:
                var textAlignValue = source.Text.TextAlign;
                if (Text.TextAlign != textAlignValue)
                {
                    ChangeText().TextAlign = textAlignValue;
                }

                break;
            case CssPropertyId.TextAlignLast:
                var textAlignLastValue = source.Text.TextAlignLast;
                if (Text.TextAlignLast != textAlignLastValue)
                {
                    ChangeText().TextAlignLast = textAlignLastValue;
                }

                break;
            case CssPropertyId.TextAnchor:
                var textAnchorValue = source.Shape.TextAnchor;
                if (Shape.TextAnchor != textAnchorValue)
                {
                    ChangeShape().TextAnchor = textAnchorValue;
                }

                break;
            case CssPropertyId.TextAutospace:
                var textAutospaceValue = source.Text.TextAutospace;
                if (Text.TextAutospace != textAutospaceValue)
                {
                    ChangeText().TextAutospace = textAutospaceValue;
                }

                break;
            case CssPropertyId.TextBoxEdge:
                var textBoxEdgeValue = source.Text.TextBoxEdge;
                if (!CssValue.AreEqual(Text.TextBoxEdge, textBoxEdgeValue))
                {
                    ChangeText().TextBoxEdge = textBoxEdgeValue;
                }

                break;
            case CssPropertyId.TextBoxTrim:
                var textBoxTrimValue = source.Rare.TextBoxTrim;
                if (Rare.TextBoxTrim != textBoxTrimValue)
                {
                    ChangeRare().TextBoxTrim = textBoxTrimValue;
                }

                break;
            case CssPropertyId.TextCombineUpright:
                var textCombineUprightValue = source.Text.TextCombineUpright;
                if (Text.TextCombineUpright != textCombineUprightValue)
                {
                    ChangeText().TextCombineUpright = textCombineUprightValue;
                }

                break;
            case CssPropertyId.TextDecorationColor:
                var textDecorationColorValue = source.Decoration.TextDecorationColor;
                if (Decoration.TextDecorationColor != textDecorationColorValue)
                {
                    ChangeDecoration().TextDecorationColor = textDecorationColorValue;
                }

                break;
            case CssPropertyId.TextDecorationInset:
                var textDecorationInsetValue = source.Decoration.TextDecorationInset;
                if (!CssValue.AreEqual(Decoration.TextDecorationInset, textDecorationInsetValue))
                {
                    ChangeDecoration().TextDecorationInset = textDecorationInsetValue;
                }

                break;
            case CssPropertyId.TextDecorationLine:
                var textDecorationLineValue = source.Decoration.TextDecorationLine;
                if (Decoration.TextDecorationLine != textDecorationLineValue)
                {
                    ChangeDecoration().TextDecorationLine = textDecorationLineValue;
                }

                break;
            case CssPropertyId.TextDecorationSkipInk:
                var textDecorationSkipInkValue = source.Text.TextDecorationSkipInk;
                if (Text.TextDecorationSkipInk != textDecorationSkipInkValue)
                {
                    ChangeText().TextDecorationSkipInk = textDecorationSkipInkValue;
                }

                break;
            case CssPropertyId.TextDecorationStyle:
                var textDecorationStyleValue = source.Decoration.TextDecorationStyle;
                if (Decoration.TextDecorationStyle != textDecorationStyleValue)
                {
                    ChangeDecoration().TextDecorationStyle = textDecorationStyleValue;
                }

                break;
            case CssPropertyId.TextDecorationThickness:
                var textDecorationThicknessValue = source.Decoration.TextDecorationThickness;
                if (Decoration.TextDecorationThickness != textDecorationThicknessValue)
                {
                    ChangeDecoration().TextDecorationThickness = textDecorationThicknessValue;
                }

                break;
            case CssPropertyId.TextEmphasisColor:
                var textEmphasisColorValue = source.Text.TextEmphasisColor;
                if (Text.TextEmphasisColor != textEmphasisColorValue)
                {
                    ChangeText().TextEmphasisColor = textEmphasisColorValue;
                }

                break;
            case CssPropertyId.TextEmphasisPosition:
                var textEmphasisPositionValue = source.Text.TextEmphasisPosition;
                if (!CssValue.AreEqual(Text.TextEmphasisPosition, textEmphasisPositionValue))
                {
                    ChangeText().TextEmphasisPosition = textEmphasisPositionValue;
                }

                break;
            case CssPropertyId.TextEmphasisStyle:
                var textEmphasisStyleValue = source.Text.TextEmphasisStyle;
                if (!CssValue.AreEqual(Text.TextEmphasisStyle, textEmphasisStyleValue))
                {
                    ChangeText().TextEmphasisStyle = textEmphasisStyleValue;
                }

                break;
            case CssPropertyId.TextFit:
                var textFitValue = source.Text.TextFit;
                if (!CssValue.AreEqual(Text.TextFit, textFitValue))
                {
                    ChangeText().TextFit = textFitValue;
                }

                break;
            case CssPropertyId.TextIndent:
                var textIndentValue = source.Text.TextIndent;
                if (!CssValue.AreEqual(Text.TextIndent, textIndentValue))
                {
                    ChangeText().TextIndent = textIndentValue;
                }

                break;
            case CssPropertyId.TextJustify:
                var textJustifyValue = source.Text.TextJustify;
                if (Text.TextJustify != textJustifyValue)
                {
                    ChangeText().TextJustify = textJustifyValue;
                }

                break;
            case CssPropertyId.TextOrientation:
                var textOrientationValue = source.Text.TextOrientation;
                if (Text.TextOrientation != textOrientationValue)
                {
                    ChangeText().TextOrientation = textOrientationValue;
                }

                break;
            case CssPropertyId.TextOverflow:
                var textOverflowValue = source.Box.TextOverflow;
                if (!CssValue.AreEqual(Box.TextOverflow, textOverflowValue))
                {
                    ChangeBox().TextOverflow = textOverflowValue;
                }

                break;
            case CssPropertyId.TextRendering:
                var textRenderingValue = source.Font.TextRendering;
                if (Font.TextRendering != textRenderingValue)
                {
                    ChangeFont().TextRendering = textRenderingValue;
                }

                break;
            case CssPropertyId.TextShadow:
                var textShadowValue = source.Text.TextShadow;
                if (!CssValue.AreEqual(Text.TextShadow, textShadowValue))
                {
                    ChangeText().TextShadow = textShadowValue;
                }

                break;
            case CssPropertyId.TextSizeAdjust:
                var textSizeAdjustValue = source.Font.TextSizeAdjust;
                if (Font.TextSizeAdjust != textSizeAdjustValue)
                {
                    ChangeFont().TextSizeAdjust = textSizeAdjustValue;
                }

                break;
            case CssPropertyId.TextSpacingTrim:
                var textSpacingTrimValue = source.Font.TextSpacingTrim;
                if (Font.TextSpacingTrim != textSpacingTrimValue)
                {
                    ChangeFont().TextSpacingTrim = textSpacingTrimValue;
                }

                break;
            case CssPropertyId.TextTransform:
                var textTransformValue = source.Text.TextTransform;
                if (Text.TextTransform != textTransformValue)
                {
                    ChangeText().TextTransform = textTransformValue;
                }

                break;
            case CssPropertyId.TextUnderlineOffset:
                var textUnderlineOffsetValue = source.Text.TextUnderlineOffset;
                if (Text.TextUnderlineOffset != textUnderlineOffsetValue)
                {
                    ChangeText().TextUnderlineOffset = textUnderlineOffsetValue;
                }

                break;
            case CssPropertyId.TextUnderlinePosition:
                var textUnderlinePositionValue = source.Text.TextUnderlinePosition;
                if (!CssValue.AreEqual(Text.TextUnderlinePosition, textUnderlinePositionValue))
                {
                    ChangeText().TextUnderlinePosition = textUnderlinePositionValue;
                }

                break;
            case CssPropertyId.TextWrapMode:
                var textWrapModeValue = source.Text.TextWrapMode;
                if (Text.TextWrapMode != textWrapModeValue)
                {
                    ChangeText().TextWrapMode = textWrapModeValue;
                }

                break;
            case CssPropertyId.TextWrapStyle:
                var textWrapStyleValue = source.Text.TextWrapStyle;
                if (Text.TextWrapStyle != textWrapStyleValue)
                {
                    ChangeText().TextWrapStyle = textWrapStyleValue;
                }

                break;
            case CssPropertyId.TimelineScope:
                var timelineScopeValue = source.Motion.TimelineScope;
                if (!CssValue.AreEqual(Motion.TimelineScope, timelineScopeValue))
                {
                    ChangeMotion().TimelineScope = timelineScopeValue;
                }

                break;
            case CssPropertyId.TimelineTriggerActivationRangeEnd:
                var timelineTriggerActivationRangeEndValue = source.Motion.TimelineTriggerActivationRangeEnd;
                if (!CssValue.AreEqual(Motion.TimelineTriggerActivationRangeEnd, timelineTriggerActivationRangeEndValue))
                {
                    ChangeMotion().TimelineTriggerActivationRangeEnd = timelineTriggerActivationRangeEndValue;
                }

                break;
            case CssPropertyId.TimelineTriggerActivationRangeStart:
                var timelineTriggerActivationRangeStartValue = source.Motion.TimelineTriggerActivationRangeStart;
                if (!CssValue.AreEqual(Motion.TimelineTriggerActivationRangeStart, timelineTriggerActivationRangeStartValue))
                {
                    ChangeMotion().TimelineTriggerActivationRangeStart = timelineTriggerActivationRangeStartValue;
                }

                break;
            case CssPropertyId.TimelineTriggerActiveRangeEnd:
                var timelineTriggerActiveRangeEndValue = source.Motion.TimelineTriggerActiveRangeEnd;
                if (!CssValue.AreEqual(Motion.TimelineTriggerActiveRangeEnd, timelineTriggerActiveRangeEndValue))
                {
                    ChangeMotion().TimelineTriggerActiveRangeEnd = timelineTriggerActiveRangeEndValue;
                }

                break;
            case CssPropertyId.TimelineTriggerActiveRangeStart:
                var timelineTriggerActiveRangeStartValue = source.Motion.TimelineTriggerActiveRangeStart;
                if (!CssValue.AreEqual(Motion.TimelineTriggerActiveRangeStart, timelineTriggerActiveRangeStartValue))
                {
                    ChangeMotion().TimelineTriggerActiveRangeStart = timelineTriggerActiveRangeStartValue;
                }

                break;
            case CssPropertyId.TimelineTriggerName:
                var timelineTriggerNameValue = source.Motion.TimelineTriggerName;
                if (!CssValue.AreEqual(Motion.TimelineTriggerName, timelineTriggerNameValue))
                {
                    ChangeMotion().TimelineTriggerName = timelineTriggerNameValue;
                }

                break;
            case CssPropertyId.TimelineTriggerSource:
                var timelineTriggerSourceValue = source.Motion.TimelineTriggerSource;
                if (!CssValue.AreEqual(Motion.TimelineTriggerSource, timelineTriggerSourceValue))
                {
                    ChangeMotion().TimelineTriggerSource = timelineTriggerSourceValue;
                }

                break;
            case CssPropertyId.Top:
                var topValue = source.Box.Top;
                if (Box.Top != topValue)
                {
                    ChangeBox().Top = topValue;
                }

                break;
            case CssPropertyId.TouchAction:
                var touchActionValue = source.Rare.TouchAction;
                if (!CssValue.AreEqual(Rare.TouchAction, touchActionValue))
                {
                    ChangeRare().TouchAction = touchActionValue;
                }

                break;
            case CssPropertyId.Transform:
                var transformValue = source.Effect.Transform;
                if (!CssValue.AreEqual(Effect.Transform, transformValue))
                {
                    ChangeEffect().Transform = transformValue;
                }

                break;
            case CssPropertyId.TransformBox:
                var transformBoxValue = source.Effect.TransformBox;
                if (Effect.TransformBox != transformBoxValue)
                {
                    ChangeEffect().TransformBox = transformBoxValue;
                }

                break;
            case CssPropertyId.TransformOrigin:
                var transformOriginValue = source.Effect.TransformOrigin;
                if (!CssValue.AreEqual(Effect.TransformOrigin, transformOriginValue))
                {
                    ChangeEffect().TransformOrigin = transformOriginValue;
                }

                break;
            case CssPropertyId.TransformStyle:
                var transformStyleValue = source.Effect.TransformStyle;
                if (Effect.TransformStyle != transformStyleValue)
                {
                    ChangeEffect().TransformStyle = transformStyleValue;
                }

                break;
            case CssPropertyId.TransitionBehavior:
                var transitionBehaviorValue = source.Motion.TransitionBehavior;
                if (!CssValue.AreEqual(Motion.TransitionBehavior, transitionBehaviorValue))
                {
                    ChangeMotion().TransitionBehavior = transitionBehaviorValue;
                }

                break;
            case CssPropertyId.TransitionDelay:
                var transitionDelayValue = source.Motion.TransitionDelay;
                if (!CssValue.AreEqual(Motion.TransitionDelay, transitionDelayValue))
                {
                    ChangeMotion().TransitionDelay = transitionDelayValue;
                }

                break;
            case CssPropertyId.TransitionDuration:
                var transitionDurationValue = source.Motion.TransitionDuration;
                if (!CssValue.AreEqual(Motion.TransitionDuration, transitionDurationValue))
                {
                    ChangeMotion().TransitionDuration = transitionDurationValue;
                }

                break;
            case CssPropertyId.TransitionProperty:
                var transitionPropertyValue = source.Motion.TransitionProperty;
                if (!CssValue.AreEqual(Motion.TransitionProperty, transitionPropertyValue))
                {
                    ChangeMotion().TransitionProperty = transitionPropertyValue;
                }

                break;
            case CssPropertyId.TransitionTimingFunction:
                var transitionTimingFunctionValue = source.Motion.TransitionTimingFunction;
                if (!CssValue.AreEqual(Motion.TransitionTimingFunction, transitionTimingFunctionValue))
                {
                    ChangeMotion().TransitionTimingFunction = transitionTimingFunctionValue;
                }

                break;
            case CssPropertyId.Translate:
                var translateValue = source.Effect.Translate;
                if (!CssValue.AreEqual(Effect.Translate, translateValue))
                {
                    ChangeEffect().Translate = translateValue;
                }

                break;
            case CssPropertyId.TriggerScope:
                var triggerScopeValue = source.Rare.TriggerScope;
                if (!CssValue.AreEqual(Rare.TriggerScope, triggerScopeValue))
                {
                    ChangeRare().TriggerScope = triggerScopeValue;
                }

                break;
            case CssPropertyId.UnicodeBidi:
                var unicodeBidiValue = source.Box.UnicodeBidi;
                if (Box.UnicodeBidi != unicodeBidiValue)
                {
                    ChangeBox().UnicodeBidi = unicodeBidiValue;
                }

                break;
            case CssPropertyId.UserSelect:
                var userSelectValue = source.User.UserSelect;
                if (User.UserSelect != userSelectValue)
                {
                    ChangeUser().UserSelect = userSelectValue;
                }

                break;
            case CssPropertyId.VectorEffect:
                var vectorEffectValue = source.Geometry.VectorEffect;
                if (Geometry.VectorEffect != vectorEffectValue)
                {
                    ChangeGeometry().VectorEffect = vectorEffectValue;
                }

                break;
            case CssPropertyId.VerticalAlign:
                var verticalAlignValue = source.Box.VerticalAlign;
                if (Box.VerticalAlign != verticalAlignValue)
                {
                    ChangeBox().VerticalAlign = verticalAlignValue;
                }

                break;
            case CssPropertyId.ViewTimelineAxis:
                var viewTimelineAxisValue = source.Motion.ViewTimelineAxis;
                if (!CssValue.AreEqual(Motion.ViewTimelineAxis, viewTimelineAxisValue))
                {
                    ChangeMotion().ViewTimelineAxis = viewTimelineAxisValue;
                }

                break;
            case CssPropertyId.ViewTimelineInset:
                var viewTimelineInsetValue = source.Motion.ViewTimelineInset;
                if (!CssValue.AreEqual(Motion.ViewTimelineInset, viewTimelineInsetValue))
                {
                    ChangeMotion().ViewTimelineInset = viewTimelineInsetValue;
                }

                break;
            case CssPropertyId.ViewTimelineName:
                var viewTimelineNameValue = source.Motion.ViewTimelineName;
                if (!CssValue.AreEqual(Motion.ViewTimelineName, viewTimelineNameValue))
                {
                    ChangeMotion().ViewTimelineName = viewTimelineNameValue;
                }

                break;
            case CssPropertyId.ViewTransitionClass:
                var viewTransitionClassValue = source.Motion.ViewTransitionClass;
                if (!CssValue.AreEqual(Motion.ViewTransitionClass, viewTransitionClassValue))
                {
                    ChangeMotion().ViewTransitionClass = viewTransitionClassValue;
                }

                break;
            case CssPropertyId.ViewTransitionGroup:
                var viewTransitionGroupValue = source.Motion.ViewTransitionGroup;
                if (!CssValue.AreEqual(Motion.ViewTransitionGroup, viewTransitionGroupValue))
                {
                    ChangeMotion().ViewTransitionGroup = viewTransitionGroupValue;
                }

                break;
            case CssPropertyId.ViewTransitionName:
                var viewTransitionNameValue = source.Motion.ViewTransitionName;
                if (!CssValue.AreEqual(Motion.ViewTransitionName, viewTransitionNameValue))
                {
                    ChangeMotion().ViewTransitionName = viewTransitionNameValue;
                }

                break;
            case CssPropertyId.ViewTransitionScope:
                var viewTransitionScopeValue = source.Motion.ViewTransitionScope;
                if (Motion.ViewTransitionScope != viewTransitionScopeValue)
                {
                    ChangeMotion().ViewTransitionScope = viewTransitionScopeValue;
                }

                break;
            case CssPropertyId.Visibility:
                var visibilityValue = source.Text.Visibility;
                if (Text.Visibility != visibilityValue)
                {
                    ChangeText().Visibility = visibilityValue;
                }

                break;
            case CssPropertyId.WhiteSpaceCollapse:
                var whiteSpaceCollapseValue = source.Text.WhiteSpaceCollapse;
                if (Text.WhiteSpaceCollapse != whiteSpaceCollapseValue)
                {
                    ChangeText().WhiteSpaceCollapse = whiteSpaceCollapseValue;
                }

                break;
            case CssPropertyId.Widows:
                var widowsValue = source.List.Widows;
                if (List.Widows != widowsValue)
                {
                    ChangeList().Widows = widowsValue;
                }

                break;
            case CssPropertyId.Width:
                var widthValue = source.Box.Width;
                if (Box.Width != widthValue)
                {
                    ChangeBox().Width = widthValue;
                }

                break;
            case CssPropertyId.WillChange:
                var willChangeValue = source.Effect.WillChange;
                if (!CssValue.AreEqual(Effect.WillChange, willChangeValue))
                {
                    ChangeEffect().WillChange = willChangeValue;
                }

                break;
            case CssPropertyId.WindowDrag:
                var windowDragValue = source.User.WindowDrag;
                if (User.WindowDrag != windowDragValue)
                {
                    ChangeUser().WindowDrag = windowDragValue;
                }

                break;
            case CssPropertyId.WordBreak:
                var wordBreakValue = source.Text.WordBreak;
                if (Text.WordBreak != wordBreakValue)
                {
                    ChangeText().WordBreak = wordBreakValue;
                }

                break;
            case CssPropertyId.WordSpacing:
                var wordSpacingValue = source.Font.WordSpacing;
                if (Font.WordSpacing != wordSpacingValue)
                {
                    ChangeFont().WordSpacing = wordSpacingValue;
                }

                break;
            case CssPropertyId.WritingMode:
                var writingModeValue = source.Text.WritingMode;
                if (Text.WritingMode != writingModeValue)
                {
                    ChangeText().WritingMode = writingModeValue;
                }

                break;
            case CssPropertyId.X:
                var xValue = source.Geometry.X;
                if (Geometry.X != xValue)
                {
                    ChangeGeometry().X = xValue;
                }

                break;
            case CssPropertyId.Y:
                var yValue = source.Geometry.Y;
                if (Geometry.Y != yValue)
                {
                    ChangeGeometry().Y = yValue;
                }

                break;
            case CssPropertyId.ZIndex:
                var zIndexValue = source.Box.ZIndex;
                if (Box.ZIndex != zIndexValue)
                {
                    ChangeBox().ZIndex = zIndexValue;
                }

                break;
            case CssPropertyId.Zoom:
                var zoomValue = source.Box.Zoom;
                if (Box.Zoom != zoomValue)
                {
                    ChangeBox().Zoom = zoomValue;
                }

                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(property), property, "The style does not store the property.");
        }
    }
}
