// Copyright 2023 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using HarfBuzzSharp;
using HyperText.Layout.Text;

namespace HyperText.Fonts;

// Finds the punctuation marks of a text that lose the empty half of their square, because another
// one is beside them or because they are at the edge of a line. See
// https://drafts.csswg.org/css-text-4/#text-spacing-trim-property. The feature "chws" of a font
// does the same, but few fonts have it, and it does not work between two fonts.
internal sealed class PunctuationSpacing
{
    // With these features, all characters already have another width.
    private static readonly HashSet<Tag> WidthFeatures =
    [
        Tag.Parse("halt"),
        Tag.Parse("hwid"),
        Tag.Parse("palt"),
        Tag.Parse("pwid"),
        Tag.Parse("qwid"),
        Tag.Parse("twid"),
        Tag.Parse("valt"),
        Tag.Parse("vhal"),
        Tag.Parse("vpal"),
    ];

    private readonly string _text;

    // The classes of characters in the first font, if some of them need another one. Neighbors with
    // different fonts would not fit otherwise.
    private readonly Dictionary<int, PunctuationKind> _kinds = [];

    // The characters whose width depends on the one before them. If a line starts there, the text
    // has to be shaped again.
    private readonly HashSet<int> _connectedCharacters = [];
    private readonly List<int> _narrowCharacters = [];

    private PunctuationSizes? _sizes;
    private int _start;
    private int _end;
    private bool _usesPrevious;
    private bool _usesNext;

    public PunctuationSpacing(string text)
    {
        _text = text;
    }

    // Returns the features of the font together with those for narrow characters.
    public Feature[] AddFeatures(int start, int end, SizedFont font, PunctuationSizes sizes, Feature[] features, LineEdges edges, bool isUpright)
    {
        _connectedCharacters.Clear();
        _sizes = null;
        if (!sizes.HasNarrowForms || HasWidthFeature(features) || !AsianPunctuation.CanChange(_text.AsSpan(start, end - start)))
        {
            return features;
        }

        _narrowCharacters.Clear();
        _sizes = sizes;
        _start = start;
        _end = end;
        _usesNext = false;
        _usesPrevious = false;
        var kind = CheckStart(sizes, edges);
        if (sizes.HasContextualSpacing)
        {
            // The font does the rest between its own characters.
            if (end - 1 > start)
            {
                kind = sizes.GetKind(_text[end - 1]);
            }

            CheckEnd(sizes, edges, kind, false);
        }
        else
        {
            kind = CheckMiddle(sizes, kind);
            CheckEnd(sizes, edges, kind, true);
        }

        if (_narrowCharacters.Count == 0)
        {
            return features;
        }

        var tag = Tag.Parse(PunctuationSizes.GetNarrowFeature(isUpright));
        var result = new List<Feature>(features);
        foreach (var character in _narrowCharacters)
        {
            result.Add(new Feature(tag, 1, (uint)character, (uint)character + 1));
        }

        return [.. result];
    }

    // Whether the text has to be shaped again if the character starts a line.
    public bool IsConnected(int character)
    {
        return _connectedCharacters.Contains(character);
    }

    // Remembers the classes of the last characters, because another font follows for some of them.
    public void KeepKinds()
    {
        if (_sizes is null)
        {
            return;
        }

        for (var i = _start; i < _end; i++)
        {
            _kinds[i] = _sizes.GetKind(_text[i]);
        }

        if (_usesPrevious)
        {
            _kinds.TryAdd(_start - 1, _sizes.GetKind(_text[_start - 1]));
        }

        if (_usesNext)
        {
            _kinds.TryAdd(_end, _sizes.GetKind(_text[_end]));
        }
    }

    private static bool HasWidthFeature(Feature[] features)
    {
        foreach (var feature in features)
        {
            if (feature.Value != 0 && WidthFeatures.Contains(feature.Tag))
            {
                return true;
            }
        }

        return false;
    }

    // Returns the class of the first character.
    private PunctuationKind CheckStart(PunctuationSizes sizes, LineEdges edges)
    {
        if (edges.HasFlag(LineEdges.TrimsStart))
        {
            AddNarrow(_start);
            _connectedCharacters.Add(_start);
            return FindKind(sizes, _start);
        }

        if (_start == 0 || edges.HasFlag(LineEdges.StartsLine))
        {
            return FindKind(sizes, _start);
        }

        _usesPrevious = true;
        var previous = FindNeighborKind(sizes, _start - 1);
        var kind = FindKind(sizes, _start);
        if (AsianPunctuation.IsNarrowAfter(kind, previous))
        {
            AddNarrow(_start);
            _connectedCharacters.Add(_start);
        }

        return kind;
    }

    // Returns the class of the last character.
    private PunctuationKind CheckMiddle(PunctuationSizes sizes, PunctuationKind kind)
    {
        for (var i = _start + 1; i < _end; i++)
        {
            var next = FindKind(sizes, i);
            if (AsianPunctuation.IsNarrowBefore(kind, next))
            {
                AddNarrow(i - 1);
                _connectedCharacters.Add(i);
            }
            else if (AsianPunctuation.IsNarrowAfter(next, kind))
            {
                AddNarrow(i);
                _connectedCharacters.Add(i);
            }

            kind = next;
        }

        return kind;
    }

    private void CheckEnd(PunctuationSizes sizes, LineEdges edges, PunctuationKind kind, bool usesKeptKinds)
    {
        if (edges.HasFlag(LineEdges.TrimsEnd))
        {
            AddNarrow(_end - 1);
            return;
        }

        if (_end == _text.Length)
        {
            return;
        }

        _usesNext = true;
        var next = usesKeptKinds
            ? FindNeighborKind(sizes, _end)
            : sizes.GetKind(_text[_end]);
        if (AsianPunctuation.IsNarrowBefore(kind, next))
        {
            AddNarrow(_end - 1);
        }
    }

    // A single character can have a neighbor on both sides. The half of its square only disappears
    // once.
    private void AddNarrow(int character)
    {
        if (_narrowCharacters.Count == 0 || _narrowCharacters[^1] != character)
        {
            _narrowCharacters.Add(character);
        }
    }

    // A character outside of the range usually has the class from the font that was used for it.
    private PunctuationKind FindNeighborKind(PunctuationSizes sizes, int index)
    {
        return _kinds.TryGetValue(index, out var kind)
            ? kind
            : FindKind(sizes, index);
    }

    private PunctuationKind FindKind(PunctuationSizes sizes, int index)
    {
        var kind = sizes.GetKind(_text[index]);
        if (_kinds.Count > 0)
        {
            _kinds[index] = kind;
        }

        return kind;
    }
}
