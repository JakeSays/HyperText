namespace Std.Html.Style.Environment;

// The device that shows the document, for media queries and units such as "vw". All sizes are in CSS pixels.
internal sealed class MediaEnvironment
{
    private const float DefaultWidth = 800;
    private const float DefaultHeight = 600;

    // The size of the control
    public float Width { get; }

    public float Height { get; }

    // The size of the screen
    public float DeviceWidth { get; }

    public float DeviceHeight { get; }

    // How many pixels of the screen one CSS pixel has.
    public float PixelRatio { get; }

    // Whether the user prefers dark colors.
    public bool IsDark { get; }

    // Whether the document is for paper.
    public bool IsPrint { get; }

    // Whether the user prefers fewer animations.
    public bool HasReducedMotion { get; }

    public MediaEnvironment(
        float width = DefaultWidth,
        float height = DefaultHeight,
        float? deviceWidth = null,
        float? deviceHeight = null,
        float pixelRatio = 1,
        bool isDark = false,
        bool isPrint = false,
        bool hasReducedMotion = false)
    {
        Width = width;
        Height = height;
        DeviceWidth = deviceWidth ?? width;
        DeviceHeight = deviceHeight ?? height;
        PixelRatio = pixelRatio;
        IsDark = isDark;
        IsPrint = isPrint;
        HasReducedMotion = hasReducedMotion;
    }

    // The same device for a user who prefers other colors
    public MediaEnvironment WithColorScheme(bool isDark)
    {
        return new MediaEnvironment(Width, Height, DeviceWidth, DeviceHeight, PixelRatio, isDark, IsPrint, HasReducedMotion);
    }
}
