using System.Globalization;
using System.Numerics;
using System.Text;
using HyperText.Css.Values;
using HyperText.Style.Animations;

namespace HyperText.Style.Values;

// The state of an animation between two lists of transformations that do not consist of the same
// functions. If they contain percentages, the matrices are only known after the layout.
internal sealed class TransformMixValue : CssValue
{
    private readonly CssListValue _first;
    private readonly CssListValue _second;
    private readonly double _progress;

    public TransformMixValue(CssListValue first, CssListValue second, double progress)
    {
        _first = first;
        _second = second;
        _progress = progress;
    }

    public Matrix4x4 CreateMatrix(Vector2 size, float zoom)
    {
        var first = TransformFunctions.Create(_first, size, zoom);
        var second = TransformFunctions.Create(_second, size, zoom);
        var closest = _progress < 0.5
            ? first
            : second;
        return MatrixParts.Mix(first, second, _progress) ?? closest;
    }

    public override CssValue Compute(CssValueContext context)
    {
        return new TransformMixValue((CssListValue)_first.Compute(context), (CssListValue)_second.Compute(context), _progress);
    }

    // CSS does not have a function for this, so the text only serves for comparisons.
    public override void AppendTo(StringBuilder output)
    {
        output.Append("-internal-mix(");
        _first.AppendTo(output);
        output.Append(", ");
        _second.AppendTo(output);
        output.Append(CultureInfo.InvariantCulture, $", {_progress})");
    }
}
