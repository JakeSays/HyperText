// Copyright 2021 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Generic;
using HyperText.Layout.Boxes;
using HyperText.Style.Values;

namespace HyperText.Layout.Inline;

// Fits several characters into the place of a single one, for the property "text-combine-upright".
internal static class CombinedText
{
    // The names of narrow glyphs in font files: a half, a third and a quarter of the usual width
    private static readonly string[] NarrowFeatures = ["hwid", "twid", "qwid"];

    // Changes the glyphs if they are too wide. A font can contain narrow ones, or else the usual
    // ones are compressed.
    public static void Fit(InlineContent content)
    {
        var maximumWidth = FindMaximumWidth(content.Block);
        var width = FindWidth(content.Items);
        if (width <= maximumWidth || maximumWidth == 0)
        {
            return;
        }

        foreach (var feature in NarrowFeatures)
        {
            var style = content.Block.Tree.Styles.CreateWithFontFeature(content.Style, feature);
            var narrowItems = new List<InlineItem>(content.Items.Count);
            foreach (var item in content.Items)
            {
                var narrowItem = item.CreateForFirstLine(item.Style, item.Start, item.End);
                if (item.Shape is not null)
                {
                    narrowItem.Shape = content.Fonts.Shape(content.Text, item.Start, item.End, style, item.IsRightToLeft);
                }

                narrowItems.Add(narrowItem);
            }

            if (FindWidth(narrowItems) > maximumWidth)
            {
                continue;
            }

            for (var i = 0; i < narrowItems.Count; i++)
            {
                content.Items[i].Shape = narrowItems[i].Shape;
            }

            return;
        }

        foreach (var item in content.Items)
        {
            item.Shape = item.Shape?.Narrow(maximumWidth / width);
        }
    }

    // Chrome allows a little more than the size of the font, unless there is a line beside the
    // characters.
    private static float FindMaximumWidth(LayoutBlock block)
    {
        const float Tolerance = 1.1f;
        var fontSize = block.Style.Font.FontSize;
        foreach (var decoration in block.Parent!.Style.Text.Decorations)
        {
            if ((decoration.Lines & (StyleTextLines.Underline | StyleTextLines.Overline)) != 0)
            {
                return fontSize;
            }
        }

        return fontSize * Tolerance;
    }

    private static float FindWidth(List<InlineItem> items)
    {
        var width = 0f;
        foreach (var item in items)
        {
            width += item.Shape?.Width ?? 0;
        }

        return width;
    }
}
