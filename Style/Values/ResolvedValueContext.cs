using System;
using HyperText.Css;
using HyperText.Css.Colors;
using HyperText.Css.Math;
using HyperText.Css.Syntax;
using HyperText.Css.Values;

namespace HyperText.Style.Values;

// Removes the factor of "zoom" from computed values, and optionally replaces "currentcolor" by the color of the text. The
// values are computed already, so they do not depend on anything else.
internal sealed class ResolvedValueContext : CssValueContext
{
    private readonly double _pixelSize;
    private readonly CssColor? _textColor;

    public override bool IsDark => false;

    public override int SiblingIndex => throw CreateException();

    public override int SiblingCount => throw CreateException();

    public override CssColor? TextColor => _textColor;

    public ResolvedValueContext(double zoom, CssColor? textColor)
    {
        _pixelSize = 1 / zoom;
        _textColor = textColor;
    }

    public override double GetLengthSize(CssUnit unit)
    {
        return unit is CssUnit.Pixel
            ? _pixelSize
            : throw CreateException();
    }

    public override CssColor GetSystemColor(CssValueKeyword keyword)
    {
        throw CreateException();
    }

    public override double GetRandomNumber(CssRandomKey key)
    {
        throw CreateException();
    }

    // The addresses are complete already.
    public override string? FindAddress(CssUrlValue url)
    {
        return null;
    }

    private static InvalidOperationException CreateException()
    {
        return new InvalidOperationException("The value is not computed yet.");
    }
}
