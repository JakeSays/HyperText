using System;
using System.Collections.Immutable;
using HyperText.Css;
using HyperText.Css.Colors;
using HyperText.Css.Math;
using HyperText.Css.Shapes;
using HyperText.Css.Syntax;
using HyperText.Css.Values;
using HyperText.Style.Values;

namespace HyperText.Style.Animations;

// Finds the computed values of a property between two others, and combines values of several
// animations. Many properties have rules of their own for this. Those for lists are in the other
// file.
internal sealed partial class PropertyInterpolator
{
    private const double Middle = 0.5;
    private const double FullPercentage = 100;

    // The angle of letters with the word "oblique"
    private const double ObliqueAngle = 14;
    private const double MaximumAngle = 90;

    private static readonly CssKeywordValue None = CssKeywordValue.Create(CssValueKeyword.None);
    private static readonly CssNumericValue ZeroLength = CssNumericValue.Create(0, CssUnit.Pixel);

    private readonly CssPropertyId _property;
    private readonly InterpolationKind _kind;
    private readonly CssNumberRange _range;

    // Computed lengths contain the zoom, but the numbers of a matrix do not.
    private readonly float _zoom;

    // Whether "interpolate-size" allows values between a word such as "auto" and a length.
    private readonly bool _allowsKeywordSizes;
    private readonly CssColor? _textColor;

    // The length that the word "auto" stands for in the property "text-decoration-inset"
    private readonly CssNumericValue _automaticInset;
    private readonly ValueMixer _sum;

    // How many parts the result can have
    private readonly int _maximumLength;

    public PropertyInterpolator(CssPropertyId property, int maximumLength, ComputedStyle style)
        : this(
            property,
            maximumLength,
            style.EffectiveZoom,
            style.AllowsKeywordSizes,
            style.TextColor,
            TextDecoration.CreateAutomaticInset(style.Decoration.TextDecorationThickness, style.Font.FontSize))
    {
    }

    public PropertyInterpolator(
        CssPropertyId property,
        int maximumLength,
        float zoom,
        bool allowsKeywordSizes = false,
        CssColor? textColor = null,
        CssNumericValue? automaticInset = null)
    {
        _automaticInset = automaticInset ?? ZeroLength;
        _maximumLength = maximumLength;
        _property = property;
        _kind = AnimationProperties.GetKind(property);
        _zoom = zoom;
        _allowsKeywordSizes = allowsKeywordSizes && AnimationProperties.IsBoxSize(property);
        _textColor = textColor;
        _sum = ValueMixer.CreateSum(maximumLength, textColor);
        _range = AnimationProperties.IsNonNegative(property)
            ? CssNumberRange.NonNegative
            : CssNumberRange.All;
    }

    // Whether the value changes evenly between both, and does not jump in the middle.
    public bool CanInterpolate(CssValue first, CssValue second)
    {
        return _kind is not (InterpolationKind.Discrete or InterpolationKind.Display) && FindBetween(first, second, Middle) is not null;
    }

    // The progress is 0 at the first value and 1 at the second one. It can also be outside of them
    // for a moment.
    public CssValue Interpolate(CssValue first, CssValue second, double progress)
    {
        var closest = progress < Middle
            ? first
            : second;
        return FindBetween(first, second, progress) ?? closest;
    }

    // Adds a value of an animation to the usual value of the property. The composition is "add" or
    // "accumulate". If both do not fit together, the value replaces the other one.
    public CssValue Combine(CssValue underlying, CssValue value, CssValueKeyword composition)
    {
        var isAddition = composition is CssValueKeyword.Add;
        var sum = _kind switch
        {
            InterpolationKind.Discrete or
            InterpolationKind.Images or
            InterpolationKind.Visibility or
            InterpolationKind.Display or
            InterpolationKind.FontPalette or
            InterpolationKind.DynamicRange or
            InterpolationKind.CornerShape => null,
            InterpolationKind.Transform when isAddition => Append(underlying, value, CssListSeparator.Space),
            InterpolationKind.Filters when isAddition => HasOnlyFunctions(underlying) && HasOnlyFunctions(value)
                ? Append(underlying, value, CssListSeparator.Space)
                : null,
            InterpolationKind.Shadows when isAddition => Append(underlying, value, CssListSeparator.Comma),
            InterpolationKind.Transform => TransformMixer.Accumulate(underlying, value, _sum, _zoom),
            InterpolationKind.Filters => FilterMixer.Mix(underlying, value, _sum),
            InterpolationKind.Shadows => MixShadows(underlying, value, _sum),
            InterpolationKind.Translation => MixTranslations(underlying, value, _sum),
            InterpolationKind.Rotation => TransformMixer.AddRotations(underlying, value),
            InterpolationKind.Scale => MultiplyScales(underlying, value),
            InterpolationKind.Origin => MixOrigins(underlying, value, _sum),
            InterpolationKind.AspectRatio => MixAspectRatios(underlying, value, _sum),
            InterpolationKind.RepeatedList => MixRepeatedLists(underlying, value, _sum),
            InterpolationKind.GapList => MixGapLists(underlying, value, _sum),
            InterpolationKind.GridTracks => MixTrackLists(underlying, value, _sum),
            InterpolationKind.FontStyle => MixFontStyles(underlying, value, _sum),
            InterpolationKind.Integer => RoundNumber(_sum.MixNumbers(underlying, value)),
            InterpolationKind.Usual or
            InterpolationKind.Paint => _sum.Mix(Adapt(underlying, value), Adapt(value, underlying)),
            _ => throw new InvalidOperationException("The kind is not defined."),
        };
        return sum ?? value;
    }

    private CssValue? FindBetween(CssValue first, CssValue second, double progress)
    {
        var mixer = ValueMixer.CreateBetween(progress, _maximumLength, _range, _textColor);
        switch (_kind)
        {
            case InterpolationKind.Discrete:
                return null;
            case InterpolationKind.Usual:
                return mixer.Mix(Adapt(first, second), Adapt(second, first));
            case InterpolationKind.Integer:
                return RoundNumber(mixer.MixNumbers(first, second));
            case InterpolationKind.RepeatedList:
                return MixRepeatedLists(first, second, mixer);
            case InterpolationKind.GapList:
                return MixGapLists(first, second, mixer);
            case InterpolationKind.GridTracks:
                return MixTrackLists(first, second, mixer);
            case InterpolationKind.Shadows:
                return MixShadows(first, second, mixer);
            case InterpolationKind.Filters:
                return FilterMixer.Mix(first, second, mixer);
            case InterpolationKind.Transform:
                return TransformMixer.Mix(first, second, mixer, _zoom);
            case InterpolationKind.Translation:
                return MixTranslations(first, second, mixer);
            case InterpolationKind.Rotation:
                return TransformMixer.MixRotations(first, second, progress);
            case InterpolationKind.Scale:
                return IsNone(first) && IsNone(second)
                    ? first
                    : ToList(CssListSeparator.Space, mixer.MixAll(TransformMixer.GetScale(first), TransformMixer.GetScale(second)));
            case InterpolationKind.Origin:
                return MixOrigins(first, second, mixer);
            case InterpolationKind.AspectRatio:
                return MixAspectRatios(first, second, mixer);
            case InterpolationKind.CornerShape:
                return MixCornerShapes(first, second, progress);
            case InterpolationKind.Images:
                return MixImages(first, second, progress);
            case InterpolationKind.Visibility:
                return IsVisible(first) || IsVisible(second)
                    ? FindVisible(first, second, progress, IsVisible)
                    : null;
            case InterpolationKind.Display:
                return IsHidden(first) != IsHidden(second)
                    ? FindVisible(first, second, progress, static value => !IsHidden(value))
                    : null;
            case InterpolationKind.Paint:
                return mixer.MixColors(first, second);
            case InterpolationKind.FontPalette:
                return MixPalettes(first, second, progress);
            case InterpolationKind.FontStyle:
                return MixFontStyles(first, second, mixer);
            case InterpolationKind.DynamicRange:
                return MixDynamicRanges(first, second, progress);
            default:
                throw new InvalidOperationException("The kind is not defined.");
        }
    }

    private static bool IsNone(CssValue value)
    {
        return value is CssKeywordValue { Keyword: CssValueKeyword.None };
    }

    private static bool IsVisible(CssValue value)
    {
        return value is CssKeywordValue { Keyword: CssValueKeyword.Visible };
    }

    // Whether the element is not displayed, or its content is not.
    private static bool IsHidden(CssValue value)
    {
        return value is CssKeywordValue { Keyword: CssValueKeyword.None or CssValueKeyword.Hidden };
    }

    private static bool IsZeroLength(CssValue value)
    {
        return value is CssNumericValue { Number: 0, Unit: CssUnit.Pixel };
    }

    // Between both values, the one that shows more counts.
    private static CssValue FindVisible(CssValue first, CssValue second, double progress, Predicate<CssValue> isVisible)
    {
        return progress switch
        {
            <= 0 => first,
            >= 1 => second,
            _ => isVisible(first)
                ? first
                : second,
        };
    }

    // Changes the form of a value so that it fits to that of the other one. A word can stand for a
    // number, for example, and a size such as "auto" becomes a calculation.
    private CssValue Adapt(CssValue value, CssValue otherValue)
    {
        if (value is CssPathValue path && otherValue is CssShapeValue)
        {
            return path.ConvertToShape(_zoom) ?? value;
        }

        if (_property is CssPropertyId.TextDecorationInset)
        {
            return value switch
            {
                CssPairValue => value,
                CssKeywordValue => otherValue is CssKeywordValue
                    ? value
                    : new CssPairValue(_automaticInset, _automaticInset),
                _ => new CssPairValue(value, value),
            };
        }

        if (value is not CssKeywordValue { Keyword: not CssValueKeyword.None and var keyword })
        {
            return value;
        }

        if (_property is CssPropertyId.LetterSpacing && keyword is CssValueKeyword.Normal)
        {
            return ZeroLength;
        }

        // The size in "calc-size(auto, size / 2)" is the same as the word "auto", so this does not
        // need any permission.
        var isPossible = otherValue is CssMathValue { Node: CssMathOperation { Operator: CssMathOperator.CalculatedSize } }
            || (_allowsKeywordSizes && otherValue is CssNumericValue or CssMathValue);
        if (!isPossible)
        {
            return value;
        }

        var basis = new CssMathKeyword(keyword, CssMathKeywordKind.Size);
        var size = new CssMathKeyword(CssValueKeyword.Size, CssMathKeywordKind.Size);
        return CssMathBuilder.CreateCalculatedSize(basis, size) is { } calculation
            ? new CssMathValue(calculation, CssNumberRange.NonNegative)
            : value;
    }

    // The number of lines or columns is at least 1.
    private CssValue? RoundNumber(CssValue? value)
    {
        if (value is not CssNumericValue number)
        {
            return null;
        }

        var hasMinimum = _property is CssPropertyId.ColumnCount or CssPropertyId.Orphans or CssPropertyId.Widows;
        var rounded = Math.Floor(number.Number + Middle);
        if (hasMinimum)
        {
            rounded = double.Max(rounded, 1);
        }

        return CssNumericValue.Create(
            rounded,
            CssUnit.Integer);
    }

    // Zeros at the end are left out.
    private static CssValue? MixTranslations(CssValue first, CssValue second, ValueMixer mixer)
    {
        if (IsNone(first) && IsNone(second))
        {
            return first;
        }

        if (mixer.MixAll(TransformMixer.GetTranslation(first), TransformMixer.GetTranslation(second)) is not [var x, var y, var z])
        {
            return null;
        }

        if (!IsZeroLength(z))
        {
            return new CssListValue(CssListSeparator.Space, [x, y, z]);
        }

        return IsZeroLength(y)
            ? x
            : new CssListValue(CssListSeparator.Space, [x, y]);
    }

    private static CssValue MultiplyScales(CssValue first, CssValue second)
    {
        if (IsNone(first))
        {
            return second;
        }

        var firstNumbers = TransformMixer.GetScale(first);
        var secondNumbers = TransformMixer.GetScale(second);
        var output = ImmutableArray.CreateBuilder<CssValue>(firstNumbers.Length);
        for (var i = 0; i < firstNumbers.Length; i++)
        {
            output.Add(CssNumericValue.Create(TransformFunctions.ToNumber(firstNumbers[i]) * TransformFunctions.ToNumber(secondNumbers[i]), CssUnit.Number));
        }

        return new CssListValue(CssListSeparator.Space, output.MoveToImmutable());
    }

    // The point has a third coordinate if it is not in the plane of the element.
    private static CssValue? MixOrigins(CssValue first, CssValue second, ValueMixer mixer)
    {
        if (mixer.MixAll(TransformMixer.GetTranslation(first), TransformMixer.GetTranslation(second)) is not [var x, var y, var z])
        {
            return null;
        }

        return IsZeroLength(z)
            ? new CssPairValue(x, y, true)
            : new CssListValue(CssListSeparator.Space, [x, y, z]);
    }

    // The word "auto" has to be in both values or in none of them.
    private static CssValue? MixAspectRatios(CssValue first, CssValue second, ValueMixer mixer)
    {
        switch (first, second)
        {
            case (CssRatioValue firstRatio, CssRatioValue secondRatio):
                return mixer.MixRatios(firstRatio, secondRatio);
            case (CssListValue { Values: [var automatic, CssRatioValue firstRatio] }, CssListValue { Values: [_, CssRatioValue secondRatio] }):
                return mixer.MixRatios(firstRatio, secondRatio) is { } ratio
                    ? new CssListValue(CssListSeparator.Space, [automatic, ratio])
                    : null;
            default:
                return null;
        }
    }

    // The place of the middle of the corner changes evenly, and not the number of the curve.
    private static CssFunctionValue? MixCornerShapes(CssValue first, CssValue second, double progress)
    {
        if (FindCornerPlace(first) is not { } firstPlace || FindCornerPlace(second) is not { } secondPlace)
        {
            return null;
        }

        var place = double.Lerp(firstPlace, secondPlace, progress);
        var curvature = place switch
        {
            <= 0 => double.NegativeInfinity,
            >= 1 => double.PositiveInfinity,
            > Middle => Math.Log(Math.Log(place, Middle), Middle),
            _ => -Math.Log(Math.Log(1 - place, Middle), Middle),
        };
        return new CssFunctionValue(CssValueKeyword.Superellipse, [CssNumericValue.Create(curvature, CssUnit.Number)]);

        static double? FindCornerPlace(CssValue value)
        {
            if (value is not CssFunctionValue { Arguments: [CssNumericValue { Number: var curvature }] })
            {
                return null;
            }

            var place = Math.Pow(Middle, Math.Pow(Middle, Math.Abs(curvature)));
            return curvature >= 0
                ? place
                : 1 - place;
        }
    }

    private static CssValue? MixSingleImages(CssValue first, CssValue second, double progress)
    {
        if (IsNone(first) || IsNone(second))
        {
            return null;
        }

        return progress switch
        {
            <= 0 => first,
            >= 1 => second,
            _ => CssValue.AreEqual(first, second)
                ? first
                : new CssCrossFadeValue(first, second, CssNumericValue.Create(progress, CssUnit.Number), false),
        };
    }

    private static CssValue MixPalettes(CssValue first, CssValue second, double progress)
    {
        return progress switch
        {
            <= 0 => first,
            >= 1 => second,
            _ => CssValue.AreEqual(first, second)
                ? first
                : new CssPaletteMixValue(
                    CssColorInterpolation.Default,
                    first,
                    CssNumericValue.Create((1 - progress) * FullPercentage, CssUnit.Percentage),
                    second,
                    CssNumericValue.Create(progress * FullPercentage, CssUnit.Percentage)),
        };
    }

    // The word "italic" selects another font, so there is nothing between it and an angle.
    private static CssValue? MixFontStyles(CssValue first, CssValue second, ValueMixer mixer)
    {
        if (FindAngle(first) is not { } firstAngle || FindAngle(second) is not { } secondAngle || mixer.MixNumbers(firstAngle, secondAngle) is not CssNumericValue angle)
        {
            return null;
        }

        return angle.Number == 0
            ? CssKeywordValue.Create(CssValueKeyword.Normal)
            : new CssListValue(
                CssListSeparator.Space,
                [
                    CssKeywordValue.Create(CssValueKeyword.Oblique),
                    CssNumericValue.Create(double.Clamp(angle.Number, -MaximumAngle, MaximumAngle), CssUnit.Degree),
                ]);

        static CssNumericValue? FindAngle(CssValue value)
        {
            return value switch
            {
                CssKeywordValue { Keyword: CssValueKeyword.Normal } => CssNumericValue.Create(0, CssUnit.Degree),
                CssKeywordValue { Keyword: CssValueKeyword.Oblique } => CssNumericValue.Create(ObliqueAngle, CssUnit.Degree),
                CssListValue { Values: [_, var angle] } => CssNumericValue.Create(TransformFunctions.ToDegrees(angle), CssUnit.Degree),
                _ => null,
            };
        }
    }

    // How much of the brightness of a screen an image can use. The words have a weight in the
    // result.
    private static CssValue MixDynamicRanges(CssValue first, CssValue second, double progress)
    {
        if (progress <= 0 || CssValue.AreEqual(first, second))
        {
            return first;
        }

        if (progress >= 1)
        {
            return second;
        }

        ReadOnlySpan<CssValueKeyword> words = [CssValueKeyword.Standard, CssValueKeyword.Constrained, CssValueKeyword.NoLimit];
        var output = ImmutableArray.CreateBuilder<CssValue>(words.Length);
        foreach (var word in words)
        {
            var share = double.Lerp(FindShare(first, word), FindShare(second, word), progress);
            if (share > 0)
            {
                output.Add(new CssListValue(CssListSeparator.Space, [CssKeywordValue.Create(word), CssNumericValue.Create(share * FullPercentage, CssUnit.Percentage)]));
            }
        }

        return new CssFunctionValue(CssValueKeyword.DynamicRangeLimitMix, output.DrainToImmutable());

        // The percentages of a mixture do not have to add up to 100.
        static double FindShare(CssValue value, CssValueKeyword word)
        {
            if (value is not CssFunctionValue mixture)
            {
                return value is CssKeywordValue { Keyword: var keyword } && keyword == word
                    ? 1
                    : 0;
            }

            var share = 0.0;
            var total = 0.0;
            foreach (var argument in mixture.Arguments)
            {
                if (argument is CssListValue { Values: [var part, var percentage] })
                {
                    var weight = TransformFunctions.ToNumber(percentage);
                    share += FindShare(part, word) * weight;
                    total += weight;
                }
            }

            return total > 0
                ? share / total
                : 0;
        }
    }
}
