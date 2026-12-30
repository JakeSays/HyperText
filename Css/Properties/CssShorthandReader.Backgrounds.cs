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

// The property "background" with all its parts.
internal sealed partial class CssShorthandReader
{
    // The layers have a comma between them. Only the last one can have a color.
    private bool ReadBackground()
    {
        var layers = new List<BackgroundLayer>();
        CssValue? color = null;
        do
        {
            // The color of an earlier layer means that it was not the last one.
            if (color is not null)
            {
                return false;
            }

            var layer = new BackgroundLayer();
            if (!ReadLayer(layer))
            {
                return false;
            }

            color = layer.Color;
            layers.Add(layer);
        }
        while (_values.SkipComma());

        AddLayers(CssPropertyId.BackgroundImage, layers, layer => layer.Image ?? None);
        AddLayers(CssPropertyId.BackgroundPositionX, layers, layer => layer.Position?.First ?? CreateZeroPercent());
        AddLayers(CssPropertyId.BackgroundPositionY, layers, layer => layer.Position?.Second ?? CreateZeroPercent());
        AddLayers(CssPropertyId.BackgroundSize, layers, layer => layer.Size ?? Automatic);
        AddLayers(
            CssPropertyId.BackgroundRepeat,
            layers,
            layer => layer.Repeat ?? new CssRepeatValue(CssValueKeyword.Repeat, CssValueKeyword.Repeat));
        AddLayers(CssPropertyId.BackgroundAttachment, layers, layer => layer.Attachment ?? CssKeywordValue.Create(CssValueKeyword.Scroll));
        AddLayers(CssPropertyId.BackgroundOrigin, layers, GetOrigin);
        AddLayers(
            CssPropertyId.BackgroundClip,
            layers,
            layer => layer.Clip ?? layer.Origin ?? CssKeywordValue.Create(CssValueKeyword.BorderBox));
        Add(CssPropertyId.BackgroundColor, color ?? CssKeywordValue.Create(CssValueKeyword.Transparent));
        return true;
    }

    // With the border as the shape of the background, the image also starts there.
    private static CssValue GetOrigin(BackgroundLayer layer)
    {
        if (layer.Origin is not null)
        {
            return layer.Origin;
        }

        var isBorderArea = layer.Clip is CssKeywordValue { Keyword: CssValueKeyword.BorderArea } or CssPairValue;
        return isBorderArea
            ? CssKeywordValue.Create(CssValueKeyword.BorderBox)
            : CssKeywordValue.Create(CssValueKeyword.PaddingBox);
    }

    private static CssNumericValue CreateZeroPercent()
    {
        return CssNumericValue.Create(0, CssUnit.Percentage);
    }

    private void AddLayers(CssPropertyId property, List<BackgroundLayer> layers, Func<BackgroundLayer, CssValue> selectValue)
    {
        var values = ImmutableArray.CreateBuilder<CssValue>(layers.Count);
        foreach (var layer in layers)
        {
            values.Add(selectValue(layer));
        }

        Add(property, CreateLayerValue(values));
    }

    // Reads the parts in any order. The size follows the position after "/".
    private bool ReadLayer(BackgroundLayer layer)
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
            Read(ref layer.Attachment, _values.ReadSingleAttachment, ref hasNew);
            Read(ref layer.Origin, _values.ReadBackgroundBox, ref hasNew);
            Read(ref layer.Clip, () => _values.ReadSingleClip(), ref hasNew);
            Read(ref layer.Color, () => _values.ReadColor(), ref hasNew);
            hasAny |= hasNew;
        }
        while (hasNew && !_stream.IsAtEnd && _stream.Peek().Kind is not CssTokenKind.Comma);

        return hasAny;
    }

    private static void Read<TValue>(ref TValue? part, Func<TValue?> readValue, ref bool hasNew)
        where TValue : class
    {
        if (part is not null)
        {
            return;
        }

        part = readValue();
        hasNew |= part is not null;
    }

    // The parts of one layer. Those that the source does not mention are null.
    private sealed class BackgroundLayer
    {
        public CssValue? Image;

        public CssPairValue? Position;

        public CssValue? Size;

        public CssRepeatValue? Repeat;

        public CssKeywordValue? Attachment;

        public CssKeywordValue? Origin;

        public CssValue? Clip;

        public CssValue? Color;
    }
}
