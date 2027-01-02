using System.Drawing;
using System.Numerics;
using HyperText.Painting;
using HyperText.Painting.Display;
using HyperText.Painting.Recoloring;

namespace HyperText.Ui.Common.Html;

// The colors for dark applications
public abstract partial class HtmlController
{
    internal static readonly Color DefaultDarkBackground = Color.FromArgb(0x1F, 0x1F, 0x1F);
    internal static readonly Color DefaultDarkText = Color.FromArgb(0xE8, 0xE8, 0xE8);

    internal ColorScheme ColorScheme
    {
        get;
        set => ChangeLook(ref field, value);
    }

    internal UnsupportedDarkMode UnsupportedDarkMode
    {
        get;
        set => ChangeLook(ref field, value);
    }

    internal Color DarkBackground
    {
        get;
        set => ChangeLook(ref field, value);
    } = DefaultDarkBackground;

    internal Color DarkText
    {
        get;
        set => ChangeLook(ref field, value);
    } = DefaultDarkText;

    /// <summary>
    /// Whether the document can have its own colors for dark applications, with the media feature
    /// <c>prefers-color-scheme</c>. If this is false, the document always has its light colors, and
    /// the control changes them for a dark application.
    /// </summary>
    protected virtual bool SupportsDarkDesigns => true;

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
