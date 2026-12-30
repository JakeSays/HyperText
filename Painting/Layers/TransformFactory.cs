using System.Numerics;
using HyperText.Css;
using HyperText.Css.Values;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Painting.Geometry;
using HyperText.Style;
using HyperText.Style.Values;

namespace HyperText.Painting.Layers;

// Creates the matrix for the properties "transform", "translate", "rotate", "scale" and "offset-path".
internal static class TransformFactory
{
    public static Matrix4x4 Create(BoxFragment box, PhysicalOffset offset)
    {
        var rect = new PhysicalRect(offset, box.Size);
        if (box.Style.Effect.TransformBox is CssValueKeyword.ContentBox or CssValueKeyword.FillBox)
        {
            rect = rect.Shrink(box.Borders + box.Padding);
        }

        return Create(box.Style, PaintRect.FromExactRect(rect), MotionPath.Create(box), new Vector2(offset.Left.ToSingle(), offset.Top.ToSingle()));
    }

    // Percentages relate to the size of the rectangle. The corner is that of the box with its border.
    public static Matrix4x4 Create(ComputedStyle style, PaintRect rect, MotionPath? motion = null, Vector2 corner = default)
    {
        var size = new Vector2(rect.Width, rect.Height);
        var origin = FindOrigin(style.Effect.TransformOrigin, size) + new Vector3(rect.TopLeft, 0);
        var matrix = TransformFunctions.Create(style.Effect.Transform, size, style.EffectiveZoom)
            * (motion?.CreateMatrix(corner, rect, new Vector2(origin.X, origin.Y)) ?? Matrix4x4.Identity)
            * TransformFunctions.CreateScale(style.Effect.Scale)
            * TransformFunctions.CreateRotation(style.Effect.Rotate)
            * TransformFunctions.CreateTranslation(style.Effect.Translate, size);
        return Matrix4x4.CreateTranslation(-origin) * matrix * Matrix4x4.CreateTranslation(origin);
    }

    // The matrix of the property "perspective", which applies to the children of a box. The rectangle is that of the box itself.
    public static Matrix4x4 CreateForChildren(ComputedStyle style, PhysicalRect rect)
    {
        var size = new Vector2(rect.Size.Width.ToSingle(), rect.Size.Height.ToSingle());
        var origin = FindOrigin(style.Effect.PerspectiveOrigin, size) + new Vector3(rect.Left.ToSingle(), rect.Top.ToSingle(), 0);
        return Matrix4x4.CreateTranslation(-origin) * TransformFunctions.CreatePerspective(style.Effect.Perspective) * Matrix4x4.CreateTranslation(origin);
    }

    // Whether one of the functions is for three dimensions, even if it does not change anything.
    public static bool UsesDepth(ComputedStyle style)
    {
        var effect = style.Effect;
        foreach (var item in TransformFunctions.FindItems(effect.Transform))
        {
            var usesDepth = item is CssFunctionValue
            {
                Name: CssValueKeyword.Translate3d
                    or CssValueKeyword.TranslateZ
                    or CssValueKeyword.Scale3d
                    or CssValueKeyword.ScaleZ
                    or CssValueKeyword.Rotate3d
                    or CssValueKeyword.RotateX
                    or CssValueKeyword.RotateY
                    or CssValueKeyword.Matrix3d,
            };
            if (usesDepth)
            {
                return true;
            }
        }

        var move = TransformFunctions.CreateTranslation(effect.Translate, Vector2.Zero);
        var turn = TransformFunctions.CreateRotation(effect.Rotate);
        var scale = TransformFunctions.CreateScale(effect.Scale);
        return move.M43 != 0 || turn.M13 != 0 || turn.M23 != 0 || turn.M33 != 1 || scale.M33 != 1;
    }

    private static Vector3 FindOrigin(CssValue value, Vector2 size)
    {
        return value switch
        {
            CssPairValue pair => CreatePoint(pair.First, pair.Second, 0),
            CssListValue { Values: [var x, var y] } => CreatePoint(x, y, 0),
            CssListValue { Values: [var x, var y, var z] } => CreatePoint(x, y, TransformFunctions.ToPixels(z, 0)),
            _ => new Vector3(size / 2, 0),
        };

        Vector3 CreatePoint(CssValue x, CssValue y, float z)
        {
            return new Vector3(TransformFunctions.ToPixels(x, size.X), TransformFunctions.ToPixels(y, size.Y), z);
        }
    }
}
