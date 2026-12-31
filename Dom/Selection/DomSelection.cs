using System.Collections.Immutable;
using HyperText.Dom.Elements;
using HyperText.Dom.Events;
using HyperText.Dom.Forms;

namespace HyperText.Dom.Selection;

/// <summary>
/// The part of a document that the user has selected. The event <c>selectionchange</c> of the
/// document reports each change.
/// </summary>
/// <remarks>
/// The selection consists of at most one live range. The anchor is the end where the user started,
/// and the focus is the end that moves. Both can be inside of shadow trees. The selected text of a
/// form field is separate, and only <see cref="TextFieldElement" /> knows it.
/// </remarks>
public sealed class DomSelection
{
    private readonly Document _document;

    private DomRange? _range;

    // Whether other code can have the range. Otherwise, its updates end together with the
    // selection.
    private bool _isRangeShared;

    // The two ends if they are in different trees, which a single range cannot express. Each of
    // these is a single place.
    private DomRange? _separateStart;
    private DomRange? _separateEnd;

    private bool _isBackward;
    private bool _isEventQueued;

    /// <summary>Where the selection started, or null if there is none.</summary>
    public DomPosition? Anchor => _isBackward
        ? End
        : Start;

    /// <summary>
    /// The end that moves when the user extends the selection, or null if there is none.
    /// </summary>
    public DomPosition? Focus => _isBackward
        ? Start
        : End;

    /// <summary>Whether nothing is selected, or only a place.</summary>
    public bool IsCollapsed => Start == End;

    /// <summary>The number of ranges, which is 0 or 1.</summary>
    public int RangeCount => CurrentRange is null
        ? 0
        : 1;

    /// <summary>What is selected.</summary>
    public SelectionKind Kind
    {
        get
        {
            if (CurrentRange is null)
            {
                return SelectionKind.None;
            }

            return IsCollapsed
                ? SelectionKind.Caret
                : SelectionKind.Range;
        }
    }

    /// <summary>Whether the focus is after the anchor or before it.</summary>
    public SelectionDirection Direction
    {
        get
        {
            if (CurrentRange is null)
            {
                return SelectionDirection.None;
            }

            return _isBackward
                ? SelectionDirection.Backward
                : SelectionDirection.Forward;
        }
    }

    // A range that code moved to another document does not count anymore.
    private DomRange? CurrentRange => _range is not null && IsInDocument(_range.Start.Node)
        ? _range
        : null;

    private DomPosition? Start => _separateStart?.Start ?? CurrentRange?.Start;

    private DomPosition? End => _separateEnd?.End ?? CurrentRange?.End;

    internal DomSelection(Document document)
    {
        _document = document;
    }

    /// <summary>
    /// Returns the range itself. Moving its ends changes the selection. If the ends of the
    /// selection are in different trees, the range only contains the place of the later one.
    /// </summary>
    /// <param name="index">The number of the range, which can only be 0.</param>
    /// <returns>The live range.</returns>
    /// <exception cref="DomException">Nothing is selected, or the number is not 0.</exception>
    public DomRange GetRangeAt(int index)
    {
        if (index != 0 || CurrentRange is not { } range)
        {
            throw new DomException(DomErrorKind.IndexSize, $"The selection does not have a range with the number {index}.");
        }

        _isRangeShared = true;
        return range;
    }

    /// <summary>
    /// Selects a range. If something is selected already, or if the range is in another tree,
    /// nothing happens.
    /// </summary>
    /// <param name="range">
    /// The range, which becomes a part of the selection. Moving its ends changes the selection.
    /// </param>
    public void AddRange(DomRange range)
    {
        if (range.Start.Node.GetRoot() == _document && CurrentRange is null)
        {
            SetRange(range, false);
            _isRangeShared = true;
        }
    }

    /// <summary>Ends the selection of a range.</summary>
    /// <param name="range">The range that is selected.</param>
    /// <exception cref="DomException">The range is not selected.</exception>
    public void RemoveRange(DomRange range)
    {
        if (range != CurrentRange)
        {
            throw new DomException(DomErrorKind.NotFound, "The range is not selected.");
        }

        RemoveAllRanges();
    }

    /// <summary>Ends the selection.</summary>
    public void RemoveAllRanges()
    {
        if (_range is not null)
        {
            SetRange(null, false);
        }
    }

    /// <summary>Does the same as <see cref="RemoveAllRanges" />.</summary>
    public void Empty()
    {
        RemoveAllRanges();
    }

    /// <summary>
    /// Returns the selected range with its ends inside of shadow trees, as far as the caller knows
    /// these.
    /// </summary>
    /// <param name="options">The known shadow trees, or null for none.</param>
    /// <returns>One range that does not follow changes, or nothing.</returns>
    public ImmutableArray<StaticDomRange> GetComposedRanges(GetComposedRangesOptions? options = null)
    {
        if (Start is not { } start || End is not { } end)
        {
            return [];
        }

        var knownRoots = options?.ShadowRoots ?? [];
        while (start.Node.GetRoot() is ShadowRoot { Host: { } host } root && !IsKnown(root, knownRoots) && host.Parent is not null)
        {
            start = DomPosition.GetBefore(host);
        }

        while (end.Node.GetRoot() is ShadowRoot { Host: { } host } root && !IsKnown(root, knownRoots) && host.Parent is not null)
        {
            end = DomPosition.GetAfter(host);
        }

        return [new StaticDomRange(start, end)];
    }

    /// <summary>
    /// Moves the cursor to a place, so that nothing is selected. Null removes the cursor.
    /// </summary>
    /// <param name="node">
    /// The node that contains the place, or null. For a node of another document, nothing happens.
    /// </param>
    /// <param name="offset">The number of characters or children before the place.</param>
    /// <exception cref="DomException">
    /// The node is a doctype, or the offset is outside of the node.
    /// </exception>
    public void Collapse(Node? node, int offset = 0)
    {
        if (node is null)
        {
            RemoveAllRanges();
            return;
        }

        var position = DomPosition.Create(node, offset);
        if (IsInDocument(node))
        {
            SetEnds(position, position);
        }
    }

    /// <summary>Does the same as <see cref="Collapse" />.</summary>
    /// <param name="node">
    /// The node that contains the place, or null. For a node of another document, nothing happens.
    /// </param>
    /// <param name="offset">The number of characters or children before the place.</param>
    /// <exception cref="DomException">
    /// The node is a doctype, or the offset is outside of the node.
    /// </exception>
    public void SetPosition(Node? node, int offset = 0)
    {
        Collapse(node, offset);
    }

    /// <summary>
    /// Moves the cursor to the start of the selection, so that nothing is selected.
    /// </summary>
    /// <exception cref="DomException">The selection is missing.</exception>
    public void CollapseToStart()
    {
        var start = Start ?? throw CreateEmptyException();
        SetEnds(start, start);
    }

    /// <summary>
    /// Moves the cursor to the end of the selection, so that nothing is selected.
    /// </summary>
    /// <exception cref="DomException">The selection is missing.</exception>
    public void CollapseToEnd()
    {
        var end = End ?? throw CreateEmptyException();
        SetEnds(end, end);
    }

    /// <summary>Moves the focus and keeps the anchor.</summary>
    /// <param name="node">
    /// The node that contains the new place. For a node of another document, nothing happens.
    /// </param>
    /// <param name="offset">The number of characters or children before the place.</param>
    /// <exception cref="DomException">
    /// The selection is missing, or the place does not exist.
    /// </exception>
    public void Extend(Node node, int offset = 0)
    {
        if (!IsInDocument(node))
        {
            return;
        }

        var anchor = Anchor ?? throw CreateEmptyException();
        SetEnds(anchor, DomPosition.Create(node, offset));
    }

    /// <summary>Selects everything between two places.</summary>
    /// <param name="anchorNode">The node that contains the anchor.</param>
    /// <param name="anchorOffset">The number of characters or children before the anchor.</param>
    /// <param name="focusNode">
    /// The node that contains the focus, which can be before the anchor.
    /// </param>
    /// <param name="focusOffset">The number of characters or children before the focus.</param>
    /// <exception cref="DomException">One of the places does not exist.</exception>
    public void SetBaseAndExtent(Node anchorNode, int anchorOffset, Node focusNode, int focusOffset)
    {
        var anchor = DomPosition.Create(anchorNode, anchorOffset);
        var focus = DomPosition.Create(focusNode, focusOffset);
        if (IsInDocument(anchorNode) && IsInDocument(focusNode))
        {
            SetEnds(anchor, focus);
        }
    }

    /// <summary>Selects the content of a node.</summary>
    /// <param name="node">The node. For a node of another document, nothing happens.</param>
    /// <exception cref="DomException">The node is a doctype.</exception>
    public void SelectAllChildren(Node node)
    {
        var start = DomPosition.Create(node, 0);
        if (IsInDocument(node))
        {
            // Characters are not children.
            var count = node is ContainerNode
                ? node.GetLength()
                : 0;
            SetEnds(start, new DomPosition(node, count));
        }
    }

    /// <summary>
    /// Deletes the selected part of the document. If this is empty, nothing happens.
    /// </summary>
    public void DeleteFromDocument()
    {
        CurrentRange?.DeleteContents();
    }

    /// <summary>Checks whether a node is selected.</summary>
    /// <param name="node">The node.</param>
    /// <param name="allowsPartialContainment">
    /// Whether it is enough that a part of the node is selected.
    /// </param>
    /// <returns>True if the node is selected.</returns>
    public bool ContainsNode(Node node, bool allowsPartialContainment = false)
    {
        if (CurrentRange is not { } range || node.GetRoot() != range.Start.Node.GetRoot())
        {
            return false;
        }

        var first = new DomPosition(node, 0);
        var last = new DomPosition(node, node.GetLength());
        return allowsPartialContainment
            ? range.Start.CompareTo(last) <= 0 && range.End.CompareTo(first) >= 0
            : range.Start.CompareTo(first) <= 0 && range.End.CompareTo(last) >= 0;
    }

    /// <summary>Returns the selected text, as it is in the tree.</summary>
    /// <returns>
    /// The text, which includes hidden parts such as the content of a style sheet.
    /// </returns>
    public override string ToString()
    {
        return CurrentRange?.ToString() ?? "";
    }

    // The range calls this when its ends move, also because the tree changed.
    internal void QueueEvent()
    {
        if (!_isEventQueued)
        {
            _isEventQueued = true;
            _document.Microtasks.Enqueue(ReportChange);
        }
    }

    private static DomException CreateEmptyException()
    {
        return new DomException(DomErrorKind.InvalidState, "Nothing is selected, and the cursor is missing.");
    }

    // An outer shadow tree is known as well if one inside of it is.
    private static bool IsKnown(ShadowRoot root, ImmutableArray<ShadowRoot> knownRoots)
    {
        foreach (var known in knownRoots)
        {
            if (root.ContainsWithShadows(known))
            {
                return true;
            }
        }

        return false;
    }

    // Compares two places that can be in different trees of the same document.
    private static bool IsBefore(DomPosition first, DomPosition second)
    {
        var firstTrees = GetPositionsInTrees(first);
        var secondTrees = GetPositionsInTrees(second);
        var index = 0;
        while (index + 1 < firstTrees.Count
            && index + 1 < secondTrees.Count
            && firstTrees[index + 1].Node.GetRoot() == secondTrees[index + 1].Node.GetRoot())
        {
            index++;
        }

        // For a place inside of a shadow tree, the host has a position next to it in the outer
        // tree. If the other place is directly there, it is outside of the host.
        var result = firstTrees[index].CompareTo(secondTrees[index]);
        return result < 0 || (result == 0 && firstTrees.Count == index + 1 && secondTrees.Count > index + 1);
    }

    // The place itself, and in front of it the places of the hosts around it, beginning in the
    // document.
    private static ImmutableList<DomPosition> GetPositionsInTrees(DomPosition position)
    {
        var positions = ImmutableList.Create(position);
        while (position.Node.GetRoot() is ShadowRoot { Host.Parent: not null } root)
        {
            position = DomPosition.GetBefore(root.Host);
            positions = positions.Insert(0, position);
        }

        return positions;
    }

    private bool IsInDocument(Node node)
    {
        return node.GetRootWithHosts() == _document;
    }

    private void SetEnds(DomPosition anchor, DomPosition focus)
    {
        var isBackward = focus != anchor && IsBefore(focus, anchor);
        var start = isBackward
            ? focus
            : anchor;
        var end = isBackward
            ? anchor
            : focus;
        if (start.Node.GetRoot() == end.Node.GetRoot())
        {
            SetRange(new DomRange(start, end), isBackward);
            return;
        }

        SetRange(new DomRange(end, end), isBackward);
        _separateStart = new DomRange(start, start);
        _separateEnd = new DomRange(end, end);
        _separateStart.Selection = this;
        _separateEnd.Selection = this;
    }

    private void SetRange(DomRange? range, bool isBackward)
    {
        if (_range is not null)
        {
            _range.Selection = null;
            if (!_isRangeShared)
            {
                _range.Dispose();
            }
        }

        _separateStart?.Dispose();
        _separateEnd?.Dispose();
        _separateStart = null;
        _separateEnd = null;
        _isRangeShared = false;
        _range = range;
        _isBackward = isBackward;
        if (range is not null)
        {
            range.Selection = this;
        }

        QueueEvent();
    }

    private void ReportChange()
    {
        _isEventQueued = false;
        _document.DispatchTrustedEvent(new Event("selectionchange"));
    }
}
