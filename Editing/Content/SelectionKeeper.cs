using HyperText.Dom;
using HyperText.Editing.Commands;
using HyperText.Editing.Formats;

namespace HyperText.Editing.Content;

// Selects the same content again after a command has moved it to other elements.
internal sealed class SelectionKeeper
{
    private readonly EditSession _session;
    private readonly bool _isCollapsed;
    private readonly Place _start;
    private readonly Place _end;

    public SelectionKeeper(EditSession session)
    {
        _session = session;
        _isCollapsed = session.IsCollapsed;
        session.NormalizeSelection();
        _start = FindPlace(session.Start);
        _end = _isCollapsed
            ? _start
            : FindPlace(session.End);
    }

    // The joiner knows which texts became a part of others in the meantime. It is null if nothing
    // was joined.
    public void Restore(NeighborJoiner? joiner = null)
    {
        var start = FindPosition(_start, joiner);
        var end = _isCollapsed
            ? start
            : FindPosition(_end, joiner);
        _session.Select(start, end);
    }

    private Place FindPlace(DomPosition position)
    {
        if (_session.Paragraphs.FindVisible(position) is not { } paragraph)
        {
            return new Place(position.Node, position.Offset, false);
        }

        var index = paragraph.FindIndex(position);
        var place = paragraph.FindPosition(index);
        if (place.Node is Text)
        {
            return new Place(place.Node, place.Offset, false);
        }

        var start = 0;
        foreach (var leaf in paragraph.Leaves)
        {
            var length = Paragraph.GetLength(leaf);
            if (index <= start + length)
            {
                return new Place(leaf, index - start, true);
            }

            start += length;
        }

        return paragraph.Break is { } lineBreak
            ? new Place(lineBreak, 0, true)
            : new Place(paragraph.Block, 0, false);
    }

    private DomPosition FindPosition(Place place, NeighborJoiner? joiner)
    {
        var position = new DomPosition(place.Node, place.Offset);
        if (place.IsBeside)
        {
            position = place.Offset == 0
                ? DomPosition.GetBefore(place.Node)
                : DomPosition.GetAfter(place.Node);
        }
        else if (joiner is not null)
        {
            position = joiner.FindNewPosition(position);
        }

        return _session.Paragraphs.FindVisible(position) is { } paragraph
            ? paragraph.FindPosition(paragraph.FindIndex(position))
            : position;
    }

    // A position in a text, or beside another node
    private readonly struct Place
    {
        public Node Node { get; }

        public int Offset { get; }

        public bool IsBeside { get; }

        public Place(Node node, int offset, bool isBeside)
        {
            Node = node;
            Offset = offset;
            IsBeside = isBeside;
        }
    }
}
