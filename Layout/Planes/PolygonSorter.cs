// Copyright 2014 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;

namespace HyperText.Layout.Planes;

// Sorts polygons in space by their depth. Polygons that cross each other are cut into parts.
internal static class PolygonSorter
{
    // The result is in the order from the back to the front. After the maximum number of cuts,
    // crossing polygons stay whole.
    public static List<PlanePolygon> CutAndSortPolygons(List<PlanePolygon> polygons, int maximumCutCount)
    {
        var result = new List<PlanePolygon>(polygons.Count);
        AddPolygons(polygons, ref maximumCutCount, result);
        return result;
    }

    // The first polygon divides the space into two sides. All polygons on the farther side come
    // before it, and those on the closer side after it. The number is that of the cuts that are
    // still possible.
    private static void AddPolygons(List<PlanePolygon> polygons, ref int cutCount, List<PlanePolygon> result)
    {
        if (polygons.Count == 0)
        {
            return;
        }

        var divider = polygons[0];
        var samePlane = new List<PlanePolygon> { divider };
        var front = new List<PlanePolygon>();
        var back = new List<PlanePolygon>();
        for (var i = 1; i < polygons.Count; i++)
        {
            var polygon = polygons[i];
            switch (divider.Compare(polygon, cutCount > 0, out var frontPart, out var backPart))
            {
                case PlaneSide.Same:
                    samePlane.Add(polygon);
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
                    throw new InvalidOperationException("The side of the polygon is not defined.");
            }
        }

        // Polygons in the same plane have the order of drawing.
        samePlane.Sort(static (first, second) => first.PlaneIndex.CompareTo(second.PlaneIndex));
        var farther = divider.ShowsFront
            ? back
            : front;
        var closer = divider.ShowsFront
            ? front
            : back;
        AddPolygons(farther, ref cutCount, result);
        result.AddRange(samePlane);
        AddPolygons(closer, ref cutCount, result);
    }
}
