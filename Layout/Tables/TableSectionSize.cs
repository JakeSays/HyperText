using Std.Html.Layout.Boxes;
using Std.Html.Layout.Geometry;
using Std.Html.Layout.Styles;
using Std.Html.Style.Values;

namespace Std.Html.Layout.Tables;

// The height of a section while the table finds out about it.
internal sealed class TableSectionSize
{
    private const float FullPercentage = 100;

    public int StartRow { get; }

    public int RowCount { get; }

    public LayoutUnit BlockSize { get; set; }

    public float? Percentage { get; }

    // Whether the style defines a height.
    public bool IsConstrained { get; }

    // Whether this is neither the header nor the footer.
    public bool IsBody { get; }

    // Whether the section became higher, so its rows have to become higher too.
    public bool HasGrown { get; private set; }

    public TableSectionSize(LayoutTableSection section, int startRow, LayoutUnit blockSize, bool isBody)
    {
        var height = section.Style.LogicalHeight;
        StartRow = startRow;
        RowCount = section.Children.Count;
        BlockSize = blockSize;
        Percentage = height.Kind is StyleLengthKind.Percentage
            ? height.Percentage
            : null;
        IsConstrained = height.IsPixels || Percentage is not null;
        IsBody = isBody;
    }

    public void Grow(LayoutUnit amount)
    {
        BlockSize += amount;
        HasGrown = true;
    }

    // The height for the percentage, but never less than the content needs.
    public LayoutUnit ResolvePercentage(LayoutUnit tableSize)
    {
        var size = LayoutUnit.FromPixels(Percentage!.Value * tableSize.ToSingle() / FullPercentage);
        return LayoutUnit.Max(BlockSize, size);
    }
}
