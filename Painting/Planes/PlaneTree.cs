// Copyright 2014 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;

namespace HyperText.Painting.Planes;

// Sorts the planes in space by their depth. Planes that cross each other are cut into parts. Each node of the tree has the planes in front of its own
// one on one side, and those behind it on the other.
internal sealed class PlaneTree
{
    // The planes at the same place, in the order of drawing
    private readonly List<PlanePolygon> _polygons;
    private readonly bool _showsFront;
    private readonly PlaneTree? _front;
    private readonly PlaneTree? _back;

    // The number of cuts that are still possible. The tree uses this number up.
    private PlaneTree(List<PlanePolygon> polygons, ref int cutCount)
    {
        var plane = polygons[0];
        var front = new List<PlanePolygon>();
        var back = new List<PlanePolygon>();
        _polygons = [plane];
        _showsFront = plane.ShowsFront;
        for (var i = 1; i < polygons.Count; i++)
        {
            var polygon = polygons[i];
            switch (plane.Compare(polygon, cutCount > 0, out var frontPart, out var backPart))
            {
                case PlaneSide.Same:
                    _polygons.Add(polygon);
                    break;
                case PlaneSide.Front:
                    front.Add(polygon);
                    break;
                case PlaneSide.Back:
                    back.Add(polygon);
                    break;
                case PlaneSide.Both:
                    cutCount--;
                    front.Add(frontPart!);
                    back.Add(backPart!);
                    break;
                default:
                    throw new InvalidOperationException("The side of the plane is not defined.");
            }
        }

        _polygons.Sort(static (first, second) => first.Plane.Order.CompareTo(second.Plane.Order));
        _front = front.Count > 0
            ? new PlaneTree(front, ref cutCount)
            : null;
        _back = back.Count > 0
            ? new PlaneTree(back, ref cutCount)
            : null;
    }

    // The planes from the back to the front. The number is that of the cuts that are possible.
    public static List<PlanePolygon> Sort(List<PlanePolygon> polygons, int maximumCutCount)
    {
        var result = new List<PlanePolygon>(polygons.Count);
        if (polygons.Count > 0)
        {
            new PlaneTree(polygons, ref maximumCutCount).AddTo(result);
        }

        return result;
    }

    private void AddTo(List<PlanePolygon> result)
    {
        var farther = _showsFront
            ? _back
            : _front;
        var closer = _showsFront
            ? _front
            : _back;
        farther?.AddTo(result);
        result.AddRange(_polygons);
        closer?.AddTo(result);
    }
}
