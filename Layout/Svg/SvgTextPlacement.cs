// Copyright 2021 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using HyperText.Css;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Svg;

// Finds the place of each letter of an SVG text. The steps are those of the text layout algorithm
// in the standard "SVG 2", with the changes that Chromium made to match other browsers. All numbers
// are in the size of the font on the screen.
internal sealed class SvgTextPlacement
{
    private const float QuarterTurn = 90;

    private readonly SvgScene _scene;
    private readonly List<SvgTextFragment> _fragments;
    private readonly SvgTextAttributes _attributes;
    private readonly List<SvgCharacterPlace> _places = [];
    private readonly CssValueKeyword _writingMode;

    // The first characters of the elements whose attribute "textLength" is finished
    private readonly List<int> _finishedLengths = [];

    // How far the text after the last path moves
    private Vector2 _pathEnd;

    private bool IsHorizontal => _writingMode is CssValueKeyword.HorizontalTb;

    private bool IsUpward => _writingMode is CssValueKeyword.SidewaysLr;

    private SvgTextPlacement(SvgScene scene, List<SvgTextFragment> fragments, SvgTextAttributes attributes)
    {
        _scene = scene;
        _fragments = fragments;
        _attributes = attributes;
        _writingMode = fragments[0].Span.Text.Root.ScaledStyle.Direction.WritingMode;
    }

    // The fragments are in the order of the document.
    public static void Place(SvgScene scene, List<SvgTextFragment> fragments, SvgTextAttributes attributes)
    {
        if (fragments.Count == 0)
        {
            return;
        }

        var placement = new SvgTextPlacement(scene, fragments, attributes);
        placement.AddCharacters();
        placement.ApplyOffsets();
        foreach (var range in attributes.Lengths)
        {
            placement.ApplyLength(range);
        }

        placement.ApplyPlaces();
        placement.ApplyAnchors();
        placement.ApplyPaths();
        placement.UpdateFragments();
    }

    private float GetScale(int character)
    {
        return _fragments[_places[character].FragmentIndex].Span.Scale;
    }

    // The place along the line, which always grows in the direction of the text
    private float GetInlinePlace(SvgCharacterPlace place)
    {
        if (IsHorizontal)
        {
            return place.X;
        }

        return IsUpward
            ? -place.Y
            : place.Y;
    }

    private void MoveInline(SvgCharacterPlace place, float distance)
    {
        if (IsHorizontal)
        {
            place.X += distance;
        }
        else
        {
            place.Y += IsUpward
                ? -distance
                : distance;
        }
    }

    // Only the first character of each fragment is a letter of its own.
    private void AddCharacters()
    {
        for (var i = 0; i < _fragments.Count; i++)
        {
            var fragment = _fragments[i];
            var line = fragment.LineOffset.ToSingle();
            var block = (fragment.BlockOffset + SvgBaselines.GetAscent(fragment.Span.Metrics, fragment.Baseline)).ToSingle();
            Vector2 usual;
            if (IsHorizontal)
            {
                usual = new Vector2(line, block);
            }
            else
            {
                usual = IsUpward
                    ? new Vector2(block, -line)
                    : new Vector2(-block, line);
            }

            for (var j = 0; j < fragment.CharacterCount; j++)
            {
                var size = j == 0
                    ? fragment.InlineSize.ToSingle()
                    : 0;
                var character = _places.Count < _attributes.Characters.Count
                    ? _attributes.Characters[_places.Count]
                    : default;
                _places.Add(new SvgCharacterPlace(i, j > 0, usual.X, usual.Y, size)
                {
                    StartsChunk = _places.Count == 0 || character.StartsChunk,
                    Rotation = character.Rotation,
                });
            }
        }
    }

    // The attributes "dx" and "dy"
    private void ApplyOffsets()
    {
        var shift = Vector2.Zero;
        for (var i = 0; i < _places.Count; i++)
        {
            var character = _attributes.Characters[i];
            var startsPath = StartsPath(i);
            if (character.X is not null || startsPath)
            {
                shift.X = 0;
            }

            if (character.Y is not null || startsPath)
            {
                shift.Y = 0;
            }

            shift += new Vector2(character.OffsetX ?? 0, character.OffsetY ?? 0);
            var scale = GetScale(i);
            _places[i].X = Limit(_places[i].UsualX + (shift.X * scale));
            _places[i].Y = Limit(_places[i].UsualY + (shift.Y * scale));
        }
    }

    // The attribute "textLength" of one element
    private void ApplyLength(SvgTextRange range)
    {
        var length = Limit(_attributes.FindLength(range.Span) * GetScale(range.Start) ?? 0);
        var minimum = float.PositiveInfinity;
        var maximum = float.NegativeInfinity;
        for (var i = range.Start; i <= range.Last; i++)
        {
            var start = GetInlinePlace(_places[i]);
            minimum = float.Min(minimum, start);
            maximum = float.Max(maximum, start + _places[i].InlineSize);
        }

        if (range.ChangesGlyphs && minimum >= maximum)
        {
            return;
        }

        var difference = length - (maximum - minimum);
        var shift = range.ChangesGlyphs
            ? StretchGlyphs(range, minimum, length / (maximum - minimum), difference)
            : DistributeSpace(range, difference);

        // The rest of the chunk moves as well.
        for (var i = range.Last + 1; i < _places.Count && !_places[i].StartsChunk; i++)
        {
            MoveInline(_places[i], shift);
        }

        _finishedLengths.RemoveAll(range.Contains);
        _finishedLengths.Add(range.Start);
    }

    private float StretchGlyphs(SvgTextRange range, float minimum, float scale, float difference)
    {
        for (var i = range.Start; i <= range.Last; i++)
        {
            var place = _places[i];
            var x = place.X;
            var y = place.Y;
            var start = GetInlinePlace(place);
            MoveInline(place, minimum + ((start - minimum) * scale) - start);
            place.LengthShiftX += place.X - x;
            place.LengthShiftY += place.Y - y;
            if (!place.IsMiddle && !place.HasLength)
            {
                place.LengthScale = scale;
                place.InlineSize *= scale;
            }

            place.HasLength = true;
        }

        return difference;
    }

    // An element inside with a length of its own counts as a single letter.
    private float DistributeSpace(SvgTextRange range, float difference)
    {
        var count = _finishedLengths.Count(range.Contains) - 1;
        var characters = new List<int>();
        for (var i = range.Start; i <= range.Last; i++)
        {
            characters.Add(i);
            if (!_places[i].IsMiddle && !_places[i].HasLength)
            {
                count++;
            }
        }

        var space = count == 0
            ? 0
            : difference / count;
        var shift = 0f;
        foreach (var i in characters.OrderBy(character => _fragments[_places[character].FragmentIndex].VisualIndex))
        {
            var place = _places[i];
            MoveInline(place, shift);
            if (IsHorizontal)
            {
                place.LengthShiftX += shift;
            }
            else
            {
                place.LengthShiftY += IsUpward
                    ? -shift
                    : shift;
            }

            if (!place.IsMiddle && (!place.HasLength || _finishedLengths.Contains(i)))
            {
                shift += space;
            }

            place.HasLength = true;
        }

        return shift;
    }

    // The attributes "x" and "y". The distance from the baseline remains.
    private void ApplyPlaces()
    {
        var shift = Vector2.Zero;
        for (var i = 0; i < _places.Count; i++)
        {
            var place = _places[i];
            var character = _attributes.Characters[i];
            var scale = GetScale(i);
            if (character.X is { } x)
            {
                var usual = IsHorizontal
                    ? place.UsualX
                    : 0;
                shift.X = Limit((x * scale) - usual - place.LengthShiftX);
            }

            if (character.Y is { } y)
            {
                var usual = IsHorizontal
                    ? 0
                    : place.UsualY;
                shift.Y = Limit((y * scale) - usual - place.LengthShiftY);
            }

            if (StartsPath(i))
            {
                shift = IsHorizontal
                    ? new Vector2(shift.X, 0)
                    : new Vector2(0, shift.Y);
            }

            place.X += shift.X;
            place.Y += shift.Y;
            if (place is { IsMiddle: true, StartsChunk: true })
            {
                place.StartsChunk = false;
                if (i + 1 < _places.Count)
                {
                    _places[i + 1].StartsChunk = true;
                }
            }
        }
    }

    // The property "text-anchor", which applies to each chunk
    private void ApplyAnchors()
    {
        var start = 0;
        while (start < _places.Count)
        {
            var last = start;
            while (last + 1 < _places.Count && !_places[last + 1].StartsChunk)
            {
                last++;
            }

            if (_attributes.Paths.Find(range => range.Contains(start)) is { } path)
            {
                last = int.Min(last, path.Last);
            }

            var minimum = float.PositiveInfinity;
            var maximum = float.NegativeInfinity;
            for (var i = start; i <= last; i++)
            {
                var place = GetInlinePlace(_places[i]);
                minimum = float.Min(minimum, place);
                maximum = float.Max(maximum, place + _places[i].InlineSize);
            }

            var style = _fragments[_places[start].FragmentIndex].Span.Style;
            var isRightToLeft = style.Direction.IsRightToLeft;
            var anchor = style.Shape.TextAnchor switch
            {
                CssValueKeyword.Start => isRightToLeft
                    ? maximum
                    : minimum,
                CssValueKeyword.End => isRightToLeft
                    ? minimum
                    : maximum,
                CssValueKeyword.Middle => (minimum + maximum) / 2,
                _ => throw new InvalidOperationException("The value of the property \"text-anchor\" is not defined."),
            };
            var shift = GetInlinePlace(_places[start]) - anchor;
            for (var i = start; i <= last; i++)
            {
                MoveInline(_places[i], shift);
            }

            start = last + 1;
        }
    }

    // Moves the letters of "textPath" elements to their paths. A text after such an element
    // continues at the end of the path.
    private void ApplyPaths()
    {
        var afterPath = 0;
        foreach (var range in _attributes.Paths)
        {
            MoveAfterPath(afterPath, range.Start);
            var line = SvgTextPathLine.Create(_scene, range.Span);
            for (var i = range.Start; i <= range.Last && i < _places.Count; i++)
            {
                PlaceOnPath(i, line);
            }

            afterPath = range.Last + 1;
            FindPathEnd(afterPath, line);
        }

        MoveAfterPath(afterPath, _places.Count);
    }

    private void MoveAfterPath(int start, int end)
    {
        if (start == 0)
        {
            return;
        }

        for (var i = start; i < end && i < _places.Count && !_places[i].StartsChunk; i++)
        {
            _places[i].X += _pathEnd.X;
            _places[i].Y += _pathEnd.Y;
        }
    }

    // The distance from the first character after the path to the end of the path
    private void FindPathEnd(int index, SvgTextPathLine? line)
    {
        if (index >= _places.Count)
        {
            return;
        }

        var place = _places[index];
        var end = Vector2.Zero;
        if (line is not null)
        {
            end = line.GetEnd() * GetScale(index);
        }
        else if (_places.FindLastIndex(static other => !other.IsHidden && !other.IsMiddle) is var lastIndex && lastIndex >= index)
        {
            // In Chromium, the last visible letter of the whole text counts here, not that of the
            // element whose path is missing.
            var last = _places[lastIndex];
            end = new Vector2(last.X, last.Y);
            if (IsHorizontal)
            {
                end.X += last.InlineSize;
            }
            else
            {
                end.Y += IsUpward
                    ? -last.InlineSize
                    : last.InlineSize;
            }
        }

        _pathEnd = end - new Vector2(place.X, place.Y);
    }

    private void PlaceOnPath(int index, SvgTextPathLine? line)
    {
        var place = _places[index];
        place.IsOnPath = true;
        if (place.IsMiddle)
        {
            place.X = _places[index - 1].X;
            place.Y = _places[index - 1].Y;
            place.Rotation = _places[index - 1].Rotation;
            return;
        }

        if (line is null)
        {
            place.IsHidden = true;
            return;
        }

        var scale = GetScale(index);
        var middle = ((GetInlinePlace(place) + (place.InlineSize / 2)) / scale) + line.StartOffset;
        place.IsHidden = !line.FindPoint(middle, out var point, out var angle);
        point *= scale;
        angle += place.Rotation ?? 0;
        if (!IsHorizontal)
        {
            angle += IsUpward
                ? QuarterTurn
                : -QuarterTurn;
        }

        place.Rotation = angle;
        if (angle == 0)
        {
            var half = place.InlineSize / 2;
            if (IsHorizontal)
            {
                place.X = Limit(point.X - half);
                place.Y = Limit(point.Y + place.Y);
            }
            else
            {
                place.X = Limit(point.X + place.X);
                var baseline = IsUpward
                    ? point.Y + half
                    : point.Y - half;
                place.Y = Limit(baseline);
            }

            return;
        }

        // The rotation has its center on the path, and moves the letters to their distance from it.
        if (IsHorizontal)
        {
            place.PathDistance = place.Y;
        }
        else
        {
            place.PathDistance = IsUpward
                ? -place.X
                : place.X;
        }

        place.X = Limit(point.X);
        place.Y = Limit(point.Y);
    }

    private void UpdateFragments()
    {
        foreach (var place in _places)
        {
            if (place.IsMiddle)
            {
                continue;
            }

            var fragment = _fragments[place.FragmentIndex];
            var metrics = fragment.Span.Metrics;
            var ascent = SvgBaselines.GetAscent(metrics, fragment.Baseline).ToSingle();
            var descent = SvgBaselines.GetDescent(metrics, fragment.Baseline).ToSingle();
            var x = place.X;
            var y = place.Y;
            var width = place.InlineSize;
            var height = fragment.Height;
            if (IsHorizontal)
            {
                y -= ascent;
            }
            else
            {
                (width, height) = (height, width);
                x -= IsUpward
                    ? ascent
                    : descent;
                y -= IsUpward
                    ? height
                    : 0;
            }

            fragment.Rect = PaintRect.FromSize(Limit(x), Limit(y), Limit(width), Limit(height));
            fragment.LengthScale = place.LengthScale;
            fragment.Angle = place.Rotation ?? 0;
            fragment.PathDistance = place.PathDistance;
            fragment.IsOnPath = place.IsOnPath;
            fragment.IsHidden = place.IsHidden;
        }
    }

    private bool StartsPath(int character)
    {
        return _places[character].StartsChunk && _attributes.Paths.Exists(range => range.Start == character);
    }

    private static float Limit(float value)
    {
        return float.IsNaN(value)
            ? 0
            : float.Clamp(value, float.MinValue, float.MaxValue);
    }
}
