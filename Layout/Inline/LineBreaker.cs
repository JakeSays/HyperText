// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Globalization;
using HyperText.Css;
using HyperText.Layout.Columns;
using HyperText.Layout.Constraints;
using HyperText.Layout.Floats;
using HyperText.Layout.Fragmentation;
using HyperText.Layout.Geometry;
using HyperText.Layout.Hyphenation;
using HyperText.Layout.Ruby;
using HyperText.Layout.Styles;
using HyperText.Layout.Text;
using HyperText.Style;

namespace HyperText.Layout.Inline;

// Fills lines with the content of a block, one after the other.
internal sealed partial class LineBreaker
{
    private const char SoftHyphen = '\u00AD';
    private const char ZeroWidthSpace = '\u200B';
    private const char EndOfEmbedding = '\u202C';
    private const char EndOfIsolate = '\u2069';

    private readonly InlineContent _content;
    private readonly List<InlineItem> _items;
    private readonly string _text;
    private readonly LineBreakMode _mode;
    private readonly ConstraintSpace _space;
    private readonly LeadingFloats _leadingFloats;
    private readonly LineBreakFinder _finder;
    private LineOpportunity _opportunity;
    private LineInfo _line;
    private InlinePosition _current;
    private LineState _state;
    private TrailingSpaceState _trailingSpace;

    // The part with the space at the end of the line, and its glyphs before that space
    private LinePart? _trailingSpacePart;
    private ShapedText? _shapeWithoutSpace;

    // The width of the line so far
    private LayoutUnit _position;
    private LayoutUnit _availableWidth;
    private LayoutUnit _appliedIndent;

    // The sizes of the edges that the open elements repeat at the start and at the end of the line.
    // As in Chrome, only those at the start have an effect on where the line ends.
    private LayoutUnit _clonedStartSize;
    private LayoutUnit _clonedEndSize;

    // The style of the element at the current place, and what follows from it
    private ComputedStyle _style;
    private LetterSpacing _letterSpacing;
    private Hyphenator? _hyphenator;
    private bool _wraps;

    // Whether a word can be cut if it is too long for the line, and whether this already is
    // necessary.
    private bool _canBreakWords;
    private bool _breaksWords;

    // Whether the line can also end within a phrase, because all other ends are too far away.
    private bool _ignoresPhrases;

    private bool _isFirstLine;
    private bool _hasForcedBreak;
    private bool _isAfterForcedBreak;

    // Whether the last line is visible although it is empty, because of a list marker.
    private bool _needsVisibleLastLine;

    // The number of the part that has a hyphen at the moment
    private int? _hyphenatedPart;
    private bool _hasHyphens;
    private int _leadingFloatIndex;

    // The object that breaks the line around this one, or null. Base texts and annotations of ruby
    // columns are lines within a line.
    private readonly LineBreaker? _parent;

    // The same for the outermost line. In that case, this is the object itself.
    private readonly LineBreaker _root;

    // The number of the first item after the content
    private readonly int _endItem;

    // Whether the line does not have a limit, so that it never ends early.
    private readonly bool _isUnlimited;

    // Whether spaces at the end of the line stay there, because text of the outer line follows.
    private readonly bool _keepsTrailingSpace;
    private readonly TrailingSpaceState _startSpace = TrailingSpaceState.Leading;

    // The distance from the start of the outer line, for tabs
    private readonly LayoutUnit _tabOffset;

    // The ruby column that continues at the start of the line, or null
    private RubyContinuation? _ruby;

    // Whether an annotation can hang over text that is not in the line yet.
    private bool _mayHaveEndOverhang;

    // Where the line starts, or null for the first one
    private readonly LineContinuation? _start;

    // Where the block in the line continues on the next page, or null if the next line is after it
    private BlockBreakToken? _blockToken;

    // The style of the innermost element at the start of the line
    private readonly ComputedStyle _startStyle;

    // The item whose text is being divided, and the function that shapes a part of it again
    private InlineItem? _brokenItem;
    private Func<int, int, LineEdges, ShapedText>? _reshape;

    private InlineItem CurrentItem => _items[_current.Item];

    private bool IsAtEnd => _current.Item >= _endItem;

    // The text fits if it is not wider than this. The tolerance is for rounding errors.
    private LayoutUnit AvailableWidthToFit => _availableWidth.AddPart();

    private LayoutUnit RemainingWidth => AvailableWidthToFit - _position;

    private bool Fits => _position <= AvailableWidthToFit || (_parent is not null && !_wraps);

    private bool IsMeasuring => _space.AvailableSize.Inline.IsIndefinite;

    public ExclusionSpace ExclusionSpace { get; private set; }

    public bool IsFinished => IsAtEnd;

    // The content that the lines come from. The first line can have one with other styles.
    public InlineContent Content => _content;

    // The largest useful widths of the boxes in the lines, by the number of the item. This is a
    // second result of the minimum size.
    public LayoutUnit[]? MaximumSizes { get; set; }

    // The way to the next element with "column-span: all", if it is in the block
    public SpannerPath? SpannerPath { get; set; }

    public bool DependsOnBlockConstraints { get; private set; }

    public LineBreaker(
        InlineContent content,
        LineBreakMode mode,
        ConstraintSpace space,
        LineOpportunity opportunity,
        LeadingFloats leadingFloats,
        LineContinuation? start,
        ExclusionSpace exclusionSpace)
    {
        _isFirstLine = start is not { IsPastFirstLine: true } && content.Block.CanContainFirstLine;
        if (_isFirstLine && content.FirstLine is { } firstLine)
        {
            content = firstLine;
        }

        _content = content;
        _items = content.Items;
        _endItem = _items.Count;
        _root = this;
        _mode = mode;
        _space = space;
        _opportunity = opportunity;
        _leadingFloats = leadingFloats;
        ExclusionSpace = exclusionSpace;
        _text = mode is not LineBreakMode.Content
            ? content.TextForMeasuring
            : content.Text;
        _finder = new LineBreakFinder(_text);
        _style = content.Style;
        _line = new LineInfo(content, default, _isFirstLine);
        UpdateAvailableWidth();
        _start = start;
        if (start is not null)
        {
            _current = content.FindPosition(start.Position);
            _finder.Start = _current.Text;
            _hasForcedBreak = start.IsAfterForcedBreak;
            _isAfterForcedBreak = start.IsAfterForcedBreak;
            _style = content.FindStyle(_current.Item, start.Style);
            _ruby = start.Ruby?.MoveTo(content.FindPosition(start.Ruby.AnnotationPosition));
        }

        _startStyle = _style;
        ApplyStyle(_style);
    }

    // Prepares a line within another one, from the given position up to an item. If the limit is
    // null, it contains everything between them.
    private LineBreaker(
        LineBreaker parent,
        InlinePosition start,
        int endItem,
        LineBreakMode mode,
        LayoutUnit? limit,
        TrailingSpaceState startSpace,
        bool keepsTrailingSpace)
    {
        _parent = parent;
        _root = parent._root;
        _current = start;
        _endItem = endItem;
        _mode = mode;
        _isUnlimited = limit is null;
        _startSpace = startSpace;
        _keepsTrailingSpace = keepsTrailingSpace;
        _tabOffset = parent._position + parent._tabOffset;
        _isFirstLine = parent._isFirstLine;
        _hasForcedBreak = parent._hasForcedBreak;
        _isAfterForcedBreak = parent._isAfterForcedBreak;
        _content = parent._content;
        _items = parent._items;
        _space = parent._space;
        _opportunity = new LineOpportunity(limit ?? LayoutUnit.Maximum);
        _leadingFloats = LeadingFloats.None;
        ExclusionSpace = ExclusionSpace.Empty;
        _text = mode is not LineBreakMode.Content
            ? _content.TextForMeasuring
            : _content.Text;
        _finder = new LineBreakFinder(_text);
        _style = _content.Style;
        _startStyle = _style;
        _line = new LineInfo(_content, default, _isFirstLine);
        UpdateAvailableWidth();
        ApplyStyle(_style);
    }

    public LineInfo NextLine()
    {
        PrepareLine();
        if (_start is { IsInParallelFlow: true, BlockToken: { } token })
        {
            ContinueBox(token);
            return _line;
        }

        BreakLine();
        if (_hyphenatedPart is { } index)
        {
            _line.Parts[index].IsHyphenated = true;
        }

        if (!_keepsTrailingSpace)
        {
            RemoveTrailingSpace();
            SplitTrailingSpaces();
        }

        var isVisible = CreatesLine
            || (_needsVisibleLastLine && _line.IsLastLine)
            || _mode is not LineBreakMode.Content;
        if (!isVisible)
        {
            _line.HasHeightIfEmpty = _content.Block.HasLineIfEmpty;
            _line.IsEmpty = !_line.HasHeightIfEmpty;
        }

        _line.EndItem = _current.Item;
        _line.HasTrailingSpaces = !_keepsTrailingSpace && _trailingSpace is TrailingSpaceState.Preserved;
        if (_widthLimit is not null)
        {
            _end = null;
            _widthLimit = null;
            UpdateAvailableWidth();
        }

        _line.AvailableWidth = _availableWidth;
        _line.Width = _position + _clonedEndSize;
        _line.Offset = new FlowOffset(_opportunity.Left, _opportunity.BlockOffset);
        if (_line.Parts is [.., { RubyColumn: { } column }])
        {
            _ruby = column.End;
        }

        if (_mode is LineBreakMode.Content)
        {
            // The alignment does not depend on the next line, but the end of the text does.
            _line.Next = CreateContinuation();
            _line.UpdateTextAlign();
        }

        return _line;
    }

    private LineContinuation? CreateContinuation()
    {
        if (IsAtEnd)
        {
            return null;
        }

        // The positions of an inner line are for this object, and not for the next line of the
        // block.
        var isPastFirstLine = !_isFirstLine || !_line.IsEmpty;
        return _parent is null
            ? _content.CreateContinuation(_current, _style, _hasForcedBreak, isPastFirstLine, _blockToken, _ruby)
            : new LineContinuation(_current, _style, _hasForcedBreak, isPastFirstLine);
    }

    private bool CreatesLine => _line.Parts.Count > 0 && _line.Parts[^1].CreatesLine;

    private bool HasWaitingFloats => _line.Parts.Count > 0 && _line.Parts[^1].HasWaitingFloats;

    private bool CanBreakAfterLastPart => _line.Parts.Count > 0 && _line.Parts[^1].CanBreakAfter;

    private static bool IsSpace(char character)
    {
        return character is ' ' or '\t';
    }

    // The other spaces of Unicode. They hang over the end of the line, but never collapse.
    private static bool IsOtherSpace(char character)
    {
        return character > '\u00FF'
            && character != '\u202F'
            && CharUnicodeInfo.GetUnicodeCategory(character) is UnicodeCategory.SpaceSeparator;
    }

    // These items can be at the end of a line that is already full.
    private static bool CanTrail(InlineItemKind kind)
    {
        return kind is not InlineItemKind.Atomic
            and not InlineItemKind.Absolute
            and not InlineItemKind.InitialLetter
            and not InlineItemKind.ListMarker
            and not InlineItemKind.OpenRubyColumn;
    }

    private char GetCharacter(int index)
    {
        return index < _text.Length
            ? _text[index]
            : '\0';
    }

    private void UpdateAvailableWidth()
    {
        var width = LayoutUnit.Max(_widthLimit ?? _opportunity.AvailableSize.ClampNegativeToZero(), _clonedStartSize);
        _availableWidth = LayoutUnit.Min(width, LayoutUnit.NearlyMaximum);
    }

    private void PrepareLine()
    {
        if (!_current.IsStart && _parent is null)
        {
            _isAfterForcedBreak = _hasForcedBreak;
            _hasForcedBreak = false;
            if (_line.Parts.Count > 0)
            {
                _isFirstLine = false;
            }
        }

        _line = new LineInfo(_content, _current, _isFirstLine)
        {
            IsRightToLeft = FindDirection(),
        };
        var indent = TextIndent.Create(_content.Style.Text.TextIndent);
        if (_parent is null && indent.AppliesTo(_isFirstLine, _isAfterForcedBreak))
        {
            var percentageBase = indent.Length.HasPercentage && _mode is LineBreakMode.Content
                ? _space.AvailableSize.Inline
                : LayoutUnit.Zero;
            _line.TextIndent = indent.Length.ToLayoutUnit(percentageBase);
        }

        _breaksWords = false;
        _ignoresPhrases = false;
        AllowsBalancing = true;
        ApplyStyle(_style);

        // As in Chrome, the style of an element that continues from the line before does not have
        // an influence on this.
        AllowsScores = _start is not null || !_style.BreaksSpaces;
        _hyphenatedPart = null;
        _hasHyphens = false;
        _appliedIndent = _line.TextIndent;
        _position = _appliedIndent;
        if (_content.HasClonedEdges && _parent is null)
        {
            AddClonedEdges();
        }
    }

    // With "unicode-bidi: plaintext", each paragraph has the direction of its first letter.
    private bool FindDirection()
    {
        if (!_content.HasPlainTextDirection)
        {
            return _content.IsRightToLeft;
        }

        var start = _current.Text;
        if (!_isAfterForcedBreak)
        {
            if (start == 0)
            {
                return _content.IsRightToLeft;
            }

            start = _text.LastIndexOf('\n', start - 1) + 1;
        }

        var end = _text.IndexOf('\n', start);
        if (end < 0)
        {
            end = _text.Length;
        }

        return BidiAlgorithm.IsFirstLetterRightToLeft(_text, start, end);
    }

    private void BreakLine()
    {
        _state = _mode is LineBreakMode.MinimumSize
            ? LineState.Overflow
            : LineState.Continue;
        _trailingSpace = _startSpace;
        _trailingSpacePart = null;
        while (_state is not LineState.Done)
        {
            if (_ruby is not null)
            {
                HandleRuby();
                HandleOverflowIfNecessary();
                continue;
            }

            if (IsAtEnd)
            {
                if (HandleOverflowIfNecessary() && !IsAtEnd)
                {
                    continue;
                }

                RemoveHyphen();
                _line.IsLastLine = true;
                return;
            }

            if (_end is { } end && _current.IsAtOrAfter(end.Next))
            {
                return;
            }

            if (_state is LineState.Overflow && CanBreakAfterLastPart)
            {
                _state = LineState.Trailing;
            }

            var item = CurrentItem;
            if (_state is LineState.Trailing && !CanTrail(item.Kind))
            {
                return;
            }

            HandleItem(item);
        }
    }

    private void HandleItem(InlineItem item)
    {
        switch (item.Kind)
        {
            case InlineItemKind.Text:
                if (item.Length > 0)
                {
                    HandleText(item, item.Shape!);
                }
                else
                {
                    HandleEmptyText(item);
                }

                break;
            case InlineItemKind.Control:
                HandleControl(item);
                break;
            case InlineItemKind.Atomic:
            case InlineItemKind.InitialLetter:
                HandleAtomic(item);
                break;
            case InlineItemKind.BlockInInline:
                HandleBlockInInline(item, _start?.BlockToken);
                break;
            case InlineItemKind.OpenTag:
                HandleOpenTag(item);
                break;
            case InlineItemKind.CloseTag:
                HandleCloseTag(item);
                break;
            case InlineItemKind.Float:
                HandleFloat(item, null);
                break;
            case InlineItemKind.Absolute:
                HandleAbsolute(item);
                break;
            case InlineItemKind.ListMarker:
                AddItem(item);
                _needsVisibleLastLine = true;
                MoveAfter(item);
                break;
            case InlineItemKind.BidiControl:
                HandleBidiControl(item);
                break;
            case InlineItemKind.OpenRubyColumn:
                HandleOpenRubyColumn(item);
                break;
            case InlineItemKind.CloseRubyColumn:
            case InlineItemKind.RubyPlaceholder:
                AddItem(item);
                MoveAfter(item);
                break;
            default:
                throw new InvalidOperationException($"The kind {item.Kind} is not defined.");
        }
    }

    private LinePart AddItem(InlineItem item)
    {
        return AddItem(item, item.End);
    }

    private LinePart AddItem(InlineItem item, int end)
    {
        var part = new LinePart(item, _current.Text, end, _canBreakWords, CreatesLine, HasWaitingFloats);
        _line.Parts.Add(part);
        return part;
    }

    private void HandleEmptyText(InlineItem item)
    {
        AddEmptyItem(item);
        MoveAfter(item);
    }

    // An opportunity for a line break before an empty item moves behind it.
    private LinePart AddEmptyItem(InlineItem item)
    {
        var part = AddItem(item, _current.Text);
        if (_line.Parts.Count >= 2 && _line.Parts[^2].CanBreakAfter)
        {
            _line.Parts[^2].CanBreakAfter = false;
            part.CanBreakAfter = true;
        }

        return part;
    }

    private void MoveAfter(InlineItem item)
    {
        _current = new InlinePosition(_current.Item + 1, item.End);
    }

    private void MoveAfter(LinePart part)
    {
        if (part.RubyColumn is { } column)
        {
            _current = column.End is null
                ? column.Annotation.EndPosition
                : column.BaseLine.EndPosition;
            _ruby = column.End;
            return;
        }

        _current = part.End == part.Item.End
            ? new InlinePosition(part.Item.Index + 1, part.End)
            : part.EndPosition;
    }

    private void SetStyle(ComputedStyle style)
    {
        if (_style != style)
        {
            ApplyStyle(style);
        }
    }

    private void ApplyStyle(ComputedStyle style)
    {
        _style = style;
        _letterSpacing = LetterSpacing.Create(style);
        // Punctuation belongs to a large first letter, and stays in the same line even if it
        // consists of several words.
        _wraps = !_isUnlimited && style.WrapsLines && _content.Block is { IsInitialLetter: false, IsCombinedText: false };
        if (_wraps)
        {
            ApplyStyle(style, _finder);
            _hyphenator = _finder.IgnoresSoftHyphens
                ? null
                : Hyphenator.Create(style);
            AllowsScores &= !style.BreaksSpaces;
        }
    }

    private void ApplyStyle(ComputedStyle style, LineBreakFinder finder)
    {
        var text = style.Text;
        var keepsPhrases = text.LineBreak is not CssValueKeyword.Anywhere && text.WordBreak is CssValueKeyword.AutoPhrase && !_ignoresPhrases;
        if (text.LineBreak is CssValueKeyword.Anywhere)
        {
            finder.SetLanguage(style.Language, LineBreakStrictness.Default);
            finder.Mode = WordBreakMode.BreakCharacter;
            _canBreakWords = false;
        }
        else
        {
            finder.SetLanguage(style.Language, FindStrictness(text.LineBreak));
            finder.Mode = FindBreakMode(style);
        }

        // As in Chrome, phrases never break at hyphens, whatever their language is.
        finder.IgnoresSoftHyphens = keepsPhrases || text.Hyphens is CssValueKeyword.None;
        finder.BreaksAfterEverySpace = style.BreaksSpaces;
    }

    // Whether a line can end between two texts that are not a part of the same block.
    private bool IsBreakable(string before, string after)
    {
        var finder = new LineBreakFinder(before + after);
        ApplyStyle(_style, finder);
        return finder.IsBreakable(before.Length);
    }

    private static LineBreakStrictness FindStrictness(CssValueKeyword lineBreak)
    {
        return lineBreak switch
        {
            CssValueKeyword.Auto => LineBreakStrictness.Default,
            CssValueKeyword.AfterWhiteSpace => LineBreakStrictness.Default,
            CssValueKeyword.Loose => LineBreakStrictness.Loose,
            CssValueKeyword.Normal => LineBreakStrictness.Normal,
            CssValueKeyword.Strict => LineBreakStrictness.Strict,
            _ => throw new ArgumentOutOfRangeException(nameof(lineBreak), lineBreak, "The strictness is not defined."),
        };
    }

    // Also finds out whether long words can be cut.
    private WordBreakMode FindBreakMode(ComputedStyle style)
    {
        var mode = WordBreakMode.Normal;
        _canBreakWords = false;
        switch (style.Text.WordBreak)
        {
            case CssValueKeyword.Normal:
                break;
            case CssValueKeyword.AutoPhrase:
                mode = _ignoresPhrases
                    ? WordBreakMode.Normal
                    : WordBreakMode.Phrase;
                break;
            case CssValueKeyword.BreakAll:
                mode = WordBreakMode.BreakAll;
                break;
            case CssValueKeyword.BreakWord:
                _canBreakWords = true;
                break;
            case CssValueKeyword.KeepAll:
                mode = WordBreakMode.KeepAll;
                break;
            default:
                throw new InvalidOperationException("The value of the property \"word-break\" is not defined.");
        }

        // The word "break-word" does not make the smallest useful width smaller, unlike "anywhere".
        _canBreakWords |= style.Text.OverflowWrap is CssValueKeyword.Anywhere
            || (style.Text.OverflowWrap is CssValueKeyword.BreakWord && _mode is LineBreakMode.Content);
        if (!_canBreakWords)
        {
            return mode;
        }

        _breaksWords |= _mode is LineBreakMode.MinimumSize;
        return _breaksWords
            ? WordBreakMode.BreakCharacter
            : mode;
    }
}
