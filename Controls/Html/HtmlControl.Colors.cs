using System.Numerics;
using Avalonia;
using Avalonia.Media;
using HyperText.Painting;
using HyperText.Painting.Display;
using HyperText.Painting.Recoloring;

namespace HyperText.Controls.Html;

// The colors for dark applications
public abstract partial class HtmlControl
{
    private static readonly Color DefaultDarkBackground = Color.FromRgb(0x1F, 0x1F, 0x1F);
    private static readonly Color DefaultDarkText = Color.FromRgb(0xE8, 0xE8, 0xE8);

    /// <summary>Defines the property <see cref="ColorScheme" />.</summary>
    public static readonly StyledProperty<ColorScheme> ColorSchemeProperty =
        AvaloniaProperty.Register<HtmlControl, ColorScheme>(nameof(ColorScheme));

    /// <summary>Defines the property <see cref="UnsupportedDarkMode" />.</summary>
    public static readonly StyledProperty<UnsupportedDarkMode> UnsupportedDarkModeProperty =
        AvaloniaProperty.Register<HtmlControl, UnsupportedDarkMode>(nameof(UnsupportedDarkMode));

    /// <summary>Defines the property <see cref="DarkBackground" />.</summary>
    public static readonly StyledProperty<Color> DarkBackgroundProperty =
        AvaloniaProperty.Register<HtmlControl, Color>(nameof(DarkBackground), DefaultDarkBackground);

    /// <summary>Defines the property <see cref="DarkText" />.</summary>
    public static readonly StyledProperty<Color> DarkTextProperty =
        AvaloniaProperty.Register<HtmlControl, Color>(nameof(DarkText), DefaultDarkText);

    /// <summary>
    /// The colors that the user prefers. The default is <see cref="ColorScheme.Light" />.
    /// </summary>
    public ColorScheme ColorScheme
    {
        get => GetValue(ColorSchemeProperty);
        set => SetValue(ColorSchemeProperty, value);
    }

    /// <summary>
    /// What happens with a message that does not have a design for dark colors if
    /// <see cref="ColorScheme" /> is <see cref="ColorScheme.Dark" />. The default is
    /// <see cref="UnsupportedDarkMode.ShowAsDesigned" />.
    /// </summary>
    public UnsupportedDarkMode UnsupportedDarkMode
    {
        get => GetValue(UnsupportedDarkModeProperty);
        set => SetValue(UnsupportedDarkModeProperty, value);
    }

    /// <summary>
    /// The color that replaces white with <see cref="UnsupportedDarkMode.Recolor" />, for example
    /// the background of the application. The message then looks like a part of the window.
    /// </summary>
    public Color DarkBackground
    {
        get => GetValue(DarkBackgroundProperty);
        set => SetValue(DarkBackgroundProperty, value);
    }

    /// <summary>
    /// The color that replaces black with <see cref="UnsupportedDarkMode.Recolor" />.
    /// </summary>
    public Color DarkText
    {
        get => GetValue(DarkTextProperty);
        set => SetValue(DarkTextProperty, value);
    }

    // Whether the message can have a dark design of its own.
    private protected virtual bool SupportsDarkDesigns => true;

    private DarkPalette? CreatePalette()
    {
        return ColorScheme is ColorScheme.Dark && UnsupportedDarkMode is UnsupportedDarkMode.Recolor
            ? new DarkPalette(CreateOpaqueColor(DarkBackground), CreateOpaqueColor(DarkText))
            : null;
    }

    private static PaintColor CreateOpaqueColor(Color color)
    {
        const float Maximum = byte.MaxValue;
        return new PaintColor(new Vector3(color.R, color.G, color.B) / Maximum, 1);
    }
}
