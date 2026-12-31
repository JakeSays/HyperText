using System.Drawing;
using System.Numerics;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Placements;

// Converts the units of the layout to those of the result. The layout of a page has pixels of the
// screen, and the result has CSS pixels in the rectangle of the application. An SVG image has units
// of its own in both.
internal sealed class PlacementUnits
{
    // The units of an SVG image, which stay as they are
    public static readonly PlacementUnits Drawing = new(1, Vector2.Zero);

    private readonly Vector2 _origin;

    // How many units of the result a unit of the layout has
    public float Scale { get; }

    // From the coordinates of the layout to those of the result
    public Matrix3x2 Matrix { get; }

    // The opposite direction
    public Matrix3x2 Inverse { get; }

    public PlacementUnits(float scale, Vector2 origin)
    {
        _origin = origin;
        Scale = scale;
        Matrix = Matrix3x2.CreateScale(scale) * Matrix3x2.CreateTranslation(origin);
        Inverse = Matrix3x2.CreateTranslation(-origin) * Matrix3x2.CreateScale(1 / scale);
    }

    public PointF ConvertPoint(Vector2 point)
    {
        return new PointF((point * Scale) + _origin);
    }

    public RectangleF ConvertRect(PaintRect rect)
    {
        var corner = (rect.TopLeft * Scale) + _origin;
        return new RectangleF(corner.X, corner.Y, rect.Width * Scale, rect.Height * Scale);
    }

    public RectangleF ConvertRect(PhysicalRect rect)
    {
        return ConvertRect(PaintRect.FromExactRect(rect));
    }

    // The opposite direction
    public PaintRect ConvertBack(RectangleF rect)
    {
        var corner = (new Vector2(rect.Left, rect.Top) - _origin) / Scale;
        return PaintRect.FromSize(corner.X, corner.Y, rect.Width / Scale, rect.Height / Scale);
    }

    // Converts a matrix whose results have the units of another place. The matrix is that of the
    // layout.
    public Matrix4x4 ConvertMatrix(Matrix4x4 matrix, PlacementUnits outerUnits)
    {
        return new Matrix4x4(Inverse) * matrix * new Matrix4x4(outerUnits.Matrix);
    }

    public Matrix3x2 ConvertMatrix(Matrix3x2 matrix, PlacementUnits outerUnits)
    {
        return Inverse * matrix * outerUnits.Matrix;
    }
}
