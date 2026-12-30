using System;
using System.Collections.Generic;
using HarfBuzzSharp;
using HyperText.Css;
using HyperText.Css.Values;
using HyperText.Painting.Fonts.Files;

namespace HyperText.Painting.Fonts.Web;

// Chooses the values for the axes of a variable font.
internal sealed class AxisSelector
{
    private const uint WeightTag = 0x77676874;
    private const uint WidthTag = 0x77647468;
    private const uint SlantTag = 0x736C6E74;
    private const uint ItalicTag = 0x6974616C;
    private const uint OpticalSizeTag = 0x6F70737A;

    private readonly WebFontFile _file;
    private readonly FontCapabilities _capabilities;
    private readonly FontRequest _request;

    public SortedDictionary<uint, float> Axes { get; } = [];

    // Whether the font has bold letters of its own.
    public bool HasBold { get; private set; }

    public bool HasSlant { get; private set; }

    public AxisSelector(WebFontFile file, FontCapabilities capabilities, FontRequest request)
    {
        _file = file;
        _capabilities = capabilities;
        _request = request;
    }

    // Whether settings contain a value for one of the axes of the font.
    public bool ChangesAxis(CssValue? settings)
    {
        if (settings is not CssListValue list)
        {
            return false;
        }

        foreach (var item in list.Values)
        {
            if (item is CssFontSettingValue setting && _file.FindAxis(Tag.Parse(setting.Tag)) is not null)
            {
                return true;
            }
        }

        return false;
    }

    public void SelectStyle()
    {
        const float NormalWeight = 400;
        if (!_file.Instance.IsEmpty)
        {
            // The system has already chosen the style of an installed font.
            for (var i = 0; i < _file.Axes.Length; i++)
            {
                Axes[_file.Axes[i].Tag] = _file.Instance[i];
            }

            return;
        }

        if (_file.FindAxis(WeightTag) is { } weight)
        {
            Axes[WeightTag] = Limit(_request.Weight, _capabilities.Weight, weight);
            HasBold = _capabilities.Weight.IsAutomatic && weight.Maximum > NormalWeight;
        }

        if (_file.FindAxis(WidthTag) is { } width)
        {
            Axes[WidthTag] = Limit(_request.Width, _capabilities.Width, width);
        }

        // Only the word "italic" selects the different letters of this axis.
        var usesItalic = _request.IsItalic && _file.FindAxis(ItalicTag) is { Minimum: <= 1, Maximum: >= 1 };
        if (_file.FindAxis(ItalicTag) is not null)
        {
            Axes[ItalicTag] = usesItalic
                ? 1
                : 0;
            HasSlant = usesItalic;
        }

        if (_file.FindAxis(SlantTag) is { } slant)
        {
            SelectSlant(slant, usesItalic);
        }
    }

    // The values of a rule or of the property "font-variation-settings". Later calls replace the values of earlier ones.
    public void ApplySettings(CssValue? settings)
    {
        if (settings is not CssListValue list)
        {
            return;
        }

        foreach (var item in list.Values)
        {
            if (item is CssFontSettingValue setting && FontNumbers.Find(setting.Value) is { } value)
            {
                Axes[Tag.Parse(setting.Tag)] = value;
            }
        }
    }

    // Many fonts have simpler letters for small text.
    public void SelectOpticalSize(CssValueKeyword mode, float size)
    {
        if (mode is CssValueKeyword.Auto && _file.FindAxis(OpticalSizeTag) is not null)
        {
            Axes.TryAdd(OpticalSizeTag, size);
        }
    }

    // The range of the rule limits the value. If the rule does not have one, the range of the font does.
    private static float Limit(float value, FontRange range, FontAxis axis)
    {
        return range.IsAutomatic
            ? Math.Clamp(value, axis.Minimum, axis.Maximum)
            : range.Clamp(value);
    }

    // In font files, a positive number is a slant to the left, in contrast to CSS.
    private void SelectSlant(FontAxis axis, bool usesItalic)
    {
        if (usesItalic)
        {
            Axes[SlantTag] = axis.Default;
        }
        else if (_capabilities.Slant.IsAutomatic)
        {
            Axes[SlantTag] = Math.Clamp(-_request.Slant, axis.Minimum, axis.Maximum);
            HasSlant |= axis.Minimum < 0;
        }
        else
        {
            Axes[SlantTag] = -_capabilities.Slant.Clamp(_request.Slant);
        }
    }
}
