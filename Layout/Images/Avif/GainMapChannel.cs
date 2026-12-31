using System;

namespace HyperText.Layout.Images.Avif;

// How the numbers in one of the three colors of a gain map change the light of the main picture
internal sealed class GainMapChannel
{
    private readonly float _minimum;
    private readonly float _maximum;
    private readonly float _gamma;

    // The calculation adds this amount to the light of the main picture. Black pixels can then also
    // become brighter.
    public float BaseOffset { get; }

    // The amount that the calculation subtracts from the result
    public float OtherOffset { get; }

    // Callers check at the end whether the data are damaged.
    public GainMapChannel(ref BoxReader reader)
    {
        _minimum = reader.ReadFraction(true);
        _maximum = reader.ReadFraction(true);
        _gamma = reader.ReadFraction(false);
        BaseOffset = reader.ReadFraction(true);
        OtherOffset = reader.ReadFraction(true);
        reader.RejectIf(_maximum < _minimum || _gamma <= 0);
    }

    // The factor for the light, if the pixel of the gain map has this number between 0 and 1. The
    // file contains the logarithms of the opposite factors, because these also have to make the
    // other variant out of the main picture.
    public float FindFactor(float number)
    {
        return float.Exp2(-float.Lerp(_minimum, _maximum, MathF.Pow(number, 1 / _gamma)));
    }
}
