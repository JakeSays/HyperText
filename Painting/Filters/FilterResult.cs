using HyperText.Painting.Geometry;

namespace HyperText.Painting.Filters;

// The result of an element such as "feBlur", which the next elements can use as their input
internal sealed class FilterResult
{
    private readonly PaintFilter? _filter;
    private readonly PaintFilter? _unlimitedFilter;
    private PaintFilter? _convertedFilter;

    // Whether the colors are proportional to the light.
    public bool IsLinear { get; }

    // The area in CSS pixels, or null for the element itself and for functions such as "blur()"
    public PaintRect? Subregion { get; }

    // Whether these are the pixels of the element itself, maybe only with their opacity.
    public bool IsSource { get; }

    // Whether a sender could read colors of the reader from the result, such as that of a visited link. A displacement never
    // uses such a result.
    public bool IsPrivate { get; }

    // The second filter can contain colors that are not valid, which only matters to calculations.
    public FilterResult(
        PaintFilter? filter,
        bool isLinear,
        PaintRect? subregion = null,
        bool isSource = false,
        bool isPrivate = false,
        PaintFilter? unlimitedFilter = null)
    {
        _filter = filter;
        _unlimitedFilter = unlimitedFilter;
        IsLinear = isLinear;
        Subregion = subregion;
        IsSource = isSource;
        IsPrivate = isPrivate;
    }

    // The value null stands for the element itself.
    public PaintFilter? GetFilter(bool isLinear, bool allowsInvalidColors = false)
    {
        if (allowsInvalidColors && _unlimitedFilter is not null)
        {
            return isLinear == IsLinear
                ? _unlimitedFilter
                : new ColorSpaceFilter(_unlimitedFilter, isLinear);
        }

        return isLinear == IsLinear
            ? _filter
            : _convertedFilter ??= new ColorSpaceFilter(_filter, isLinear);
    }
}
