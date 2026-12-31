using System;
using HyperText.Css;
using HyperText.Css.Conditions;
using HyperText.Css.Properties;
using HyperText.Css.Values;
using HyperText.Style.Anchors;
using HyperText.Style.Environment;

namespace HyperText.Style.Containers;

// Tests the size and the state of a container.
internal sealed class ContainerEvaluator : FeatureEvaluator
{
    private readonly ContainerSize _size;
    private readonly CssWritingDirection _direction;

    private float? InlineSize => _direction.IsHorizontal
        ? _size.Width
        : _size.Height;

    private float? BlockSize => _direction.IsHorizontal
        ? _size.Height
        : _size.Width;

    // The size is in pixels of the screen, and so are the lengths of the context.
    public ContainerEvaluator(ContainerSize size, CssWritingDirection direction, CssValueContext context)
        : base(context)
    {
        _size = size;
        _direction = direction;
    }

    protected override bool? IsPresent(CssMediaFeature feature)
    {
        switch (feature)
        {
            case CssMediaFeature.Width:
                return _size.Width > 0;
            case CssMediaFeature.Height:
                return _size.Height > 0;
            case CssMediaFeature.InlineSize:
                return InlineSize > 0;
            case CssMediaFeature.BlockSize:
                return BlockSize > 0;
            case CssMediaFeature.AspectRatio:
            case CssMediaFeature.Orientation:
                return _size is { Width: not null, Height: not null }
                    ? true
                    : null;
            case CssMediaFeature.Scrollable:
                return _size.Scrolling.ScrollableSides is not ContainerSides.None;
            case CssMediaFeature.Scrolled:
                return _size.Scrolling.ScrolledSides is not ContainerSides.None;
            case CssMediaFeature.Stuck:
                return _size.Scrolling.StuckSides is not ContainerSides.None;
            case CssMediaFeature.Snapped:
                return _size.Scrolling.IsSnappedHorizontally || _size.Scrolling.IsSnappedVertically;
            case CssMediaFeature.Fallback:
                return _size.Position is not null;
            default:
                throw new ArgumentOutOfRangeException(nameof(feature), feature, "The feature is not one of a container.");
        }
    }

    protected override bool? Compare(CssMediaFeature feature, CssValue value, CssFeatureOperator comparison)
    {
        switch (feature)
        {
            case CssMediaFeature.Width:
                return CompareLength(_size.Width, value, comparison);
            case CssMediaFeature.Height:
                return CompareLength(_size.Height, value, comparison);
            case CssMediaFeature.InlineSize:
                return CompareLength(InlineSize, value, comparison);
            case CssMediaFeature.BlockSize:
                return CompareLength(BlockSize, value, comparison);
            case CssMediaFeature.AspectRatio:
                return _size is { Width: { } ratioWidth, Height: { } ratioHeight }
                    ? CompareRatio(ratioWidth, ratioHeight, value, comparison)
                    : null;
            case CssMediaFeature.Orientation:
                if (_size is not { Width: { } width, Height: { } height })
                {
                    return null;
                }

                var orientation = width > height
                    ? CssValueKeyword.Landscape
                    : CssValueKeyword.Portrait;
                return HasKeyword(value, orientation);
            case CssMediaFeature.Scrollable:
                return Includes(_size.Scrolling.ScrollableSides, value);
            case CssMediaFeature.Scrolled:
                return Includes(_size.Scrolling.ScrolledSides, value);
            case CssMediaFeature.Stuck:
                return Includes(_size.Scrolling.StuckSides, value);
            case CssMediaFeature.Snapped:
                return IsSnapped(value);
            case CssMediaFeature.Fallback:
                return HasKeyword(value, CssValueKeyword.None)
                    ? _size.Position is null
                    : _size.Position?.Matches(PositionFallback.Create(value, null), _size.PositionDirection, _direction) is true;
            default:
                throw new ArgumentOutOfRangeException(nameof(feature), feature, "The feature is not one of a container.");
        }
    }

    private static bool HasKeyword(CssValue value, CssValueKeyword keyword)
    {
        return value is CssKeywordValue word && word.Keyword == keyword;
    }

    private bool? CompareLength(float? actual, CssValue value, CssFeatureOperator comparison)
    {
        return actual is { } length
            ? CompareLength((double)length, value, comparison)
            : null;
    }

    private bool IsSnapped(CssValue value)
    {
        var isHorizontal = _size.Scrolling.IsSnappedHorizontally;
        var isVertical = _size.Scrolling.IsSnappedVertically;
        var keyword = (value as CssKeywordValue)?.Keyword;
        switch (keyword)
        {
            case CssValueKeyword.X:
                return isHorizontal;
            case CssValueKeyword.Y:
                return isVertical;
            case CssValueKeyword.Block:
                return _direction.IsHorizontal
                    ? isVertical
                    : isHorizontal;
            case CssValueKeyword.Inline:
                return _direction.IsHorizontal
                    ? isHorizontal
                    : isVertical;
            case CssValueKeyword.Both:
                return isHorizontal && isVertical;
            case CssValueKeyword.None:
                return !isHorizontal && !isVertical;
            default:
                throw new ArgumentException($"The feature \"snapped\" cannot have the value {keyword}.", nameof(value));
        }
    }

    // Whether a set contains the side that the value describes, or one of several sides. The word
    // "none" stands for an empty set.
    private bool Includes(ContainerSides sides, CssValue value)
    {
        var expectedSides = FindSides((value as CssKeywordValue)?.Keyword);
        return expectedSides is ContainerSides.None
            ? sides is ContainerSides.None
            : (sides & expectedSides) != 0;
    }

    private ContainerSides FindSides(CssValueKeyword? keyword)
    {
        const ContainerSides Vertical = ContainerSides.Top | ContainerSides.Bottom;
        const ContainerSides Horizontal = ContainerSides.Left | ContainerSides.Right;
        return keyword switch
        {
            CssValueKeyword.None => ContainerSides.None,
            CssValueKeyword.Top => ContainerSides.Top,
            CssValueKeyword.Right => ContainerSides.Right,
            CssValueKeyword.Bottom => ContainerSides.Bottom,
            CssValueKeyword.Left => ContainerSides.Left,
            CssValueKeyword.X => Horizontal,
            CssValueKeyword.Y => Vertical,
            CssValueKeyword.Block => _direction.IsHorizontal
                ? Vertical
                : Horizontal,
            CssValueKeyword.Inline => _direction.IsHorizontal
                ? Horizontal
                : Vertical,
            CssValueKeyword.BlockStart => FindSide(CssLogicalSide.BlockStart),
            CssValueKeyword.BlockEnd => FindSide(CssLogicalSide.BlockEnd),
            CssValueKeyword.InlineStart => FindSide(CssLogicalSide.InlineStart),
            CssValueKeyword.InlineEnd => FindSide(CssLogicalSide.InlineEnd),
            _ => throw new ArgumentOutOfRangeException(nameof(keyword), keyword, "The word does not describe a side."),
        };
    }

    private ContainerSides FindSide(CssLogicalSide side)
    {
        var physicalSide = _direction.Resolve(side);
        return physicalSide switch
        {
            CssLogicalSide.Top => ContainerSides.Top,
            CssLogicalSide.Right => ContainerSides.Right,
            CssLogicalSide.Bottom => ContainerSides.Bottom,
            CssLogicalSide.Left => ContainerSides.Left,
            _ => throw new ArgumentOutOfRangeException(nameof(side), side, "The side is not defined."),
        };
    }
}
