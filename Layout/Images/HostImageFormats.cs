using HyperText.Style.Images;

namespace HyperText.Layout.Images;

// The formats that the application can draw. If the host is missing, these are all formats whose
// size we can find.
internal sealed class HostImageFormats : ImageFormats
{
    private readonly LayoutEngineHost? _host;

    public HostImageFormats(LayoutEngineHost? host)
        : base(static () => true)
    {
        _host = host;
    }

    // If the type is missing, the image could have any format. The host only gets the name, and not
    // the parameters after it.
    public override bool Supports(string? mediaType)
    {
        var name = mediaType?.Split(';')[0].Trim().ToLowerInvariant();
        return _host is null || string.IsNullOrEmpty(name)
            ? base.Supports(name)
            : _host.SupportsSafely(name);
    }
}
