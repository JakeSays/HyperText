// Copyright 2021 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using HyperText.Dom;
using HyperText.Layout.Boxes;
using HyperText.Layout.Geometry;
using HyperText.Layout.Inline;
using HyperText.Layout.Text;
using HyperText.Style.Values;

namespace HyperText.Layout.Svg;

// Splits an SVG text into fragments. The usual layout of HTML finds the glyphs, and a line never
// breaks.
internal sealed class SvgTextLayout
{
    private readonly SvgScene _scene;
    private readonly SvgText _text;
    private readonly Dictionary<LayoutNode, SvgTextSpan> _spans = [];

    // The nodes for the texts of the document
    private readonly Dictionary<Node, LayoutText> _nodes = [];

    // In the order of the document
    private readonly List<SvgTextFragment> _fragments = [];

    // The directions of all fragments, and of the invisible characters between chunks. The latter
    // are null in the first list.
    private readonly List<SvgTextFragment?> _parts = [];
    private readonly List<byte> _levels = [];

    // The number of the next character
    private int _character;

    private SvgTextLayout(SvgScene scene, SvgText text)
    {
        _scene = scene;
        _text = text;
    }

    // The fragments are in the order from the left to the right.
    public static List<SvgTextFragment> Create(SvgScene scene, SvgText text, out LayoutBlock block)
    {
        return new SvgTextLayout(scene, text).Create(out block);
    }

    private List<SvgTextFragment> Create(out LayoutBlock block)
    {
        SetScale(_text.Root, _text.FindScreenScale());
        var content = CreateBlock(null).InlineContent;
        var attributes = SvgTextAttributes.Create(_scene, _text.Root, content, _spans);
        if (FindChunkStarts(content, attributes) is { Count: > 0 } chunkStarts)
        {
            content = CreateBlock(chunkStarts).InlineContent;
        }

        content.Prepare();
        foreach (var item in content.Items)
        {
            if (item is { Kind: InlineItemKind.Text, Length: > 0, Shape: { } shape })
            {
                AddFragments(item, shape, content.Text, attributes);
            }
            else if (item.Kind is InlineItemKind.BidiControl)
            {
                _parts.Add(null);
                _levels.Add(item.BidiLevel);
            }
        }

        // The attributes relate to the order in the document, and the places to that on the screen.
        var visibleFragments = new List<SvgTextFragment>();
        var offset = LayoutUnit.Zero;
        foreach (var index in BidiAlgorithm.FindVisualOrder([.. _levels]))
        {
            if (_parts[index] is { } fragment)
            {
                fragment.LineOffset = offset;
                fragment.VisualIndex = visibleFragments.Count;
                offset += fragment.InlineSize;
                visibleFragments.Add(fragment);
            }
        }

        SvgTextPlacement.Place(_scene, _fragments, attributes);
        block = content.Block;
        return visibleFragments;
    }

    private static void SetScale(SvgTextSpan span, float scale)
    {
        var display = span.ParentSpan is null
            ? StyleDisplay.Block
            : StyleDisplay.Inline;
        span.SetScale(scale, display);
        foreach (var child in span.Content.OfType<SvgTextSpan>())
        {
            SetScale(child, scale);
        }
    }

    // The dictionary has the characters that start a new chunk in each text.
    private LayoutBlock CreateBlock(Dictionary<LayoutText, ImmutableArray<int>.Builder>? chunkStarts)
    {
        var starts = new Dictionary<Node, ImmutableArray<int>>();
        foreach (var (node, characters) in chunkStarts ?? [])
        {
            starts.Add(node.Source!, characters.ToImmutable());
        }

        _spans.Clear();
        _nodes.Clear();
        var block = new LayoutBlock(_scene.Tree, _text.Element, _text.Root.ScaledStyle) { HasTextChunks = starts.Count > 0 };
        _spans.Add(block, _text.Root);
        AddContent(block, _text.Root, starts);
        return block;
    }

    private void AddContent(LayoutContainer container, SvgTextSpan span, Dictionary<Node, ImmutableArray<int>> chunkStarts)
    {
        foreach (var item in span.Content)
        {
            if (item is SvgTextSpan childSpan)
            {
                var inline = new LayoutInline(_scene.Tree, childSpan.Element, childSpan.ScaledStyle);
                _spans.Add(inline, childSpan);
                container.Add(inline);
                AddContent(inline, childSpan, chunkStarts);
                continue;
            }

            var source = (Dom.Text)item;
            var node = new LayoutText(_scene.Tree, source, span.ScaledStyle, ReplaceBreaks(source.Data))
            {
                ChunkStarts = chunkStarts.GetValueOrDefault(source, []),
                HasOwnFont = span.ScaledStyle.Font.FontSize != span.Style.Font.FontSize,
            };
            _spans.Add(node, span);
            _nodes.Add(source, node);
            container.Add(node);
        }
    }

    // A line never breaks, not even with "white-space: pre".
    private static string ReplaceBreaks(string text)
    {
        return text.Replace('\n', ' ').Replace('\r', ' ').Replace('\t', ' ');
    }

    // Finds the characters whose direction does not depend on those before them. The result is null
    // if there are none.
    private Dictionary<LayoutText, ImmutableArray<int>.Builder>? FindChunkStarts(InlineContent content, SvgTextAttributes attributes)
    {
        Dictionary<LayoutText, ImmutableArray<int>.Builder>? result = null;
        for (var i = 1; i < attributes.Characters.Count; i++)
        {
            if (!attributes.Characters[i].StartsChunk)
            {
                continue;
            }

            var textOffset = attributes.TextOffsets[i];
            var unit = content.Map.Units.LastOrDefault(unit => unit.TextStart <= textOffset && unit.TextEnd > textOffset);
            if (unit.Node is null || !_nodes.TryGetValue(unit.Node, out var node))
            {
                continue;
            }

            result ??= [];
            if (!result.TryGetValue(node, out var starts))
            {
                starts = ImmutableArray.CreateBuilder<int>();
                result.Add(node, starts);
            }

            starts.Add(unit.GetNodeOffset(textOffset));
        }

        return result;
    }

    // Splits a text where a character has a place of its own. A ligature always stays together.
    private void AddFragments(InlineItem item, ShapedText shape, string text, SvgTextAttributes attributes)
    {
        // The end of each glyph, in the order of the document
        var ends = FindGlyphStarts(shape);
        if (ends.Count > 0)
        {
            ends.RemoveAt(0);
        }

        ends.Add(shape.End);
        var fragmentStart = shape.Start;
        var position = shape.Start;
        var count = 0;
        foreach (var end in ends)
        {
            var isEnd = end == shape.End;
            while (position < end)
            {
                position += char.IsSurrogatePair(text, position)
                    ? 2
                    : 1;
                count++;
                _character++;
                isEnd |= StartsFragment(attributes, _character);
            }

            if (isEnd)
            {
                var span = _spans[item.Node];
                var fragment = new SvgTextFragment(span, shape.Slice(fragmentStart, end), count, SvgBaselines.FindUsed(_text.Root));
                _fragments.Add(fragment);
                _parts.Add(fragment);
                _levels.Add(item.BidiLevel);
                fragmentStart = end;
                count = 0;
            }
        }
    }

    private static bool StartsFragment(SvgTextAttributes attributes, int character)
    {
        return character < attributes.Characters.Count
            && (attributes.Characters[character].HasOwnPlace
                || attributes.Paths.Exists(range => range.Contains(character))
                || attributes.Lengths.Exists(range => range.Contains(character) && !range.ChangesGlyphs));
    }

    // The characters with a glyph of their own
    private static List<int> FindGlyphStarts(ShapedText shape)
    {
        var starts = new List<int>();
        foreach (var part in shape.Parts)
        {
            for (var i = 0; i < part.Count; i++)
            {
                var character = part.GetCharacter(i);
                if (starts.Count == 0 || starts[^1] != character)
                {
                    starts.Add(character);
                }
            }
        }

        if (shape.IsRightToLeft)
        {
            starts.Reverse();
        }

        return starts;
    }
}
