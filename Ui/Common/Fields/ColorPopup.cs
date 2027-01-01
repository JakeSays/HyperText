using System;
using System.Collections.Immutable;
using System.Drawing;
using System.Globalization;
using HyperText.Css.Colors;
using HyperText.Painting.Display;
using HyperText.Style.Values;
using HyperText.Ui.Common.Html;
using HyperText.Ui.Common.Input;

namespace HyperText.Ui.Common.Fields;

// Lets the user choose a color: from a palette, with a slider for each channel, or as a hexadecimal
// number.
internal sealed class ColorPopup : FieldPopup
{
    // How many colors of the usual palette are in a row
    public const int PaletteWidth = 10;

    private readonly string _initialValue;

    // Any color of CSS. If the user has chosen it, the form is "#rrggbb" or "#rrggbbaa".
    public string Value { get; private set; }

    public bool AllowsTransparency { get; }

    // The colors that the user can choose with a click. Those of the document replace the usual
    // ones.
    public ImmutableArray<string> Palette { get; }

    public FieldLabels Labels { get; }

    // The value as the screen displays it
    public Color Color => FindColor(Value);

    // The value as a hexadecimal number
    public string Code => Format(Color);

    // The user has chosen another color. The popup stays open.
    public event EventHandler? ValueChanged;

    public ColorPopup(string value, bool allowsTransparency, ImmutableArray<string> suggestions, FieldLabels labels)
    {
        _initialValue = value;
        Value = value;
        AllowsTransparency = allowsTransparency;
        Labels = labels;
        Palette = suggestions.IsEmpty
            ? CreatePalette()
            : suggestions;
    }

    // Colors that a usual screen cannot display become the closest ones.
    public static Color FindColor(string value)
    {
        return FieldColors.Find(value) is { } color
            ? PaintColorConverter.Convert(PaintColor.Create(color))
            : Color.Black;
    }

    // The user has clicked a color of the palette.
    public void ChooseColor(string value)
    {
        Change(value);
        Close();
    }

    // The user has moved a slider.
    public void ChangeColor(Color color)
    {
        Change(Format(color));
    }

    // The user types a hexadecimal number. Until it is complete, nothing changes.
    public void ChangeCode(string code)
    {
        const int OpaqueDigitCount = 6;
        const int TransparentDigitCount = 8;
        var digits = code.Trim().TrimStart('#');
        var isComplete = digits.Length == OpaqueDigitCount || (AllowsTransparency && digits.Length == TransparentDigitCount);
        if (!isComplete || !uint.TryParse(digits, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out _))
        {
            return;
        }

        // A text box can also report the text that it got from this class. This must not replace a
        // color that is more precise than its number.
        var value = Format(FindColor($"#{digits}"));
        if (value != Code)
        {
            Change(value);
        }
    }

    // Processes the keys that close the popup. The Enter key belongs to a button if one has the
    // focus.
    public bool ProcessKey(InputKey key, bool isButton)
    {
        switch (key)
        {
            case InputKey.Escape:
                // The color from before returns.
                ChooseColor(_initialValue);
                return true;
            case InputKey.Enter when !isButton:
                Close();
                return true;
            default:
                return false;
        }
    }

    // A row of gray colors, and several rows with the colors of the rainbow
    private static ImmutableArray<string> CreatePalette()
    {
        const double FullCircle = 360;
        const double FirstLightness = 0.3;
        const double LightnessStep = 0.2;
        const int RainbowRowCount = 3;
        var colors = ImmutableArray.CreateBuilder<string>();
        for (var i = 0; i < PaletteWidth; i++)
        {
            colors.Add(CreateColor(0, 0, (double)i / (PaletteWidth - 1)));
        }

        for (var row = 0; row < RainbowRowCount; row++)
        {
            for (var i = 0; i < PaletteWidth; i++)
            {
                colors.Add(CreateColor(i * FullCircle / PaletteWidth, 1, FirstLightness + (row * LightnessStep)));
            }
        }

        return colors.DrainToImmutable();
    }

    private static string CreateColor(double hue, double saturation, double lightness)
    {
        var color = CssColor.Create(CssColorSpace.Hsl, hue, saturation, lightness, 1);
        return Format(PaintColorConverter.Convert(PaintColor.Create(color)));
    }

    private static string Format(Color color)
    {
        var digits = $"#{color.R:x2}{color.G:x2}{color.B:x2}";
        return color.A == byte.MaxValue
            ? digits
            : $"{digits}{color.A:x2}";
    }

    private void Change(string value)
    {
        if (value != Value)
        {
            Value = value;
            ValueChanged?.Invoke(this, EventArgs.Empty);
        }
    }
}
