using System;
using System.Collections.Immutable;
using System.Numerics;
using HyperText.Css;
using HyperText.Css.Colors;
using HyperText.Css.Rules;
using HyperText.Css.Values;

namespace HyperText.Painting.Fonts.Web;

// Finds the colors for the property "font-palette". The style sheet can define palettes of its own.
internal sealed class FontPaletteSelector
{
    // The rules "@font-palette-values". The last one with a name wins.
    private readonly ImmutableArray<CssDescriptorRule> _rules;

    // For calculations and for the names of colors
    private readonly CssValueContext _context;

    public FontPaletteSelector(ImmutableArray<CssDescriptorRule> rules, CssValueContext context)
    {
        _rules = rules;
        _context = context;
    }

    // The result is null if the usual colors of the font apply.
    public ImmutableArray<uint>? FindColors(CssValue value, string family, FontPalettes palettes)
    {
        switch (value)
        {
            case CssKeywordValue { Keyword: CssValueKeyword.Light or CssValueKeyword.Dark } background:
                return palettes.FindForBackground(background.Keyword is CssValueKeyword.Dark) is { } index
                    ? palettes.GetColors(index)
                    : null;
            case CssIdentifierValue name:
                return FindRule(name.Name, family) is { } rule
                    ? ApplyRule(rule, palettes)
                    : null;
            case CssPaletteMixValue mix:
                return Mix(
                    mix,
                    FindColors(mix.First, family, palettes) ?? palettes.GetColors(0),
                    FindColors(mix.Second, family, palettes) ?? palettes.GetColors(0));
            default:
                return null;
        }
    }

    private CssDescriptorRule? FindRule(string name, string family)
    {
        for (var i = _rules.Length; i >= 1; i--)
        {
            if (_rules[i - 1].Name == name && IsForFamily(_rules[i - 1], family))
            {
                return _rules[i - 1];
            }
        }

        return null;
    }

    private static bool IsForFamily(CssDescriptorRule rule, string family)
    {
        if (rule.Find(CssDescriptor.FontFamily) is not CssListValue families)
        {
            return false;
        }

        foreach (var item in families.Values)
        {
            if (item is CssFontFamilyValue value && value.Name.Equals(family, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private ImmutableArray<uint> ApplyRule(CssDescriptorRule rule, FontPalettes palettes)
    {
        var index = rule.Find(CssDescriptor.BasePalette)?.Compute(_context) switch
        {
            CssKeywordValue background => palettes.FindForBackground(background.Keyword is CssValueKeyword.Dark) ?? 0,
            { } number => (int)(FontNumbers.Find(number) ?? 0),
            null => 0,
        };
        var colors = palettes.GetColors(index);
        if (rule.Find(CssDescriptor.OverrideColors) is not CssListValue changes)
        {
            return colors;
        }

        var result = colors.ToBuilder();
        foreach (var change in changes.Values)
        {
            if (change is CssPairValue pair
                && FontNumbers.Find(pair.First.Compute(_context)) is { } place
                && place < result.Count
                && CssColorComputer.FindColor(CssColorComputer.Compute(pair.Second, _context), null) is { } color)
            {
                result[(int)place] = ToNumber(color);
            }
        }

        return result.MoveToImmutable();
    }

    private static ImmutableArray<uint> Mix(CssPaletteMixValue mix, ImmutableArray<uint> first, ImmutableArray<uint> second)
    {
        var result = ImmutableArray.CreateBuilder<uint>(first.Length);
        for (var i = 0; i < first.Length; i++)
        {
            var colors = new CssColorMixValue(
                mix.Interpolation,
                new CssColorValue(ToColor(first[i])),
                mix.FirstPercentage,
                new CssColorValue(ToColor(second[i])),
                mix.SecondPercentage);
            result.Add(ToNumber(CssColorComputer.FindColor(colors, null)!.Value));
        }

        return result.MoveToImmutable();
    }

    // The order in a font file is blue, green, red and alpha.
    private static CssColor ToColor(uint number)
    {
        const int GreenShift = 16;
        const int RedShift = 8;
        const int BlueShift = 24;
        var channels = new Vector3((byte)(number >> RedShift), (byte)(number >> GreenShift), (byte)(number >> BlueShift)) / byte.MaxValue;
        return CssColor.Create(CssColorSpace.Srgb, channels.X, channels.Y, channels.Z, (byte)number / (double)byte.MaxValue);
    }

    private static uint ToNumber(CssColor color)
    {
        const int GreenShift = 16;
        const int RedShift = 8;
        const int BlueShift = 24;
        var channels = Vector3.Clamp(color.ToSrgb(), Vector3.Zero, Vector3.One) * byte.MaxValue;
        return ToByte(channels.Z) << BlueShift
            | ToByte(channels.Y) << GreenShift
            | ToByte(channels.X) << RedShift
            | ToByte(color.Alpha * byte.MaxValue);
    }

    private static uint ToByte(float value)
    {
        return (uint)MathF.Round(value);
    }
}
