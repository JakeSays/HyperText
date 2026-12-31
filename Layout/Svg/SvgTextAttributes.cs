// Copyright 2021 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using HyperText.Dom.Svg;
using HyperText.Layout.Boxes;
using HyperText.Layout.Inline;

namespace HyperText.Layout.Svg;

// Finds the attributes that apply to each character of an SVG text. This is the step "resolve
// character positioning" of the algorithm in the standard "SVG 2".
internal sealed class SvgTextAttributes
{
    private readonly SvgScene _scene;
    private readonly Dictionary<LayoutNode, SvgTextSpan> _spans;
    private readonly bool _isHorizontal;

    // The lists of the elements around the current place
    private readonly List<SvgTextPlaces> _places = [];

    // The elements around the current place with the attribute "textLength", and their first
    // characters
    private readonly Stack<SvgTextRange> _openLengths = new();

    // The distances of characters that belong to the one before them. They move the next one.
    private float? _pendingOffsetX;
    private float? _pendingOffsetY;
    private bool _isFirstOnPath;
    private int? _pathStart;

    // One for each character, where two code units of a pair count as a single character
    public List<SvgTextCharacter> Characters { get; } = [];

    // The place of each character in the text of the block
    public List<int> TextOffsets { get; } = [];

    // The elements with the attribute "textLength", the inner ones first
    public List<SvgTextRange> Lengths { get; } = [];

    // The elements that follow a path
    public List<SvgTextRange> Paths { get; } = [];

    // Whether any character except the first one has a place of its own.
    public bool HasOwnPlaces
    {
        get
        {
            if (Lengths.Count > 0 || Paths.Count > 0)
            {
                return true;
            }

            for (var i = 1; i < Characters.Count; i++)
            {
                if (Characters[i].HasOwnPlace || Characters[i].StartsChunk)
                {
                    return true;
                }
            }

            return false;
        }
    }

    private SvgTextAttributes(SvgScene scene, Dictionary<LayoutNode, SvgTextSpan> spans, bool isHorizontal)
    {
        _scene = scene;
        _spans = spans;
        _isHorizontal = isHorizontal;
    }

    // The dictionary has the elements for the nodes of the layout.
    public static SvgTextAttributes Create(SvgScene scene, SvgTextSpan root, InlineContent content, Dictionary<LayoutNode, SvgTextSpan> spans)
    {
        var attributes = new SvgTextAttributes(scene, spans, root.ScaledStyle.Direction.IsHorizontal);
        attributes.Enter(root);
        foreach (var item in content.Items)
        {
            switch (item.Kind)
            {
                case InlineItemKind.OpenTag:
                    attributes.Enter(spans[item.Node]);
                    break;
                case InlineItemKind.CloseTag:
                    attributes.Exit(spans[item.Node]);
                    break;
                case InlineItemKind.Text:
                    attributes.AddText(content.Text, item);
                    break;
                case InlineItemKind.Control:
                case InlineItemKind.Atomic:
                case InlineItemKind.InitialLetter:
                case InlineItemKind.BlockInInline:
                case InlineItemKind.Float:
                case InlineItemKind.Absolute:
                case InlineItemKind.ListMarker:
                case InlineItemKind.BidiControl:
                case InlineItemKind.OpenRubyColumn:
                case InlineItemKind.CloseRubyColumn:
                case InlineItemKind.RubyPlaceholder:
                    break;
                default:
                    throw new InvalidOperationException("The kind of the item is not defined.");
            }
        }

        attributes.Exit(root);
        return attributes;
    }

    private void Enter(SvgTextSpan span)
    {
        if (span.Element is SvgTextPositioningElement)
        {
            _places.Add(new SvgTextPlaces(CreateReader(span), span.Element, _pathStart is not null));
        }
        else if (span.Element is SvgTextPathElement)
        {
            _isFirstOnPath = true;
            _pathStart = Characters.Count;
        }

        if (FindLength(span) is not null)
        {
            _openLengths.Push(new SvgTextRange(span, Characters.Count, Characters.Count));
        }
    }

    // The attribute "textLength" in CSS pixels, or null if it does not have an effect, for example
    // on a link
    public float? FindLength(SvgTextSpan span)
    {
        if (span.Element is not SvgTextContentElement)
        {
            return null;
        }

        var length = CreateReader(span).Read("textLength", SvgAxis.Horizontal);
        return length > 0
            ? length
            : null;
    }

    private SvgLengthReader CreateReader(SvgTextSpan span)
    {
        return new SvgLengthReader(_scene.Styles, span.Element, span.Style, span.Viewport);
    }

    private void Exit(SvgTextSpan span)
    {
        var last = Characters.Count - 1;
        if (span.Element is SvgTextPositioningElement)
        {
            _places.RemoveAt(_places.Count - 1);
        }
        else if (span.Element is SvgTextPathElement && _pathStart is { } start)
        {
            if (last >= start)
            {
                Paths.Add(new SvgTextRange(span, start, last));
            }

            _isFirstOnPath = false;
            _pathStart = null;
        }

        if (_openLengths.TryPeek(out var length) && length.Span == span)
        {
            _openLengths.Pop();
            if (last >= length.Start)
            {
                Lengths.Add(new SvgTextRange(span, length.Start, last));
            }
        }
    }

    private void AddText(string text, InlineItem item)
    {
        var index = item.Start;
        while (index < item.End)
        {
            if (!Rune.TryGetRuneAt(text, index, out var character))
            {
                character = Rune.ReplacementChar;
            }

            Characters.Add(CreateCharacter(character));
            TextOffsets.Add(index);
            index += character == Rune.ReplacementChar
                ? 1
                : character.Utf16SequenceLength;
            foreach (var places in _places)
            {
                places.Advance();
            }
        }
    }

    private SvgTextCharacter CreateCharacter(Rune character)
    {
        var isFirst = Characters.Count == 0;
        var offsetX = Add(_pendingOffsetX, FindNearest(static places => places.OffsetX));
        var offsetY = Add(_pendingOffsetY, FindNearest(static places => places.OffsetY));
        if (!isFirst && IsGraphemeExtension(character))
        {
            _pendingOffsetX = offsetX;
            _pendingOffsetY = offsetY;
            return default;
        }

        _pendingOffsetX = null;
        _pendingOffsetY = null;
        var isOnPath = _pathStart is not null;
        var x = isOnPath && !_isHorizontal
            ? null
            : FindNearest(static places => places.X);
        var y = isOnPath && _isHorizontal
            ? null
            : FindNearest(static places => places.Y);

        // The text starts at zero, and so does each path. The standard does not contain this.
        var hasStart = isFirst || _isFirstOnPath;
        if (hasStart && _isHorizontal)
        {
            x ??= 0;
        }
        else if (hasStart)
        {
            y ??= 0;
        }

        var result = new SvgTextCharacter
        {
            X = x,
            Y = y,
            OffsetX = offsetX,
            OffsetY = offsetY,
            Rotation = FindNearest(static places => places.Rotation),
            StartsChunk = _isFirstOnPath || StartsChunk(),
        };
        _isFirstOnPath = false;
        return result;
    }

    // A place for the character starts a new chunk. On a path, only the places inside of the
    // "textPath" element count.
    private bool StartsChunk()
    {
        if (!_places[^1].IsOnPath)
        {
            return _places.Exists(static places => places.X is not null || places.Y is not null);
        }

        for (var i = _places.Count - 1; i >= 0 && _places[i].IsOnPath; i--)
        {
            var place = _isHorizontal
                ? _places[i].X
                : _places[i].Y;
            if (place is not null)
            {
                return true;
            }
        }

        return false;
    }

    private float? FindNearest(System.Func<SvgTextPlaces, float?> find)
    {
        for (var i = _places.Count - 1; i >= 0; i--)
        {
            if (find(_places[i]) is { } value)
            {
                return value;
            }
        }

        return null;
    }

    private static float? Add(float? first, float? second)
    {
        return first is null || second is null
            ? first ?? second
            : first + second;
    }

    // Whether the character changes the one before it, such as an accent.
    private static bool IsGraphemeExtension(Rune character)
    {
        const int ZeroWidthNonJoiner = 0x200C;
        return Rune.GetUnicodeCategory(character) is UnicodeCategory.NonSpacingMark or UnicodeCategory.EnclosingMark
            || character.Value == ZeroWidthNonJoiner
            || character.Value is >= 0xE0020 and <= 0xE007F;
    }
}
