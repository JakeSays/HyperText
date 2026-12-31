using System;
using System.Text;
using HyperText.Dom.Selection;

namespace HyperText.Dom;

/// <summary>A live range: when the tree changes, its ends move along with the content.</summary>
/// <remarks>
/// Every change of a document has to update its ranges. Dispose a range as soon as it is no longer
/// needed.
/// </remarks>
public sealed partial class DomRange : AbstractDomRange, IDisposable
{
    private Document? _document;
    private DomPosition _start;
    private DomPosition _end;

    /// <summary>Where the range starts.</summary>
    public override DomPosition Start => _start;

    /// <summary>Where the range ends.</summary>
    public override DomPosition End => _end;

    /// <summary>The closest node that contains both ends.</summary>
    public Node CommonAncestor => Node.FindCommonAncestor(_start.Node, _end.Node)!;

    // The selection that this range is a part of, or null.
    internal DomSelection? Selection { get; set; }

    /// <summary>Creates a range at the start of a document.</summary>
    /// <param name="document">The document.</param>
    public DomRange(Document document)
        : this(new DomPosition(document, 0), new DomPosition(document, 0))
    {
    }

    internal DomRange(DomPosition start, DomPosition end)
    {
        _start = start;
        _end = end;
        _document = start.Node.Document;
        _document.Ranges.Add(this);
    }

    /// <summary>Ends the updates of the range. Its ends stay where they are.</summary>
    public void Dispose()
    {
        _document?.Ranges.Remove(this);
        _document = null;
    }

    /// <summary>
    /// Moves the start. If the end is earlier or in another tree, it moves to the same place.
    /// </summary>
    /// <param name="node">The node that contains the place.</param>
    /// <param name="offset">The number of characters or children before the place.</param>
    /// <exception cref="DomException">
    /// The node is a doctype, or the offset is outside of the node.
    /// </exception>
    public void SetStart(Node node, int offset)
    {
        var position = DomPosition.Create(node, offset);
        SetStart(position);
    }

    /// <summary>
    /// Moves the end. If the start is later or in another tree, it moves to the same place.
    /// </summary>
    /// <param name="node">The node that contains the place.</param>
    /// <param name="offset">The number of characters or children before the place.</param>
    /// <exception cref="DomException">
    /// The node is a doctype, or the offset is outside of the node.
    /// </exception>
    public void SetEnd(Node node, int offset)
    {
        var position = DomPosition.Create(node, offset);
        SetEnd(position);
    }

    /// <summary>Moves the start to the place before a node.</summary>
    /// <param name="node">The node, which needs a parent.</param>
    /// <exception cref="DomException">The node is not inside of another one.</exception>
    public void SetStartBefore(Node node)
    {
        SetStart(DomPosition.GetBefore(node));
    }

    /// <summary>Moves the start to the place after a node.</summary>
    /// <param name="node">The node, which needs a parent.</param>
    /// <exception cref="DomException">The node is not inside of another one.</exception>
    public void SetStartAfter(Node node)
    {
        SetStart(DomPosition.GetAfter(node));
    }

    /// <summary>Moves the end to the place before a node.</summary>
    /// <param name="node">The node, which needs a parent.</param>
    /// <exception cref="DomException">The node is not inside of another one.</exception>
    public void SetEndBefore(Node node)
    {
        SetEnd(DomPosition.GetBefore(node));
    }

    /// <summary>Moves the end to the place after a node.</summary>
    /// <param name="node">The node, which needs a parent.</param>
    /// <exception cref="DomException">The node is not inside of another one.</exception>
    public void SetEndAfter(Node node)
    {
        SetEnd(DomPosition.GetAfter(node));
    }

    /// <summary>Moves one end to the place of the other.</summary>
    /// <param name="isToStart">True to move the end, and false to move the start.</param>
    public void Collapse(bool isToStart = false)
    {
        var position = isToStart
            ? _start
            : _end;
        SetEnds(position, position);
    }

    /// <summary>Puts the ends directly around a node.</summary>
    /// <param name="node">The node, which needs a parent.</param>
    /// <exception cref="DomException">The node is not inside of another one.</exception>
    public void SelectNode(Node node)
    {
        var start = DomPosition.GetBefore(node);
        SetEndsInAnyDocument(start, new DomPosition(start.Node, start.Offset + 1));
    }

    /// <summary>Puts the ends directly around the content of a node.</summary>
    /// <param name="node">The node.</param>
    /// <exception cref="DomException">The node is a doctype.</exception>
    public void SelectContents(Node node)
    {
        var start = DomPosition.Create(node, 0);
        SetEndsInAnyDocument(start, new DomPosition(node, node.GetLength()));
    }

    /// <summary>Creates another live range with the same ends.</summary>
    /// <returns>The copy.</returns>
    public DomRange Clone()
    {
        return new DomRange(_start, _end);
    }

    /// <summary>Compares one end of this range with one end of another.</summary>
    /// <param name="comparison">Which ends to compare.</param>
    /// <param name="other">The other range.</param>
    /// <returns>
    /// A negative number if the end of this range is earlier, zero if both are equal, and otherwise
    /// a positive number.
    /// </returns>
    /// <exception cref="DomException">The ranges are in different trees.</exception>
    public int CompareEnds(RangeComparison comparison, DomRange other)
    {
        return comparison switch
        {
            RangeComparison.StartToStart => _start.CompareTo(other._start),
            RangeComparison.StartToEnd => _end.CompareTo(other._start),
            RangeComparison.EndToEnd => _end.CompareTo(other._end),
            RangeComparison.EndToStart => _start.CompareTo(other._end),
            _ => throw new DomException(DomErrorKind.NotSupported, "The kind of comparison is not defined."),
        };
    }

    /// <summary>Finds out where a place is.</summary>
    /// <param name="node">The node that contains the place.</param>
    /// <param name="offset">The number of characters or children before the place.</param>
    /// <returns>
    /// -1 if the place is before the range, 0 if it is inside or at one of its ends, and 1 if it is
    /// after the range.
    /// </returns>
    /// <exception cref="DomException">
    /// The place is in another tree, or it does not exist.
    /// </exception>
    public int ComparePosition(Node node, int offset)
    {
        if (node.GetRoot() != _start.Node.GetRoot())
        {
            throw new DomException(DomErrorKind.WrongDocument, "The node is in another tree.");
        }

        var position = DomPosition.Create(node, offset);
        if (position.CompareTo(_start) < 0)
        {
            return -1;
        }

        return position.CompareTo(_end) > 0
            ? 1
            : 0;
    }

    /// <summary>Checks whether a place is inside of the range or at one of its ends.</summary>
    /// <param name="node">The node that contains the place.</param>
    /// <param name="offset">The number of characters or children before the place.</param>
    /// <returns>True if the place is inside. False also if it is in another tree.</returns>
    /// <exception cref="DomException">The place does not exist.</exception>
    public bool ContainsPosition(Node node, int offset)
    {
        return node.GetRoot() == _start.Node.GetRoot() && ComparePosition(node, offset) == 0;
    }

    /// <summary>Checks whether any part of a node is inside of the range.</summary>
    /// <param name="node">The node.</param>
    /// <returns>True if the range contains the node or a part of it.</returns>
    public bool Intersects(Node node)
    {
        if (node.GetRoot() != _start.Node.GetRoot())
        {
            return false;
        }

        if (node.Parent is not { } parent)
        {
            return true;
        }

        var index = node.GetIndex();
        return new DomPosition(parent, index).CompareTo(_end) < 0
            && new DomPosition(parent, index + 1).CompareTo(_start) > 0;
    }

    /// <summary>Returns the text inside of the range, as it is in the tree.</summary>
    /// <returns>
    /// The text, which includes hidden parts such as the content of a style sheet.
    /// </returns>
    public override string ToString()
    {
        if (_start.Node == _end.Node && _start.Node is Text single)
        {
            return single.Data[_start.Offset.._end.Offset];
        }

        var text = new StringBuilder();
        if (_start.Node is Text first)
        {
            text.Append(first.Data.AsSpan(_start.Offset));
        }

        var node = GetFirstNodeInside();
        var end = GetFirstNodeAfter();
        while (node is not null && node != end)
        {
            if (node is Text inner && node != _end.Node)
            {
                text.Append(inner.Data);
            }

            node = node.GetNext(node.Document);
        }

        if (_end.Node is Text last)
        {
            text.Append(last.Data.AsSpan(0, _end.Offset));
        }

        return text.ToString();
    }

    // Both positions are in the document of the range.
    internal void SetEnds(DomPosition start, DomPosition end)
    {
        var isChanged = start != _start || end != _end;
        _start = start;
        _end = end;
        if (isChanged)
        {
            Selection?.QueueEvent();
        }
    }

    private void SetStart(DomPosition start)
    {
        var isEndLater = start.Node.GetRoot() == _end.Node.GetRoot() && start.CompareTo(_end) <= 0;
        var end = isEndLater
            ? _end
            : start;
        SetEndsInAnyDocument(start, end);
    }

    private void SetEnd(DomPosition end)
    {
        var isStartEarlier = end.Node.GetRoot() == _start.Node.GetRoot() && _start.CompareTo(end) <= 0;
        var start = isStartEarlier
            ? _start
            : end;
        SetEndsInAnyDocument(start, end);
    }

    // Call this after the nodes at the ends moved to another document. A disposed range does not
    // get one again.
    internal void FollowDocument()
    {
        if (_document is not null && _document != _start.Node.Document)
        {
            _document.Ranges.Remove(this);
            _document = _start.Node.Document;
            _document.Ranges.Add(this);
        }
    }

    private void SetEndsInAnyDocument(DomPosition start, DomPosition end)
    {
        SetEnds(start, end);
        FollowDocument();
    }

    // The first node in document order that starts at or after the start. Its ancestors can start
    // earlier.
    private Node? GetFirstNodeInside()
    {
        return GetNodeAt(_start);
    }

    private Node? GetFirstNodeAfter()
    {
        return GetNodeAt(_end);
    }

    private static Node? GetNodeAt(DomPosition position)
    {
        var child = position.Node is ContainerNode container
            ? container.GetChild(position.Offset)
            : null;
        return child ?? position.Node.GetNextSkippingChildren(position.Node.GetRoot());
    }
}
