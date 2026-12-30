// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using HyperText.Css.Syntax;
using HyperText.Css.Values;

namespace HyperText.Css.Properties;

// The property "mask" with all its parts.
internal sealed partial class CssShorthandReader
{
    private bool ReadMask()
    {
        var layers = new List<MaskLayer>();
        do
        {
            var layer = new MaskLayer();
            if (!ReadLayer(layer))
            {
                return false;
            }

            layers.Add(layer);
        }
        while (_values.SkipComma());

        var defaultImage = layers.Count == 1
            ? Initial
            : None;
        AddLayers(CssPropertyId.MaskImage, layers, layer => layer.Image ?? defaultImage);
        AddLayers(CssPropertyId.WebkitMaskPositionX, layers, layer => layer.Position?.First ?? CreateZeroPercent());
        AddLayers(CssPropertyId.WebkitMaskPositionY, layers, layer => layer.Position?.Second ?? CreateZeroPercent());
        AddLayers(CssPropertyId.MaskSize, layers, layer => layer.Size ?? Automatic);
        AddLayers(CssPropertyId.MaskRepeat, layers, layer => layer.Repeat ?? new CssRepeatValue(CssValueKeyword.Repeat, CssValueKeyword.Repeat));
        AddLayers(CssPropertyId.MaskOrigin, layers, layer => layer.Origin ?? CssKeywordValue.Create(CssValueKeyword.BorderBox));
        AddLayers(CssPropertyId.MaskClip, layers, layer => layer.Clip ?? layer.Origin ?? CssKeywordValue.Create(CssValueKeyword.BorderBox));
        AddLayers(CssPropertyId.MaskComposite, layers, layer => layer.Composite ?? CssKeywordValue.Create(CssValueKeyword.Add));
        AddLayers(CssPropertyId.MaskMode, layers, layer => layer.Mode ?? CssKeywordValue.Create(CssValueKeyword.MatchSource));
        return true;
    }

    private bool ReadMaskPosition()
    {
        return ReadLayerPositions(CssPropertyId.WebkitMaskPositionX, CssPropertyId.WebkitMaskPositionY, _isAlias);
    }

    private void AddLayers(CssPropertyId property, List<MaskLayer> layers, Func<MaskLayer, CssValue> selectValue)
    {
        var values = ImmutableArray.CreateBuilder<CssValue>(layers.Count);
        foreach (var layer in layers)
        {
            values.Add(selectValue(layer));
        }

        Add(property, CreateLayerValue(values));
    }

    // Reads the parts in any order. The size follows the position after "/".
    private bool ReadLayer(MaskLayer layer)
    {
        var hasAny = false;
        bool hasNew;
        do
        {
            hasNew = false;
            Read(ref layer.Image, () => _values.ReadImageOrNone(), ref hasNew);
            var hadPosition = layer.Position is not null;
            Read(ref layer.Position, () => _values.ReadPosition(false, true), ref hasNew);
            if (layer.Size is null && _values.SkipSlash())
            {
                layer.Size = _values.ReadSingleBackgroundSize(false);
                if (layer.Size is null || hadPosition || layer.Position is null)
                {
                    return false;
                }

                hasNew = true;
            }

            Read(ref layer.Repeat, _values.ReadSingleRepeat, ref hasNew);
            Read(ref layer.Origin, _values.ReadSingleMaskOrigin, ref hasNew);
            Read(ref layer.Clip, _values.ReadSingleMaskClip, ref hasNew);
            Read(ref layer.Composite, () => _values.ReadSingleMaskComposite(false), ref hasNew);
            Read(ref layer.Mode, _values.ReadSingleMaskMode, ref hasNew);
            hasAny |= hasNew;
        }
        while (hasNew && !_stream.IsAtEnd && _stream.Peek().Kind is not CssTokenKind.Comma);

        return hasAny;
    }

    // The parts of one layer. Those that the source does not mention are null.
    private sealed class MaskLayer
    {
        public CssValue? Image;

        public CssPairValue? Position;

        public CssValue? Size;

        public CssRepeatValue? Repeat;

        public CssKeywordValue? Origin;

        public CssKeywordValue? Clip;

        public CssKeywordValue? Composite;

        public CssKeywordValue? Mode;
    }
}
