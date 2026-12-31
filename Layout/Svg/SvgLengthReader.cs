using System;
using System.Collections.Generic;
using System.Numerics;
using HyperText.Dom.Svg;
using HyperText.Style;
using HyperText.Style.Values;

namespace HyperText.Layout.Svg;

// Turns the lengths of one element into CSS pixels.
internal readonly struct SvgLengthReader
{
    private static readonly char[] Separators = [' ', '\t', '\r', '\n', '\f', ','];

    private readonly StyleEngine _styles;
    private readonly SvgElement _element;
    private readonly ComputedStyle _style;
    private readonly Vector2 _viewport;

    // The viewport is the size that percentages relate to.
    public SvgLengthReader(StyleEngine styles, SvgElement element, ComputedStyle style, Vector2 viewport)
    {
        _styles = styles;
        _element = element;
        _style = style;
        _viewport = viewport;
    }

    public float Resolve(StyleLength length, SvgAxis axis)
    {
        return SvgNode.Resolve(length, axis, _style.EffectiveZoom, _viewport);
    }

    public Vector2 Resolve(StyleLength x, StyleLength y)
    {
        return new Vector2(Resolve(x, SvgAxis.Horizontal), Resolve(y, SvgAxis.Vertical));
    }

    // The length of an attribute, or the default if it is missing or not valid. A default
    // percentage is from 0 to 100.
    public float Read(string attribute, SvgAxis axis, float defaultPercentage = 0)
    {
        return ReadText(FindText(attribute), axis, defaultPercentage);
    }

    // The same for a text that can come from another element
    public float ReadText(string? text, SvgAxis axis, float defaultPercentage = 0)
    {
        var length = text is null
            ? null
            : _styles.ReadSvgLength(_element, _style, text);
        return Resolve(length ?? StyleLength.CreatePercentage(defaultPercentage), axis);
    }

    // The same with a default that is not a percentage
    public float ReadPixels(string attribute, SvgAxis axis, float defaultPixels)
    {
        return FindText(attribute) is { } text && _styles.ReadSvgLength(_element, _style, text) is { } length
            ? Resolve(length, axis)
            : defaultPixels;
    }

    // The lengths of a list. After an error, the rest is ignored.
    public List<float> ReadList(string attribute, SvgAxis axis)
    {
        var values = new List<float>();
        if (FindText(attribute) is not { } text)
        {
            return values;
        }

        foreach (var word in text.Split(Separators, StringSplitOptions.RemoveEmptyEntries))
        {
            if (_styles.ReadSvgLength(_element, _style, word) is not { } length)
            {
                break;
            }

            values.Add(Resolve(length, axis));
        }

        return values;
    }

    public string? FindText(string attribute)
    {
        return _element.GetAttributeWithNamespace(null, attribute);
    }
}
