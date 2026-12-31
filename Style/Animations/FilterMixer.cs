using System;
using System.Collections.Immutable;
using HyperText.Css;
using HyperText.Css.Colors;
using HyperText.Css.Syntax;
using HyperText.Css.Values;
using HyperText.Style.Values;

namespace HyperText.Style.Animations;

// Mixes lists of filters. If one list is shorter, the missing filters at its end do not have any
// effect. The result is null if the lists do not consist of the same functions.
internal static class FilterMixer
{
    public static CssValue? Mix(CssValue first, CssValue second, ValueMixer mixer)
    {
        var firstFilters = TransformFunctions.FindItems(first);
        var secondFilters = TransformFunctions.FindItems(second);
        var length = int.Max(firstFilters.Length, secondFilters.Length);
        if (length == 0)
        {
            return first;
        }

        var output = ImmutableArray.CreateBuilder<CssValue>(length);
        for (var i = 0; i < length; i++)
        {
            var firstFilter = i < firstFilters.Length
                ? firstFilters[i] as CssFunctionValue
                : null;
            var secondFilter = i < secondFilters.Length
                ? secondFilters[i] as CssFunctionValue
                : null;

            // A reference to a filter in SVG does not have values between it and others.
            var isReference = (firstFilter is null && i < firstFilters.Length) || (secondFilter is null && i < secondFilters.Length);
            var name = (firstFilter ?? secondFilter)?.Name;
            if (isReference || name is null || (firstFilter is not null && secondFilter is not null && firstFilter.Name != secondFilter.Name))
            {
                return null;
            }

            var argument = mixer.Mix(FindArgument(firstFilter, name.Value), FindArgument(secondFilter, name.Value));
            if (argument is null)
            {
                return null;
            }

            output.Add(new CssFunctionValue(name.Value, [Limit(name.Value, argument, mixer)]));
        }

        return new CssListValue(CssListSeparator.Space, output.MoveToImmutable());
    }

    // An empty function has its full effect, and a missing one does not have any.
    private static CssValue FindArgument(CssFunctionValue? filter, CssValueKeyword name)
    {
        if (filter is { Arguments: [var argument] })
        {
            return argument;
        }

        var strength = filter is null
            ? 0
            : 1;
        switch (name)
        {
            case CssValueKeyword.Brightness:
            case CssValueKeyword.Contrast:
            case CssValueKeyword.Opacity:
            case CssValueKeyword.Saturate:
                return CssNumericValue.Create(1, CssUnit.Number);
            case CssValueKeyword.Grayscale:
            case CssValueKeyword.Invert:
            case CssValueKeyword.Sepia:
                return CssNumericValue.Create(strength, CssUnit.Number);
            case CssValueKeyword.HueRotate:
                return CssNumericValue.Create(0, CssUnit.Degree);
            case CssValueKeyword.Blur:
                return CssNumericValue.Create(0, CssUnit.Pixel);
            case CssValueKeyword.DropShadow:
                var zero = CssNumericValue.Create(0, CssUnit.Pixel);
                return new CssShadowValue(new CssColorValue(CssColor.CreateFromBytes(0)), zero, zero, zero, null, false, false);
            default:
                throw new ArgumentOutOfRangeException(nameof(name), name, "The function is not a filter.");
        }
    }

    private static CssValue Limit(CssValueKeyword name, CssValue argument, ValueMixer mixer)
    {
        if (argument is not CssNumericValue number)
        {
            return argument;
        }

        // For four of the functions, the number 1 does not have an effect, so a sum counts from
        // there.
        var relativeNumber = mixer.IsSum
            ? number.Number - 1
            : number.Number;
        switch (name)
        {
            case CssValueKeyword.Brightness:
            case CssValueKeyword.Contrast:
            case CssValueKeyword.Saturate:
                return CssNumericValue.Create(double.Max(relativeNumber, 0), CssUnit.Number);
            case CssValueKeyword.Opacity:
                return CssNumericValue.Create(double.Clamp(relativeNumber, 0, 1), CssUnit.Number);
            case CssValueKeyword.Grayscale:
            case CssValueKeyword.Invert:
            case CssValueKeyword.Sepia:
                return CssNumericValue.Create(double.Clamp(number.Number, 0, 1), CssUnit.Number);
            case CssValueKeyword.Blur:
                return CssNumericValue.Create(double.Max(number.Number, 0), number.Unit);
            default:
                return argument;
        }
    }
}
