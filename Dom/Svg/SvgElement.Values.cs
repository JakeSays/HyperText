using System;
using System.Collections.Immutable;
using HyperText.Dom.Geometry;

namespace HyperText.Dom.Svg;

// The rules of the SVG standard for properties that show an attribute. The generated classes call
// these methods. Attributes are strings here, because the enum of HTML only contains a few of them.
public partial class SvgElement
{
    private const string TrueKeyword = "true";
    private const string FalseKeyword = "false";

    private protected string GetText(string attribute)
    {
        return FindText(attribute) ?? "";
    }

    private protected void SetText(string attribute, string value)
    {
        SetAttributeWithNamespace(null, attribute, value);
    }

    private protected void SetOptionalText(string attribute, string? value)
    {
        if (value is null)
        {
            RemoveAttributeWithNamespace(null, attribute);
        }
        else
        {
            SetText(attribute, value);
        }
    }

    private protected SvgLength GetLength(string attribute, SvgLength initialValue)
    {
        return FindText(attribute) is { } text
            ? SvgLength.Parse(text) ?? initialValue
            : initialValue;
    }

    private protected double GetNumber(string attribute, double initialValue)
    {
        return FindText(attribute) is { } text
            ? SvgValues.ParseNumber(text) ?? initialValue
            : initialValue;
    }

    private protected void SetNumber(string attribute, double value)
    {
        SetText(attribute, NumberRules.Format(SvgValues.RequireFinite(value)));
    }

    private protected int GetInteger(string attribute, int initialValue)
    {
        return FindText(attribute) is { } text
            ? SvgValues.ParseInteger(text) ?? initialValue
            : initialValue;
    }

    private protected void SetInteger(string attribute, int value)
    {
        SetText(attribute, NumberRules.Format(value));
    }

    // The next methods are for attributes with one or two numbers. A single one counts for both.
    private protected double GetFirstNumber(string attribute, double initialValue)
    {
        return GetNumbers(attribute) switch
        {
            [var both] => both,
            [var first, _] => first,
            _ => initialValue,
        };
    }

    private protected double GetSecondNumber(string attribute, double initialValue)
    {
        return GetNumbers(attribute) switch
        {
            [var both] => both,
            [_, var second] => second,
            _ => initialValue,
        };
    }

    private protected int GetFirstInteger(string attribute, int initialValue)
    {
        return (int)GetFirstNumber(attribute, initialValue);
    }

    private protected int GetSecondInteger(string attribute, int initialValue)
    {
        return (int)GetSecondNumber(attribute, initialValue);
    }

    private protected void SetFirstNumber(string attribute, double value, double initialValue)
    {
        SetNumbers(attribute, value, GetSecondNumber(attribute, initialValue));
    }

    private protected void SetSecondNumber(string attribute, double value, double initialValue)
    {
        SetNumbers(attribute, GetFirstNumber(attribute, initialValue), value);
    }

    private protected void SetNumbers(string attribute, double first, double second)
    {
        SetText(attribute, SvgValues.Join<double>([SvgValues.RequireFinite(first), SvgValues.RequireFinite(second)]));
    }

    private protected bool GetBoolean(string attribute)
    {
        return FindText(attribute) is TrueKeyword;
    }

    private protected void SetBoolean(string attribute, bool value)
    {
        var keyword = value
            ? TrueKeyword
            : FalseKeyword;
        SetText(attribute, keyword);
    }

    private protected TValue GetKeyword<TValue>(string attribute, SvgKeywordSet<TValue> keywords, TValue initialValue)
        where TValue : struct, Enum
    {
        return keywords.Find(FindText(attribute)) ?? initialValue;
    }

    private protected void SetKeyword<TValue>(string attribute, SvgKeywordSet<TValue> keywords, TValue value)
        where TValue : struct, Enum
    {
        SetText(attribute, keywords.GetKeyword(value));
    }

    private protected ImmutableArray<double> GetNumbers(string attribute)
    {
        return SvgValues.ParseNumbers(GetText(attribute)) ?? [];
    }

    private protected ImmutableArray<SvgLength> GetLengths(string attribute)
    {
        return SvgValues.ParseLengths(GetText(attribute)) ?? [];
    }

    private protected ImmutableArray<SvgTransform> GetTransforms(string attribute)
    {
        return SvgTransform.ParseList(GetText(attribute)) ?? [];
    }

    private protected ImmutableArray<DomPoint> GetPoints(string attribute)
    {
        return SvgValues.ParsePoints(GetText(attribute)) ?? [];
    }

    private protected ImmutableArray<string> GetWords(string attribute, char separator)
    {
        return FindText(attribute) is { } text
            ? SvgValues.ParseWords(text, separator)
            : [];
    }

    private protected DomRectangle? GetRectangle(string attribute)
    {
        return FindText(attribute) is { } text
            ? SvgValues.ParseRectangle(text)
            : null;
    }

    private protected SvgAspectRatio GetAspectRatio(string attribute)
    {
        return FindText(attribute) is { } text
            ? SvgAspectRatio.Parse(text) ?? default
            : default;
    }

    private string? FindText(string attribute)
    {
        return GetAttributeWithNamespace(null, attribute);
    }
}
