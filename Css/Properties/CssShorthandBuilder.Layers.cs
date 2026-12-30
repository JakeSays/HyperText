// Copyright 2017 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Immutable;
using HyperText.Css.Values;

namespace HyperText.Css.Properties;

// Backgrounds and masks. The number of images is the number of layers, and all other lists repeat.
internal sealed partial class CssShorthandBuilder
{
    private CssListValue BuildBackground()
    {
        var images = ReadItems(CssPropertyId.BackgroundImage);
        var horizontalPositions = ReadItems(CssPropertyId.BackgroundPositionX);
        var verticalPositions = ReadItems(CssPropertyId.BackgroundPositionY);
        var sizes = ReadItems(CssPropertyId.BackgroundSize);
        var repetitions = ReadItems(CssPropertyId.BackgroundRepeat);
        var attachments = ReadItems(CssPropertyId.BackgroundAttachment);
        var origins = ReadItems(CssPropertyId.BackgroundOrigin);
        var clips = ReadItems(CssPropertyId.BackgroundClip);
        var layers = ImmutableArray.CreateBuilder<CssValue>(images.Length);
        for (var i = 0; i < images.Length; i++)
        {
            if (_values.OmitsInitialValues)
            {
                layers.Add(BuildShortBackgroundLayer(images[i], i, i == images.Length - 1));
                continue;
            }

            var values = ImmutableArray.CreateBuilder<CssValue>();

            // Only the last layer can have a color.
            if (i == images.Length - 1)
            {
                values.Add(Read(CssPropertyId.BackgroundColor));
            }

            values.Add(images[i]);
            values.Add(GetRepeated(repetitions, i));
            values.Add(GetRepeated(attachments, i));
            values.Add(GetRepeated(horizontalPositions, i));
            values.Add(GetRepeated(verticalPositions, i));
            var end = JoinWithSpaces([GetRepeated(sizes, i), GetRepeated(origins, i), GetRepeated(clips, i)]);
            layers.Add(JoinWithSlashes([JoinWithSpaces(values.DrainToImmutable()), end]));
        }

        return JoinWithCommas(layers.MoveToImmutable());
    }

    // The result only contains the values that differ from the initial ones.
    private CssListValue BuildShortBackgroundLayer(CssValue image, int index, bool isLast)
    {
        var values = ImmutableArray.CreateBuilder<CssValue>();
        if (!IsKeyword(image, CssValueKeyword.None))
        {
            values.Add(image);
        }

        AddLayerPosition(values, CssPropertyId.BackgroundPositionX, CssPropertyId.BackgroundPositionY, CssPropertyId.BackgroundSize, index);
        AddRepetition(values, CssPropertyId.BackgroundRepeat, index);
        var attachment = GetRepeated(ReadItems(CssPropertyId.BackgroundAttachment), index);
        if (!IsKeyword(attachment, CssValueKeyword.Scroll))
        {
            values.Add(attachment);
        }

        var origin = GetRepeated(ReadItems(CssPropertyId.BackgroundOrigin), index);
        var clip = GetRepeated(ReadItems(CssPropertyId.BackgroundClip), index);
        if (!IsKeyword(origin, CssValueKeyword.PaddingBox) || !IsKeyword(clip, CssValueKeyword.BorderBox))
        {
            // A single box stands for the origin and for the clip.
            values.Add(origin);
            if (!CssValue.AreEqual(origin, clip))
            {
                values.Add(clip);
            }
        }

        // Only the last layer can have a color.
        if (isLast && !HaveInitialValues([CssPropertyId.BackgroundColor]))
        {
            values.Add(Read(CssPropertyId.BackgroundColor));
        }

        if (values.Count == 0)
        {
            values.Add(CssKeywordValue.Create(CssValueKeyword.None));
        }

        return JoinWithSpaces(values.DrainToImmutable());
    }

    // A size can only follow a position.
    private void AddLayerPosition(
        ImmutableArray<CssValue>.Builder values,
        CssPropertyId horizontalPosition,
        CssPropertyId verticalPosition,
        CssPropertyId sizes,
        int index)
    {
        var x = GetRepeated(ReadItems(horizontalPosition), index);
        var y = GetRepeated(ReadItems(verticalPosition), index);
        var size = GetRepeated(ReadItems(sizes), index);
        if (!IsKeyword(size, CssValueKeyword.Auto))
        {
            values.Add(JoinWithSlashes([JoinWithSpaces([x, y]), size]));
        }
        else if (!IsZeroPercent(x) || !IsZeroPercent(y))
        {
            values.Add(JoinWithSpaces([x, y]));
        }
    }

    private void AddRepetition(ImmutableArray<CssValue>.Builder values, CssPropertyId repetitions, int index)
    {
        var repetition = GetRepeated(ReadItems(repetitions), index);
        if (repetition is not CssRepeatValue { Horizontal: CssValueKeyword.Repeat, Vertical: CssValueKeyword.Repeat })
        {
            values.Add(repetition);
        }
    }

    private CssListValue BuildMask()
    {
        var images = ReadItems(CssPropertyId.MaskImage);
        var layers = ImmutableArray.CreateBuilder<CssValue>(images.Length);
        for (var i = 0; i < images.Length; i++)
        {
            layers.Add(BuildMaskLayer(images[i], i));
        }

        return JoinWithCommas(layers.MoveToImmutable());
    }

    // The result only contains the values that differ from the usual ones.
    private CssListValue BuildMaskLayer(CssValue image, int index)
    {
        var values = ImmutableArray.CreateBuilder<CssValue>();
        if (!IsKeyword(image, CssValueKeyword.None))
        {
            values.Add(image);
        }

        AddLayerPosition(values, CssPropertyId.WebkitMaskPositionX, CssPropertyId.WebkitMaskPositionY, CssPropertyId.MaskSize, index);
        AddRepetition(values, CssPropertyId.MaskRepeat, index);
        AddMaskBoxes(values, index);
        var composite = GetRepeated(ReadItems(CssPropertyId.MaskComposite), index);
        if (!IsKeyword(composite, CssValueKeyword.Add))
        {
            values.Add(composite);
        }

        var mode = GetRepeated(ReadItems(CssPropertyId.MaskMode), index);
        if (!IsKeyword(mode, CssValueKeyword.MatchSource))
        {
            values.Add(mode);
        }

        if (values.Count == 0)
        {
            values.Add(CssKeywordValue.Create(CssValueKeyword.None));
        }

        return JoinWithSpaces(values.DrainToImmutable());
    }

    // A single box stands for the origin and for the clip.
    private void AddMaskBoxes(ImmutableArray<CssValue>.Builder values, int index)
    {
        var origin = GetRepeated(ReadItems(CssPropertyId.MaskOrigin), index);
        var clip = GetRepeated(ReadItems(CssPropertyId.MaskClip), index);
        var isUsualOrigin = IsKeyword(origin, CssValueKeyword.BorderBox);
        if (CssValue.AreEqual(origin, clip))
        {
            if (!isUsualOrigin)
            {
                values.Add(origin);
            }

            return;
        }

        if (!isUsualOrigin || !IsKeyword(clip, CssValueKeyword.NoClip))
        {
            values.Add(origin);
        }

        values.Add(clip);
    }

    // The parts are the horizontal and the vertical positions.
    private static CssListValue BuildPositions(ImmutableArray<CssValue> parts)
    {
        var horizontal = FindItems(parts[0]);
        var vertical = FindItems(parts[1]);
        var count = int.Max(horizontal.Length, vertical.Length);
        var positions = ImmutableArray.CreateBuilder<CssValue>(count);
        for (var i = 0; i < count; i++)
        {
            positions.Add(JoinWithSpaces([GetRepeated(horizontal, i), GetRepeated(vertical, i)]));
        }

        return JoinWithCommas(positions.MoveToImmutable());
    }

    private static bool IsZeroPercent(CssValue value)
    {
        return value is CssNumericValue { IsPercentage: true, Number: 0 };
    }
}
