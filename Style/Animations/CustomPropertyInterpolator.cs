using System;
using System.Collections.Immutable;
using System.Linq;
using HyperText.Css;
using HyperText.Css.Properties;
using HyperText.Css.Syntax;
using HyperText.Css.Values;
using HyperText.Style.CustomProperties;

namespace HyperText.Style.Animations;

// Finds the values between two texts of a custom property. The type of the property comes from its
// "@property" rule.
internal sealed class CustomPropertyInterpolator
{
    private const double Middle = 0.5;

    // The lengths of a custom property do not contain the zoom.
    private const float NoZoom = 1;

    private readonly CssSyntax _type;
    private readonly CssParserContext _context;
    private readonly int _maximumLength;

    private bool IsTransform => _type.Components.Any(static component => component.Type is CssSyntaxType.TransformFunction or CssSyntaxType.TransformList);

    public CustomPropertyInterpolator(CssSyntax type, CssParserContext context, int maximumLength)
    {
        _type = type;
        _context = context;
        _maximumLength = maximumLength;
    }

    // Whether the value changes evenly between both, and does not jump in the middle.
    public bool CanInterpolate(SubstitutedText? first, SubstitutedText? second)
    {
        return FindBetween(first, second, Middle) is not null;
    }

    public SubstitutedText? Interpolate(SubstitutedText? first, SubstitutedText? second, double progress)
    {
        var closest = progress < Middle
            ? first
            : second;
        return FindBetween(first, second, progress) ?? closest;
    }

    public SubstitutedText Combine(SubstitutedText underlying, SubstitutedText text, CssValueKeyword composition)
    {
        if (Read(underlying) is not { } underlyingValue || Read(text) is not { } value)
        {
            return text;
        }

        var result = IsTransform
            ? new PropertyInterpolator(CssPropertyId.Transform, _maximumLength, NoZoom).Combine(underlyingValue, value, composition)
            : ValueMixer.CreateSum(_maximumLength).Mix(underlyingValue, value);
        return CreateText(result, underlying, text) ?? text;
    }

    private static CssValue RoundNumbers(CssValue value)
    {
        return value switch
        {
            CssNumericValue number => CssNumericValue.Create(Math.Floor(number.Number + Middle), CssUnit.Integer),
            CssListValue list => new CssListValue(list.Separator, ImmutableArray.CreateRange(list.Values, RoundNumbers)),
            _ => value,
        };
    }

    private static SubstitutedText? CreateText(CssValue? value, SubstitutedText first, SubstitutedText second)
    {
        return value is null
            ? null
            : new SubstitutedText(value.ToString(), first.HasAttributeText || second.HasAttributeText);
    }

    private SubstitutedText? FindBetween(SubstitutedText? first, SubstitutedText? second, double progress)
    {
        if (first is null || second is null || Read(first) is not { } firstValue || Read(second) is not { } secondValue)
        {
            return null;
        }

        var mixer = ValueMixer.CreateBetween(progress, _maximumLength);
        if (IsTransform)
        {
            return CreateText(TransformMixer.Mix(firstValue, secondValue, mixer, NoZoom), first, second);
        }

        var value = mixer.Mix(firstValue, secondValue);
        var hasOnlyIntegers = _type.Components.All(static component => component.Type is CssSyntaxType.Integer);
        var usedValue = hasOnlyIntegers && value is not null
            ? RoundNumbers(value)
            : value;
        return CreateText(usedValue, first, second);
    }

    private CssValue? Read(SubstitutedText text)
    {
        return _type.IsUniversal
            ? null
            : CssValueReader.ReadSyntax(_type, text.Text, _context);
    }
}
