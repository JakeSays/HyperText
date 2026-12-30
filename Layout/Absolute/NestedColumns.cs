using System.Collections.Generic;
using HyperText.Layout.Boxes;

namespace HyperText.Layout.Absolute;

// The columns of an element that is on a page itself, or in a column of another element.
internal sealed class NestedColumns
{
    // The box around the content of all columns
    public LayoutBlock Content { get; }

    // The places of the columns in the content of the pages
    public List<BoxPlace> Places { get; } = [];

    // The fragment of the element that contains the last column
    public BoxPlace LastParent { get; private set; }

    public NestedColumns(LayoutBlock content)
    {
        Content = content;
    }

    public void Add(BoxPlace parent, BoxPlace column)
    {
        LastParent = parent;
        Places.Add(column);
    }
}
