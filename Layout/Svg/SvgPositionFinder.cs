using System.Numerics;
using HyperText.Dom;
using HyperText.Dom.Svg;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Svg;

// Finds the position in the texts of an SVG image that is closest to a point, for example when the
// user selects text with the mouse.
internal static class SvgPositionFinder
{
    // The point is relative to the content of the box, in pixels of the screen. The result is null
    // if the image does not contain any text.
    public static DomPosition? Find(SvgScene scene, SvgRootElement element, Vector2 point)
    {
        SvgText? closestText = null;
        var shortestDistance = float.PositiveInfinity;
        foreach (var text in scene.FindTexts(element))
        {
            if (text.FillBounds is not { IsEmpty: false } bounds)
            {
                continue;
            }

            var distance = FindDistance(bounds.Transform(text.FindScreenTransform()), point);
            if (distance < shortestDistance)
            {
                shortestDistance = distance;
                closestText = text;
            }
        }

        return closestText is not null && Matrix3x2.Invert(closestText.FindScreenTransform(), out var inverse)
            ? FindInText(closestText, Vector2.Transform(point, inverse))
            : null;
    }

    private static DomPosition? FindInText(SvgText text, Vector2 point)
    {
        SvgTextFragment? closestFragment = null;
        var shortestDistance = float.PositiveInfinity;
        foreach (var fragment in text.Fragments)
        {
            var distance = fragment.IsHidden
                ? float.PositiveInfinity
                : FindDistance(fragment.FindBounds(), point);
            if (distance < shortestDistance)
            {
                shortestDistance = distance;
                closestFragment = fragment;
            }
        }

        if (closestFragment is null)
        {
            return null;
        }

        var content = text.Block.InlineContent;
        var character = closestFragment.FindNearestCaret(point, content.Text);
        return content.Map.FindPosition(character, character == closestFragment.Shape.End);
    }

    // The square of the distance, which is zero inside of the rectangle
    private static float FindDistance(PaintRect rect, Vector2 point)
    {
        var closestPoint = Vector2.Clamp(point, rect.TopLeft, new Vector2(rect.Right, rect.Bottom));
        return Vector2.DistanceSquared(point, closestPoint);
    }
}
