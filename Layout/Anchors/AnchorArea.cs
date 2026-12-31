using System;
using System.Numerics;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Anchors;

// The place of an anchor. Transforms can turn its corners, but then only the area around them
// matters. As long as several boxes share the same space, the corners can also be in front of the
// page or behind it.
internal readonly struct AnchorArea
{
    // The exact area of an anchor that is not transformed
    private readonly PhysicalRect _rect;
    private readonly bool _isTransformed;
    private readonly Vector4 _topLeft;
    private readonly Vector4 _topRight;
    private readonly Vector4 _bottomRight;
    private readonly Vector4 _bottomLeft;

    // The smallest rectangle with all corners, as the user sees them
    public PhysicalRect Bounds
    {
        get
        {
            if (!_isTransformed)
            {
                return _rect;
            }

            var topLeft = Project(_topLeft);
            var topRight = Project(_topRight);
            var bottomRight = Project(_bottomRight);
            var bottomLeft = Project(_bottomLeft);
            var start = Vector2.Min(Vector2.Min(topLeft, topRight), Vector2.Min(bottomRight, bottomLeft));
            var end = Vector2.Max(Vector2.Max(topLeft, topRight), Vector2.Max(bottomRight, bottomLeft));
            var left = LayoutUnit.Floor(start.X);
            var top = LayoutUnit.Floor(start.Y);
            var size = new PhysicalSize(LayoutUnit.Ceiling(end.X) - left, LayoutUnit.Ceiling(end.Y) - top);
            return new PhysicalRect(new PhysicalOffset(left, top), size);
        }
    }

    public AnchorArea(PhysicalRect rect)
    {
        _rect = rect;
    }

    private AnchorArea(Vector4 topLeft, Vector4 topRight, Vector4 bottomRight, Vector4 bottomLeft)
    {
        _isTransformed = true;
        _topLeft = topLeft;
        _topRight = topRight;
        _bottomRight = bottomRight;
        _bottomLeft = bottomLeft;
    }

    public AnchorArea Move(PhysicalOffset distance)
    {
        return _isTransformed
            ? Transform(Matrix4x4.CreateTranslation(distance.Left.ToSingle(), distance.Top.ToSingle(), 0))
            : new AnchorArea(_rect.Move(distance));
    }

    public AnchorArea Transform(Matrix4x4 matrix)
    {
        if (_isTransformed)
        {
            return new AnchorArea(
                Vector4.Transform(_topLeft, matrix),
                Vector4.Transform(_topRight, matrix),
                Vector4.Transform(_bottomRight, matrix),
                Vector4.Transform(_bottomLeft, matrix));
        }

        var left = _rect.Left.ToSingle();
        var top = _rect.Top.ToSingle();
        var right = _rect.Right.ToSingle();
        var bottom = _rect.Bottom.ToSingle();
        return new AnchorArea(
            Vector4.Transform(new Vector2(left, top), matrix),
            Vector4.Transform(new Vector2(right, top), matrix),
            Vector4.Transform(new Vector2(right, bottom), matrix),
            Vector4.Transform(new Vector2(left, bottom), matrix));
    }

    // Moves all corners into the plane of the box around the anchor.
    public AnchorArea Flatten()
    {
        return _isTransformed
            ? new AnchorArea(Flatten(_topLeft), Flatten(_topRight), Flatten(_bottomRight), Flatten(_bottomLeft))
            : this;
    }

    private static Vector4 Flatten(Vector4 point)
    {
        return new Vector4(Project(point), 0, 1);
    }

    // The user looks at the plane from the front, so the depth of a point does not matter anymore.
    private static Vector2 Project(Vector4 point)
    {
        const float MinimumDistance = 1e-6f;
        return new Vector2(point.X, point.Y) / MathF.Max(point.W, MinimumDistance);
    }
}
