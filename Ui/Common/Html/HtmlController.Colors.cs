using System.Drawing;
using System.Numerics;
using HyperText.Painting;
using HyperText.Painting.Display;
using HyperText.Painting.Recoloring;

namespace HyperText.Ui.Common.Html;

// The colors for dark applications
internal abstract partial class HtmlController
{
    public static readonly Color DefaultDarkBackground = Color.FromArgb(0x1F, 0x1F, 0x1F);
    public static readonly Color DefaultDarkText = Color.FromArgb(0xE8, 0xE8, 0xE8);

    public ColorScheme ColorScheme
    {
        get;
        set => ChangeLook(ref field, value);
    }

    public UnsupportedDarkMode UnsupportedDarkMode
    {
        get;
        set => ChangeLook(ref field, value);
    }

    public Color DarkBackground
    {
        get;
        set => ChangeLook(ref field, value);
    } = DefaultDarkBackground;

    public Color DarkText
    {
        get;
        set => ChangeLook(ref field, value);
    } = DefaultDarkText;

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
