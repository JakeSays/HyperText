// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Globalization;
using Std.Html.Css;
using Std.Html.Layout.Constraints;
using Std.Html.Layout.Floats;
using Std.Html.Layout.Geometry;
using Std.Html.Layout.Styles;
using Std.Html.Layout.Text;
using Std.Html.Style;

namespace Std.Html.Layout.Inline;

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

    // The part with the space at the end of the line, and its glyphs without that space
    private LinePart? _trailingSpacePart;
    private ShapedText? _shapeWithoutSpace;

    // The width of the line so far
    private LayoutUnit _position;
    private LayoutUnit _availableWidth;
    private LayoutUnit _appliedIndent;

    // The style of the element at the current place, and what follows from it
    private ComputedStyle _style;
    private LetterSpacing _letterSpacing;
    private bool _wraps;

    // Whether a word can be cut if it is too long for the line, and whether this already is necessary.
    private bool _canBreakWords;
    private bool _breaksWords;

    private bool _isFirstLine;
    private bool _hasForcedBreak;
    private bool _isAfterForcedBreak;

    // Whether the last line is visible although it is empty, because of a list marker.
    private bool _needsVisibleLastLine;

    // The number of the part that has a hyphen at the moment
    private int? _hyphenatedPart;
    private bool _hasHyphens;
    private int _leadingFloatIndex;

    // The style of the innermost element at the start of the line
    private readonly ComputedStyle _startStyle;

    private InlineItem CurrentItem => _items[_current.Item];

    private bool IsAtEnd => _current.Item >= _items.Count;

    // The text fits if it is not wider than this. The tolerance is for rounding errors.
    private LayoutUnit AvailableWidthToFit => _availableWidth.AddPart();

    private LayoutUnit RemainingWidth => AvailableWidthToFit - _position;

    private bool Fits => _position <= AvailableWidthToFit;

    private bool IsMeasuring => _space.AvailableSize.Inline.IsIndefinite;

    public ExclusionSpace ExclusionSpace { get; private set; }

    public bool IsFinished => IsAtEnd;

    // The largest useful widths of the boxes in the lines, by the number of the item. This is a second result of the minimum size.
    public LayoutUnit[]? MaximumSizes { get; set; }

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
        _content = content;
        _items = content.Items;
        _mode = mode;
        _space = space;
        _opportunity = opportunity;
        _leadingFloats = leadingFloats;
        ExclusionSpace = exclusionSpace;
        _text = mode is not LineBreakMode.Content
            ? content.TextForMeasuring
            : content.Text;
        _finder = new LineBreakFinder(_text);
        _isFirstLine = start is not { IsPastFirstLine: true } && content.Block.CanContainFirstLine;
        _style = content.Block.Style;
        _line = new LineInfo(content, _style, default, _isFirstLine);
        UpdateAvailableWidth();
        if (start is not null)
        {
            _current = start.Position;
            _finder.Start = _current.Text;
            _hasForcedBreak = start.IsAfterForcedBreak;
            _isAfterForcedBreak = start.IsAfterForcedBreak;
            _style = start.Style;
        }

        _startStyle = _style;
        ApplyStyle(_style);
    }

    public LineInfo NextLine()
    {
        PrepareLine();
        BreakLine();
        if (_hyphenatedPart is { } index)
        {
            _line.Parts[index].IsHyphenated = true;
        }

        RemoveTrailingSpace();
        SplitTrailingSpaces();
        var isVisible = CreatesLine
            || (_needsVisibleLastLine && _line.IsLastLine)
            || _mode is not LineBreakMode.Content;
        if (!isVisible)
        {
            _line.HasHeightIfEmpty = _content.Block.HasLineIfEmpty;
            _line.IsEmpty = !_line.HasHeightIfEmpty;
        }

        _line.EndItem = _current.Item;
        _line.HasTrailingSpaces = _trailingSpace is TrailingSpaceState.Preserved;
        _line.AvailableWidth = _availableWidth;
        _line.Width = _position;
        _line.Offset = new FlowOffset(_opportunity.Left, _opportunity.BlockOffset);
        if (_mode is LineBreakMode.Content)
        {
            // The alignment does not depend on the next line, but the end of the text does.
            var isPastFirstLine = !_isFirstLine || !_line.IsEmpty;
            _line.Next = IsAtEnd
                ? null
                : new LineContinuation(_current, _style, _hasForcedBreak, isPastFirstLine);
            _line.UpdateTextAlign();
        }

        return _line;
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
        return kind is not InlineItemKind.Atomic and not InlineItemKind.Absolute and not InlineItemKind.ListMarker;
    }

    private char GetCharacter(int index)
    {
        return index < _text.Length
            ? _text[index]
            : '\0';
    }

    private void UpdateAvailableWidth()
    {
        _availableWidth = LayoutUnit.Min(_opportunity.AvailableSize.ClampNegativeToZero(), LayoutUnit.NearlyMaximum);
    }

    private void PrepareLine()
    {
        if (!_current.IsStart)
        {
            _isAfterForcedBreak = _hasForcedBreak;
            _hasForcedBreak = false;
            if (_line.Parts.Count > 0)
            {
                _isFirstLine = false;
            }
        }

        var style = _content.Block.Style;
        _line = new LineInfo(_content, style, _current, _isFirstLine)
        {
            IsRightToLeft = FindDirection(),
        };
        var indent = TextIndent.Create(style.Text.TextIndent);
        if (indent.AppliesTo(_isFirstLine, _isAfterForcedBreak))
        {
            var percentageBase = indent.Length.HasPercentage && _mode is LineBreakMode.Content
                ? _space.AvailableSize.Inline
                : LayoutUnit.Zero;
            _line.TextIndent = indent.Length.ToLayoutUnit(percentageBase);
        }

        _breaksWords = false;
        ApplyStyle(_style);
        _hyphenatedPart = null;
        _hasHyphens = false;
        _appliedIndent = _line.TextIndent;
        _position = _appliedIndent;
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
        return BidiAlgorithm.IsFirstLetterRightToLeft(_text, start, end < 0 ? _text.Length : end);
    }

    private void BreakLine()
    {
        _state = _mode is LineBreakMode.MinimumSize
            ? LineState.Overflow
            : LineState.Continue;
        _trailingSpace = TrailingSpaceState.Leading;
        _trailingSpacePart = null;
        while (_state is not LineState.Done)
        {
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
                HandleAtomic(item);
                break;
            case InlineItemKind.BlockInInline:
                HandleBlockInInline(item);
                break;
            case InlineItemKind.OpenTag:
                HandleOpenTag(item);
                break;
            case InlineItemKind.CloseTag:
                HandleCloseTag(item);
                break;
            case InlineItemKind.Float:
                HandleFloat(item);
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

    // An opportunity for a line break before an empty item moves behind it.
    private void HandleEmptyText(InlineItem item)
    {
        var part = AddItem(item, _current.Text);
        if (_line.Parts.Count >= 2 && _line.Parts[^2].CanBreakAfter)
        {
            _line.Parts[^2].CanBreakAfter = false;
            part.CanBreakAfter = true;
        }

        MoveAfter(item);
    }

    private void MoveAfter(InlineItem item)
    {
        _current = new InlinePosition(_current.Item + 1, item.End);
    }

    private void MoveAfter(LinePart part)
    {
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
        _wraps = style.WrapsLines;
        if (!_wraps)
        {
            return;
        }

        var text = style.Text;
        if (text.LineBreak is CssValueKeyword.Anywhere)
        {
            _finder.SetLanguage(style.Language, LineBreakStrictness.Default);
            _finder.Mode = WordBreakMode.BreakCharacter;
            _canBreakWords = false;
        }
        else
        {
            _finder.SetLanguage(style.Language, FindStrictness(text.LineBreak));
            _finder.Mode = FindBreakMode(style);
        }

        _finder.IgnoresSoftHyphens = text.Hyphens is CssValueKeyword.None;
        _finder.BreaksAfterEverySpace = style.BreaksSpaces;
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
            case CssValueKeyword.AutoPhrase:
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
