// Copyright 2017 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using HyperText.Layout.Boxes;
using HyperText.Layout.Fragments;
using HyperText.Layout.Inline;
using HyperText.Layout.Svg;
using HyperText.Style.Values;

namespace HyperText.Layout.Decorations;

// Finds which texts of a block have the same line below, above or through them. The property
// "text-decoration-inset" moves the ends of such a line, and they can be in different texts.
internal sealed class DecorationSeries
{
    private readonly List<DecoratedText> _texts;

    // The places of all texts, for each index in the list of decorations
    private readonly Dictionary<int, DecoratedPart[]> _parts = [];

    private DecorationSeries(List<DecoratedText> texts)
    {
        _texts = texts;
    }

    // The texts have the same numbers as the items in the block.
    public static DecorationSeries Create(BoxFragment block)
    {
        var texts = new List<DecoratedText>(block.Lines.Length);
        var isHorizontal = block.Style.Direction.IsHorizontal;
        var line = 0;
        foreach (var item in block.Lines)
        {
            if (item.Kind is LineItemKind.Line or LineItemKind.Annotation)
            {
                line++;
            }

            var length = isHorizontal
                ? item.Rect.Size.Width
                : item.Rect.Size.Height;
            texts.Add(new DecoratedText(FindKind(item), item.Node, item.Style.Text.Decorations, length.ToSingle(), line));
        }

        return new DecorationSeries(texts);
    }

    // The texts have the numbers of the order from the left to the right.
    public static DecorationSeries Create(SvgText text)
    {
        var fragments = new List<SvgTextFragment>(text.Fragments);
        fragments.Sort(static (left, right) => left.VisualIndex.CompareTo(right.VisualIndex));
        var texts = new List<DecoratedText>(fragments.Count);
        foreach (var fragment in fragments)
        {
            texts.Add(new DecoratedText(DecoratedTextKind.Text, fragment.Span, fragment.Span.ScaledStyle.Text.Decorations, fragment.DrawnLength, 0));
        }

        return new DecorationSeries(texts);
    }

    // Whether the ends of a line depend on other texts than its own.
    public static bool IsNecessary(ImmutableArray<TextDecoration> decorations)
    {
        foreach (var decoration in decorations)
        {
            if (decoration.HasInsetInSeries)
            {
                return true;
            }
        }

        return false;
    }

    public DecoratedPart FindPart(int text, int decorationIndex)
    {
        // Selected text can have a line of its own.
        var decorations = _texts[text].Decorations;
        if (decorationIndex >= decorations.Length || decorations[decorationIndex] is not { HasInsetInSeries: true } decoration)
        {
            return default;
        }

        if (decoration.IsCloned)
        {
            // Each line is complete, so its end belongs to a text beside this one completely.
            var lengthBefore = ContinuesInLine(text, -1, decorationIndex, decoration)
                ? float.PositiveInfinity
                : 0;
            var lengthAfter = ContinuesInLine(text, 1, decorationIndex, decoration)
                ? float.PositiveInfinity
                : 0;
            return new DecoratedPart(lengthBefore, lengthAfter);
        }

        if (!_parts.TryGetValue(decorationIndex, out var parts))
        {
            parts = FindParts(decorationIndex);
            _parts.Add(decorationIndex, parts);
        }

        return parts[text];
    }

    private static DecoratedTextKind FindKind(LineItem item)
    {
        if (item.IsHidden)
        {
            return DecoratedTextKind.None;
        }

        switch (item.Kind)
        {
            case LineItemKind.Text:
                return item.IsLineBreak
                    ? DecoratedTextKind.LineBreak
                    : DecoratedTextKind.Text;
            case LineItemKind.GeneratedText:
                return DecoratedTextKind.GeneratedText;
            case LineItemKind.Box:
                return item.Box is { IsInlineBox: false } && item.Node is { IsInlineLevel: true } and not LayoutListMarker
                    ? DecoratedTextKind.Box
                    : DecoratedTextKind.None;
            case LineItemKind.Line:
            case LineItemKind.Annotation:
                return DecoratedTextKind.None;
            default:
                throw new ArgumentOutOfRangeException(nameof(item), item.Kind, "The kind of the item is not defined.");
        }
    }

    // Whether the next text in one direction is in the same line and has the same decoration. The
    // step is 1 or -1.
    private bool ContinuesInLine(int text, int step, int decorationIndex, TextDecoration decoration)
    {
        for (var i = text + step; i >= 0 && i < _texts.Count && _texts[i].Line == _texts[text].Line; i += step)
        {
            var other = _texts[i];
            if (other.IsLeaf)
            {
                return other is { Kind: DecoratedTextKind.Text, Length: > 0 } && other.HasDecoration(decorationIndex, decoration);
            }
        }

        return false;
    }

    private DecoratedPart[] FindParts(int decorationIndex)
    {
        var count = _texts.Count;
        var before = new float[count];
        var after = new float[count];
        AddLengths(decorationIndex, before, 0, count - 1, 1);
        AddLengths(decorationIndex, after, count - 1, 0, -1);
        AddOwnerLengths(before, 0, count - 1, 1);
        AddOwnerLengths(after, count - 1, 0, -1);
        var parts = new DecoratedPart[count];
        for (var i = 0; i < count; i++)
        {
            parts[i] = new DecoratedPart(before[i], after[i]);
        }

        return parts;
    }

    // Finds for each text how long the series is until this text, from one end of the block.
    private void AddLengths(int decorationIndex, float[] lengths, int start, int end, int step)
    {
        TextDecoration? current = null;
        var sum = 0f;
        for (var i = start; i != end + step; i += step)
        {
            var text = _texts[i];
            var decoration = decorationIndex < text.Decorations.Length
                ? text.Decorations[decorationIndex]
                : null;
            var continues = current is not null && decoration is not null && current.HasSameLook(decoration);
            if (text.Kind is DecoratedTextKind.GeneratedText)
            {
                lengths[i] = continues
                    ? sum
                    : 0;
            }
            else if (text.IsMember)
            {
                if (!continues)
                {
                    sum = 0;
                }

                lengths[i] = sum;
                sum += text.Length;
                current = decoration;
            }
            else if (text.Kind is DecoratedTextKind.Box)
            {
                current = null;
            }
        }
    }

    // In lines with both directions of writing, other content can be between two parts of the same
    // text. They still belong together.
    private void AddOwnerLengths(float[] lengths, int start, int end, int step)
    {
        var sums = new Dictionary<object, float>();
        for (var i = start; i != end + step; i += step)
        {
            var text = _texts[i];
            if (text.Owner is not { } owner || text.Kind is DecoratedTextKind.None or DecoratedTextKind.Box)
            {
                continue;
            }

            var sum = sums.GetValueOrDefault(owner);
            lengths[i] = float.Max(lengths[i], sum);
            sums[owner] = sum + text.Length;
        }
    }
}
