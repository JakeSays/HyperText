using System.Collections.Generic;
using System.Collections.Immutable;
using HyperText.Layout.Balancing;
using HyperText.Layout.Columns;
using HyperText.Layout.Fragmentation;
using HyperText.Layout.Fragments;

namespace HyperText.Layout.Inline;

// What the lines of a block share while the block is laid out.
internal sealed class LineLayoutContext
{
    // Where the block continues after a break: first the boxes that hang over from the page before,
    // and then the text
    private readonly ImmutableArray<BreakToken> _tokens;
    private readonly bool _isFinished;
    private int _nextToken;
    private LineBoxStack? _boxes;
    private int _boxesItem;
    private LineBalancer? _balancer;
    private bool _hasSearchedBalancer;

    // The way to the next element with "column-span: all", if it is in the block
    public SpannerPath? SpannerPath { get; }

    // Where the current line starts, or null for the first one.
    public LineContinuation? Start { get; private set; }

    // Where the line after the current one starts. The layout of a line can happen several times
    // until its position is final.
    public LineContinuation? Next { get; set; }

    // The boxes in the current line that continue on the next page while the text goes on, or null
    // if there are none
    public List<LineContinuation>? ParallelTokens { get; private set; }

    // Whether all lines are on earlier pages.
    public bool IsFinished => _isFinished;

    public LineLayoutContext(BlockBreakToken? token, SpannerPath? spannerPath)
    {
        SpannerPath = spannerPath;
        _tokens = token?.ChildTokens ?? [];
        _isFinished = token is { HasSeenAllChildren: true } && _tokens.IsEmpty;
        if (_tokens.Length > 0)
        {
            Start = (LineContinuation)_tokens[0];
            _nextToken = 1;
        }
    }

    // The object that decides where the lines end, or null if the block has the usual lines
    public LineBalancer? GetBalancer(InlineContent content)
    {
        if (!_hasSearchedBalancer)
        {
            _balancer = LineBalancer.Create(content);
            _hasSearchedBalancer = true;
        }

        return _balancer;
    }

    // Goes on to the next line. Returns false if the current line is the last one.
    public bool MoveToNextLine()
    {
        Start = Next;
        Next = null;
        if (Start is not null)
        {
            _nextToken = _tokens.Length;
            return true;
        }

        if (_nextToken >= _tokens.Length)
        {
            return false;
        }

        Start = (LineContinuation)_tokens[_nextToken];
        _nextToken++;
        return true;
    }

    public void AddParallelToken(LineContinuation token)
    {
        ParallelTokens ??= [];
        ParallelTokens.Add(token);
    }

    public void ClearParallelTokens()
    {
        ParallelTokens?.Clear();
    }

    // The current line is one that already exists. The line after it has to find the open elements
    // itself.
    public void UseLine(LineFragment line)
    {
        ClearParallelTokens();
        Next = line.Next;
        _boxes = null;
    }

    // The elements that are still open at the start of the current line, or null if the line before
    // did not end there.
    public LineBoxStack? RemoveBoxes()
    {
        var boxes = Start is not null && _boxesItem == Start.Position.Item
            ? _boxes
            : null;
        _boxes = null;
        return boxes;
    }

    // Keeps the elements that are open at the end of a line.
    public void KeepBoxes(LineBoxStack boxes, int nextItem)
    {
        _boxes = boxes;
        _boxesItem = nextItem;
    }
}
