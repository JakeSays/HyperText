using System.Collections.Generic;
using HyperText.Layout.Boxes;

namespace HyperText.Layout.Grids;

// A grid with all of its subgrids, while it looks for the sizes of the tracks. Only the outermost grid can do this, because the items of a
// subgrid also change the sizes of the tracks around it.
internal sealed class GridSizingTree
{
    private readonly Dictionary<LayoutBox, GridSizingNode> _nodes = [];

    // The items of subgrids. A grid around the subgrid has an object of its own for each of them.
    private readonly Dictionary<LayoutBox, ItemInGrid> _subgridItems = [];

    // Whether at least one item lines up with others at its baseline.
    public bool HasBaselines { get; set; }

    // Whether a subgrid has tracks of its own whose size is not known before that of the content.
    public bool HasSubgridWithIndefiniteTracks { get; set; }

    // Whether the width of an item depends on the height of its rows.
    public bool HasBlockSizeDependentItem { get; set; }

    // Whether the baseline of a subgrid is still missing, because the sizes in it were not known.
    public bool HasMissingBaseline { get; set; }

    public GridSizingNode GetNode(GridItem subgrid)
    {
        return _nodes[subgrid.Box];
    }

    // The item as its own grid knows it
    public ItemInGrid GetSubgridItem(GridItem item)
    {
        return _subgridItems[item.Box];
    }

    public void Add(GridSizingNode node)
    {
        _nodes.Add(node.Box, node);
    }

    public void AddSubgridItems(GridSizingNode node)
    {
        foreach (var item in node.Items)
        {
            _subgridItems[item.Box] = new ItemInGrid(item, node.Tracks, node.Box.Style.Direction);
        }
    }
}
