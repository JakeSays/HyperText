using System.Collections.Immutable;
using HyperText.Css.Syntax;

namespace HyperText.Css.Math;

// The names that a relative color can use for the channels of the original color, such as "r" in
// "rgb(from red r 0 0)".
internal sealed class CssColorChannels
{
    private readonly ImmutableArray<CssValueKeyword> _names;

    // The value of each channel. The list is empty if the original color is not known yet.
    private readonly ImmutableArray<double> _values;

    public CssColorChannels(ImmutableArray<CssValueKeyword> names, ImmutableArray<double> values)
    {
        _names = names;
        _values = values;
    }

    public CssMathNode? Find(CssValueKeyword name)
    {
        var index = _names.IndexOf(name);
        if (index < 0)
        {
            return null;
        }

        return _values.IsEmpty
            ? new CssMathKeyword(name, CssMathKeywordKind.ColorChannel)
            : CssMathNumber.Create(_values[index], CssUnit.Number);
    }
}
