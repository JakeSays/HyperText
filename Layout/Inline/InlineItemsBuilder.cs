// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Text;
using HyperText.Css;
using HyperText.Css.Values;
using HyperText.Layout.Boxes;
using HyperText.Layout.Constraints;
using HyperText.Layout.Positions;
using HyperText.Layout.Styles;
using HyperText.Layout.Text;
using HyperText.Style;

namespace HyperText.Layout.Inline;

// Collects the inline content of a block in one text, and removes the spaces that the style
// collapses.
internal sealed class InlineItemsBuilder
{
    // Stands for a box in the text.
    public const char ObjectReplacement = '\uFFFC';
    public const char ZeroWidthSpace = '\u200B';

    private const char ZeroWidthNonJoiner = '\u200C';
    private const char LeftToRightEmbedding = '\u202A';
    private const char RightToLeftEmbedding = '\u202B';
    private const char EndOfEmbedding = '\u202C';
    private const char LeftToRightOverride = '\u202D';
    private const char RightToLeftOverride = '\u202E';
    private const char LeftToRightIsolate = '\u2066';
    private const char RightToLeftIsolate = '\u2067';
    private const char FirstStrongIsolate = '\u2068';
    private const char EndOfIsolate = '\u2069';

    // The first character that can be from right to left
    private const char FirstRightToLeft = '\u0590';

    private readonly StringBuilder _text = new();
    private readonly List<InlineItem> _items = [];
    private readonly List<BidiContext> _bidiContexts = [];
    private readonly List<OpenBox> _openBoxes = [];
    private readonly LayoutTree _tree;
    private readonly TextMapBuilder? _map;

    // Whether all characters share the place of a single one, so that they stay in one line.
    private bool _isCombinedText;

    // The number of ruby elements and annotations around the current place
    private int _rubyDepth;

    // The last character before the current content, for "text-transform: capitalize"
    private Rune _previousCharacter = TextTransformer.Space;

    public List<InlineItem> Items => _items;

    public string Text => _text.ToString();

    // Whether nothing but floating and absolute boxes is in the block. Then, the block does not
    // have lines.
    public bool IsBlockLevel { get; private set; } = true;

    public bool HasFloats { get; private set; }

    public bool HasInitialLetter { get; private set; }

    // Whether the order of the characters on the screen can differ from that in the text.
    public bool NeedsBidi { get; private set; }

    // Whether each paragraph finds its direction from its text.
    public bool HasPlainTextDirection { get; private set; }

    // Whether an element has its edges in each of its lines.
    public bool HasClonedEdges { get; private set; }

    // Whether ruby annotations or emphasis marks need room above or below the lines.
    public bool HasAnnotations { get; private set; }

    // Whether the content has ruby elements, even if they lack annotations.
    public bool HasRuby { get; private set; }

    // Whether a line break in the text only results in a space, as in ruby text. See
    // https://drafts.csswg.org/css-ruby/#anon-gen-unbreak.
    private bool IgnoresLineBreaks => _isCombinedText || _rubyDepth > 0;

    // The map also collects where the characters come from. The layout does not need this.
    public InlineItemsBuilder(LayoutTree tree, TextMapBuilder? map = null)
    {
        _tree = tree;
        _map = map;
    }

    public void Add(LayoutBlock block)
    {
        _isCombinedText = block.IsCombinedText;
        EnterBlock(block);
        foreach (var child in block.Children)
        {
            Add(child, block);
        }

        Exit(null);
        RemoveTrailingSpaceIfExists();
    }

    private static bool IsCollapsible(char character)
    {
        return character is ' ' or '\n' or '\t' or '\r';
    }

    private static bool IsControl(char character)
    {
        return character is '\n' or '\t' or '\r' or '\f' or ZeroWidthNonJoiner;
    }

    // Finds the end of the spaces. The result is true if a line break is among them.
    private static bool SkipSpaces(ReadOnlySpan<char> text, ref int index)
    {
        var hasNewline = false;
        while (index < text.Length && IsCollapsible(text[index]))
        {
            hasNewline |= text[index] == '\n';
            index++;
        }

        return hasNewline;
    }

    private void Add(LayoutNode node, LayoutNode parent)
    {
        switch (node)
        {
            case LayoutText text:
                AddText(text);
                break;
            case { IsFloating: true }:
                AddOpaque(InlineItemKind.Float, node);
                HasFloats = true;
                break;
            case { IsAbsolute: true }:
                AddOpaque(InlineItemKind.Absolute, node);
                break;
            case LayoutListMarker:
                AddOpaque(InlineItemKind.ListMarker, node);
                break;
            case LayoutBlock { IsBlockInInline: true }:
                AddBlockInInline(node, parent);
                break;
            case LayoutBlock { IsInitialLetter: true }:
                AddOpaque(InlineItemKind.InitialLetter, node, ObjectReplacement);
                HasInitialLetter = true;
                break;
            case LayoutBox:
                AddAtomic(node);
                break;
            case LayoutInline inline:
                EnterInline(inline);
                foreach (var child in inline.Children)
                {
                    Add(child, inline);
                }

                ExitInline(inline);
                break;
            default:
                throw new InvalidOperationException("The kind of the content is not defined.");
        }

        if (node is not LayoutInline)
        {
            _previousCharacter = TextTransformer.FindLastCharacter(node) ?? _previousCharacter;
        }
    }

    private void AddText(LayoutText node)
    {
        if (node.Kind is LayoutTextKind.BreakOpportunity)
        {
            if (_isCombinedText)
            {
                AddPlainText([ZeroWidthSpace], node, InlineItemKind.Text);
            }
            else
            {
                AddBreakOpportunity(node);
            }

            return;
        }

        var transformedText = TextTransformer.Transform(node, _previousCharacter);
        var text = transformedText.AsSpan();
        if (text.IsEmpty)
        {
            AddEmptyText(node);
            return;
        }

        RestoreTrailingSpaceIfRemoved();
        _map?.Enter(node, TextTransformer.FindOrigins(node, transformedText));
        var start = _items.Count;
        var chunkStart = 0;
        foreach (var nextStart in node.ChunkStarts)
        {
            if (nextStart > chunkStart)
            {
                AddText(text[chunkStart..nextStart], node);
            }

            // Each chunk of an SVG text finds the order of its characters alone.
            LeaveBidiContexts(node);
            EnterBidiContexts(node);
            chunkStart = nextStart;
        }

        if (chunkStart < text.Length)
        {
            AddText(text[chunkStart..], node);
        }

        if (node.IsSymbolMarker)
        {
            _items[start].TextKind = InlineTextKind.SymbolMarker;
        }
    }

    private void AddText(ReadOnlySpan<char> text, LayoutText node)
    {
        if (node.Style.PreservesSpaces)
        {
            AddPreserved(text, node);
        }
        else if (node.Style.PreservesBreaks && !IgnoresLineBreaks)
        {
            AddWithBreaks(text, node);
        }
        else
        {
            AddCollapsed(text, node);
        }
    }

    private void AddCollapsed(ReadOnlySpan<char> text, LayoutText node)
    {
        var style = node.Style;
        var endCollapse = SpaceCollapse.NotCollapsible;
        var hasNewline = false;
        var index = 0;
        var start = _text.Length;
        if (IsCollapsible(text[0]))
        {
            hasNewline = SkipSpaces(text, ref index);
            if (hasNewline && text.Length == 1 && node.Kind is LayoutTextKind.LineBreak)
            {
                AddForcedBreak(node, true);
                return;
            }

            var insertsSpace = false;
            if (FindLastCollapsing() is { } last)
            {
                if (last.EndCollapse is SpaceCollapse.NotCollapsible)
                {
                    insertsSpace = true;
                }
                else if ((hasNewline || last.IsEndCollapsibleNewline)
                    && last.Kind is InlineItemKind.Text
                    && RemovesNewline(last.End - 1, text[index..]))
                {
                    RemoveTrailingSpace(last);
                    hasNewline = false;
                }
                else if (!last.Style.WrapsLines && style.WrapsLines)
                {
                    // The space of the text before does not allow a line break, but this one does.
                    if (last.Kind is not InlineItemKind.Control || _text[last.Start] != '\n')
                    {
                        AddGeneratedBreak(node);
                    }
                }
            }

            if (hasNewline && RemovesNewline(_text.Length, text[index..]))
            {
                insertsSpace = false;
                hasNewline = false;
            }

            start = _text.Length;
            AddSpaces(insertsSpace, index);
            if (index == text.Length)
            {
                endCollapse = SpaceCollapse.Collapsible;
            }
        }
        else
        {
            if (FindLastCollapsing() is { EndCollapse: SpaceCollapse.Collapsible, IsEndCollapsibleNewline: true } last
                && RemovesNewline(last.End - 1, text))
            {
                RemoveTrailingSpace(last);
            }

            start = _text.Length;
        }

        while (index < text.Length)
        {
            var wordStart = index;
            while (index < text.Length && !IsCollapsible(text[index]))
            {
                index++;
            }

            _text.Append(text[wordStart..index]);
            _map?.AddKept(index - wordStart);
            endCollapse = SpaceCollapse.NotCollapsible;
            if (index == text.Length)
            {
                break;
            }

            var spaceStart = index;
            hasNewline = SkipSpaces(text, ref index);
            if (hasNewline && RemovesNewline(_text.Length, text[index..]))
            {
                AddSpaces(false, index - spaceStart);
                hasNewline = false;
            }
            else
            {
                AddSpaces(true, index - spaceStart);
                endCollapse = SpaceCollapse.Collapsible;
            }
        }

        if (_text.Length == start)
        {
            AddEmptyText(node);
            return;
        }

        var item = AddItem(InlineItemKind.Text, start, node);
        item.EndCollapse = endCollapse;
        item.IsEndCollapsibleNewline = hasNewline && endCollapse is SpaceCollapse.Collapsible;
        IsBlockLevel = false;
    }

    // Several spaces of the document become a single one, or disappear.
    private void AddSpaces(bool keepsOne, int count)
    {
        if (!keepsOne)
        {
            _map?.AddCollapsed(count);
            return;
        }

        _text.Append(' ');
        _map?.AddKept(1);
        _map?.AddCollapsed(count - 1);
    }

    // Keeps the line breaks, but collapses all other spaces.
    private void AddWithBreaks(ReadOnlySpan<char> text, LayoutText node)
    {
        while (!text.IsEmpty)
        {
            if (text[0] == '\n')
            {
                AddForcedBreak(node, true);
                text = text[1..];
                continue;
            }

            var end = text.IndexOf('\n');
            if (end < 0)
            {
                end = text.Length;
            }

            AddCollapsed(text[..end], node);
            text = text[end..];
        }
    }

    // Keeps all spaces.
    private void AddPreserved(ReadOnlySpan<char> text, LayoutText node)
    {
        var start = 0;
        AddLeadingSpaces(text, node, ref start);
        while (start < text.Length)
        {
            var end = start;
            while (end < text.Length && !IsControl(text[end]))
            {
                end++;
            }

            if (end > start)
            {
                AddPlainText(text[start..end], node, InlineItemKind.Text);
                start = end;
                continue;
            }

            switch (text[start])
            {
                case '\n':
                    AddForcedBreak(node, false);
                    start++;
                    AddLeadingSpaces(text, node, ref start);
                    break;
                case '\t':
                    end = start + 1;
                    while (end < text.Length && text[end] == '\t')
                    {
                        end++;
                    }

                    AddPlainText(text[start..end], node, InlineItemKind.Control).TextKind = InlineTextKind.FlowControl;
                    start = end;
                    break;
                case ZeroWidthNonJoiner:
                    // This character belongs to the text around it.
                    end = start + 1;
                    while (end < text.Length && !IsControl(text[end]))
                    {
                        end++;
                    }

                    AddPlainText(text[start..end], node, InlineItemKind.Text);
                    start = end;
                    break;
                default:
                    AddPlainText(text.Slice(start, 1), node, InlineItemKind.Control).TextKind = InlineTextKind.FlowControl;
                    start++;
                    break;
            }
        }
    }

    // A line can end after spaces at its start, which the rules for line breaks do not allow.
    private void AddLeadingSpaces(ReadOnlySpan<char> text, LayoutText node, ref int start)
    {
        if (!node.Style.WrapsLines || _isCombinedText || start >= text.Length || text[start] != ' ')
        {
            return;
        }

        var isLineStart = start > 0
            ? text[start - 1] == '\n'
            : _text.Length == 0 || _text[^1] == '\n';
        if (!isLineStart)
        {
            return;
        }

        var end = start + 1;
        while (end < text.Length && text[end] == ' ')
        {
            end++;
        }

        AddPlainText(text[start..end], node, InlineItemKind.Text);
        AddGeneratedBreak(node);
        start = end;
    }

    private InlineItem AddPlainText(ReadOnlySpan<char> text, LayoutText node, InlineItemKind kind)
    {
        var start = _text.Length;
        _text.Append(text);
        _map?.AddKept(text.Length);
        IsBlockLevel = false;
        return AddItem(kind, start, node);
    }

    private void AddEmptyText(LayoutText node)
    {
        var item = AddItem(InlineItemKind.Text, _text.Length, node);
        item.EndCollapse = SpaceCollapse.Opaque;
        item.IsEmpty = true;
        item.IsBlockLevel = true;
    }

    private void AddForcedBreak(LayoutText node, bool collapsesSpaces)
    {
        if (IgnoresLineBreaks)
        {
            AddPlainText(" ", node, InlineItemKind.Text);
            return;
        }

        if (collapsesSpaces)
        {
            RemoveTrailingSpaceIfExists();
        }

        // Each line is a paragraph of its own for the direction of the text.
        LeaveBidiContexts(node);
        var item = AddCharacter(InlineItemKind.Control, '\n', node);
        item.TextKind = InlineTextKind.ForcedBreak;
        item.EndCollapse = SpaceCollapse.Collapsible;
        EnterBidiContexts(node);
    }

    private void LeaveBidiContexts(LayoutText node)
    {
        for (var i = _bidiContexts.Count - 1; i >= 0; i--)
        {
            AddOpaque(InlineItemKind.BidiControl, node, _bidiContexts[i].Exit);
        }
    }

    private void EnterBidiContexts(LayoutText node)
    {
        foreach (var context in _bidiContexts)
        {
            AddOpaque(InlineItemKind.BidiControl, node, context.Enter);
        }
    }

    private InlineItem AddBreakOpportunity(LayoutNode node)
    {
        var item = AddOpaque(InlineItemKind.Control, node, ZeroWidthSpace);
        item.TextKind = InlineTextKind.FlowControl;
        return item;
    }

    private void AddGeneratedBreak(LayoutNode node)
    {
        AddBreakOpportunity(node).IsGeneratedBreak = true;
    }

    private void AddAtomic(LayoutNode node)
    {
        RestoreTrailingSpaceIfRemoved();
        _map?.Enter(node);
        AddCharacter(InlineItemKind.Atomic, ObjectReplacement, node);
        if (_openBoxes.Count > 0)
        {
            _items[_openBoxes[^1].ItemIndex].NeedsFragment = true;
        }
    }

    private void AddBlockInInline(LayoutNode node, LayoutNode parent)
    {
        RemoveTrailingSpaceIfExists();
        _map?.Enter(node);
        AddCharacter(InlineItemKind.BlockInInline, ObjectReplacement, node).EndCollapse = SpaceCollapse.Collapsible;
        for (var i = _openBoxes.Count - 1; i >= 0; i--)
        {
            var item = _items[_openBoxes[i].ItemIndex];
            if (item.Node == parent)
            {
                item.NeedsFragment = true;
                break;
            }
        }
    }

    private InlineItem AddCharacter(InlineItemKind kind, char character, LayoutNode node)
    {
        var start = _text.Length;
        _text.Append(character);
        _map?.AddKept(1);
        var item = AddItem(kind, start, node);
        IsBlockLevel &= item.IsBlockLevel;
        return item;
    }

    private InlineItem AddOpaque(InlineItemKind kind, LayoutNode node, char? character = null)
    {
        var start = _text.Length;
        if (character is { } value)
        {
            _text.Append(value);
            _map?.AddGenerated(1);
        }

        var item = AddItem(kind, start, node);
        item.EndCollapse = SpaceCollapse.Opaque;
        IsBlockLevel &= item.IsBlockLevel;
        return item;
    }

    private InlineItem AddItem(InlineItemKind kind, int start, LayoutNode node)
    {
        var item = new InlineItem(kind, start, _text.Length, node);
        if (kind is InlineItemKind.Text && !NeedsBidi)
        {
            for (var i = start; i < item.End; i++)
            {
                if (_text[i] >= FirstRightToLeft)
                {
                    NeedsBidi = true;
                    break;
                }
            }
        }

        _items.Add(item);
        return item;
    }

    private void EnterBlock(LayoutBlock block)
    {
        var style = block.Style;
        if (block.HasTextChunks)
        {
            EnterBidi(null, block, style, LeftToRightIsolate, RightToLeftIsolate, EndOfIsolate);
        }

        // A text with an old encoding can already have the order of the screen.
        var unicodeBidi = style.HasVisualOrder
            ? CssValueKeyword.BidiOverride
            : style.Box.UnicodeBidi;
        switch (unicodeBidi)
        {
            case CssValueKeyword.Normal:
            case CssValueKeyword.Embed:
            case CssValueKeyword.Isolate:
                NeedsBidi |= style.Direction.IsRightToLeft;
                break;
            case CssValueKeyword.BidiOverride:
            case CssValueKeyword.IsolateOverride:
                EnterBidi(null, block, style, LeftToRightOverride, RightToLeftOverride, EndOfEmbedding);
                break;
            case CssValueKeyword.Plaintext:
                NeedsBidi = true;
                HasPlainTextDirection = true;
                break;
            default:
                throw new InvalidOperationException("The value of the property \"unicode-bidi\" is not defined.");
        }

        HasAnnotations |= style.HasEmphasisMarks;

        // A list item is as high as a line, even if it is empty.
        if (block.IsListItem && style.List.ListStyleType is not CssKeywordValue { Keyword: CssValueKeyword.None })
        {
            IsBlockLevel = false;
        }
    }

    private void EnterInline(LayoutInline node)
    {
        var style = node.Style;
        var unicodeBidi = style.HasVisualOrder
            ? CssValueKeyword.Normal
            : style.Box.UnicodeBidi;
        switch (unicodeBidi)
        {
            case CssValueKeyword.Normal:
                break;
            case CssValueKeyword.Embed:
                EnterBidi(node, node, style, LeftToRightEmbedding, RightToLeftEmbedding, EndOfEmbedding);
                break;
            case CssValueKeyword.BidiOverride:
                EnterBidi(node, node, style, LeftToRightOverride, RightToLeftOverride, EndOfEmbedding);
                break;
            case CssValueKeyword.Isolate:
                EnterBidi(node, node, style, LeftToRightIsolate, RightToLeftIsolate, EndOfIsolate);
                break;
            case CssValueKeyword.Plaintext:
                HasPlainTextDirection = true;
                EnterBidi(node, node, style, FirstStrongIsolate, FirstStrongIsolate, EndOfIsolate);
                break;
            case CssValueKeyword.IsolateOverride:
                EnterBidi(node, node, style, FirstStrongIsolate, FirstStrongIsolate, EndOfIsolate);
                EnterBidi(node, node, style, LeftToRightOverride, RightToLeftOverride, EndOfEmbedding);
                break;
            default:
                throw new InvalidOperationException("The value of the property \"unicode-bidi\" is not defined.");
        }

        HasAnnotations |= style.HasEmphasisMarks;
        if (node.IsRubyAnnotation)
        {
            EnterAnnotation(node);
        }

        AddOpaque(InlineItemKind.OpenTag, node);
        HasClonedEdges |= style.Border.BoxDecorationBreak is CssValueKeyword.Clone;
        var box = new OpenBox(_items.Count - 1, style, _tree.Fonts.GetMetrics(style));

        // An element needs a box if something inside is at another height.
        if (_openBoxes.Count > 0 && _openBoxes[^1].NeedsFragmentFor(box))
        {
            _items[_openBoxes[^1].ItemIndex].NeedsFragment = true;
        }

        _openBoxes.Add(box);
        if (node.IsRuby)
        {
            OpenRubyColumn(node, node);
            _rubyDepth++;
        }
        else if (node.IsRubyAnnotation)
        {
            AddOpaque(InlineItemKind.RubyPlaceholder, node);
        }
    }

    // An annotation outside of a ruby element belongs to an empty base text.
    private void EnterAnnotation(LayoutInline annotation)
    {
        HasAnnotations = true;
        _rubyDepth++;
        var parent = annotation.Parent!;
        if (parent is LayoutInline { IsRuby: true })
        {
            AddOpaque(InlineItemKind.RubyPlaceholder, parent);
        }
        else
        {
            OpenRubyColumn(parent, annotation);
        }
    }

    // Each annotation ends a column. Another one starts right away, and disappears again if the
    // ruby element does not have more content.
    private void ExitAnnotation(LayoutInline annotation)
    {
        _rubyDepth--;
        var parent = annotation.Parent!;
        AddOpaque(InlineItemKind.CloseRubyColumn, parent, EndOfIsolate);
        if (parent is LayoutInline { IsRuby: true })
        {
            OpenRubyColumn(parent, parent);
        }
    }

    // The direction is that of the second node.
    private void OpenRubyColumn(LayoutNode node, LayoutNode directedNode)
    {
        HasRuby = true;
        NeedsBidi = true;
        var isolate = directedNode.Style.Direction.IsRightToLeft
            ? RightToLeftIsolate
            : LeftToRightIsolate;
        AddOpaque(InlineItemKind.OpenRubyColumn, node, isolate);
        AddOpaque(InlineItemKind.RubyPlaceholder, node);
    }

    private void CloseRuby(LayoutInline ruby)
    {
        _rubyDepth--;
        if (_items is [.., { Kind: InlineItemKind.CloseRubyColumn }, { Kind: InlineItemKind.OpenRubyColumn } emptyColumn, { Kind: InlineItemKind.RubyPlaceholder }])
        {
            _text.Remove(emptyColumn.Start, emptyColumn.Length);
            _map?.RemoveGenerated(emptyColumn.Length);
            _items.RemoveRange(_items.Count - 2, 2);
            return;
        }

        AddOpaque(InlineItemKind.CloseRubyColumn, ruby, EndOfIsolate);
    }

    private void ExitInline(LayoutInline node)
    {
        if (node.IsRuby)
        {
            CloseRuby(node);
        }
        else if (node.IsRubyAnnotation)
        {
            AddOpaque(InlineItemKind.RubyPlaceholder, node);
        }

        var index = _openBoxes[^1].ItemIndex;
        _openBoxes.RemoveAt(_openBoxes.Count - 1);

        // An empty element also needs a box, because the page can need its position.
        if (!_items[index].NeedsFragment)
        {
            var last = _items.Count - 1;
            while (last > index && (_items[last].IsEmpty || _items[last].IsSingleCollapsibleSpace))
            {
                last--;
            }

            _items[index].NeedsFragment = last == index;
        }

        AddOpaque(InlineItemKind.CloseTag, node);
        if (node.IsRubyAnnotation)
        {
            ExitAnnotation(node);
        }

        Exit(node);
    }

    private void EnterBidi(LayoutInline? key, LayoutNode node, ComputedStyle style, char leftToRight, char rightToLeft, char exit)
    {
        var enter = style.Direction.IsRightToLeft
            ? rightToLeft
            : leftToRight;
        AddOpaque(InlineItemKind.BidiControl, node, enter);
        _bidiContexts.Add(new BidiContext(key, node, enter, exit));
        NeedsBidi = true;
    }

    private void Exit(LayoutInline? key)
    {
        while (_bidiContexts.Count > 0 && _bidiContexts[^1].Key == key)
        {
            AddOpaque(InlineItemKind.BidiControl, _bidiContexts[^1].Node, _bidiContexts[^1].Exit);
            _bidiContexts.RemoveAt(_bidiContexts.Count - 1);
        }
    }

    private InlineItem? FindLastCollapsing()
    {
        for (var i = _items.Count - 1; i >= 0; i--)
        {
            if (_items[i].EndCollapse is not SpaceCollapse.Opaque)
            {
                return _items[i];
            }
        }

        return null;
    }

    // A line break in the source beside a zero-width space does not result in a space.
    private bool RemovesNewline(int spaceIndex, ReadOnlySpan<char> following)
    {
        return (spaceIndex > 0 && _text[spaceIndex - 1] == ZeroWidthSpace)
            || (!following.IsEmpty && following[0] == ZeroWidthSpace);
    }

    private void RemoveTrailingSpaceIfExists()
    {
        if (FindLastCollapsing() is { EndCollapse: SpaceCollapse.Collapsible } item)
        {
            RemoveTrailingSpace(item);
        }
    }

    private void RemoveTrailingSpace(InlineItem item)
    {
        // A forced line break also collapses with the spaces after it, but does not contain one.
        if (item.Kind is not InlineItemKind.Text)
        {
            return;
        }

        _text.Remove(item.End - 1, 1);
        _map?.RemoveSpace(item.End - 1);
        item.End--;
        item.EndCollapse = SpaceCollapse.Collapsed;
        MoveItemsAfter(item, -1);
    }

    private void RestoreTrailingSpaceIfRemoved()
    {
        if (FindLastCollapsing() is not { EndCollapse: SpaceCollapse.Collapsed } item)
        {
            return;
        }

        _text.Insert(item.End, ' ');
        _map?.RestoreSpace(item.Node, item.End);
        item.End++;
        item.EndCollapse = SpaceCollapse.Collapsible;
        MoveItemsAfter(item, 1);
    }

    private void MoveItemsAfter(InlineItem item, int distance)
    {
        for (var i = _items.Count - 1; _items[i] != item; i--)
        {
            _items[i].Start += distance;
            _items[i].End += distance;
        }
    }

    // An element that changes the direction of the text, or a block for which the key is null.
    private readonly struct BidiContext
    {
        public LayoutInline? Key { get; }

        public LayoutNode Node { get; }

        public char Enter { get; }

        public char Exit { get; }

        public BidiContext(LayoutInline? key, LayoutNode node, char enter, char exit)
        {
            Key = key;
            Node = node;
            Enter = enter;
            Exit = exit;
        }
    }

    private readonly struct OpenBox
    {
        private readonly ComputedStyle _style;
        private readonly FontMetrics _metrics;

        public int ItemIndex { get; }

        public OpenBox(int itemIndex, ComputedStyle style, FontMetrics metrics)
        {
            ItemIndex = itemIndex;
            _style = style;
            _metrics = metrics;
        }

        public bool NeedsFragmentFor(OpenBox child)
        {
            var hasMargin = !child._style.Edge.MarginTop.IsZeroPixels
                || !child._style.Edge.MarginRight.IsZeroPixels
                || !child._style.Edge.MarginBottom.IsZeroPixels
                || !child._style.Edge.MarginLeft.IsZeroPixels;
            return hasMargin
                || child._style.TextBoxTrims is not TextBoxTrims.None
                || child._style.Box.VerticalAlign is not { IsKeyword: true, Keyword: CssValueKeyword.Baseline }
                || _metrics.Ascent != child._metrics.Ascent
                || _metrics.Descent != child._metrics.Descent;
        }
    }
}
