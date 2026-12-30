using System.Collections.Generic;

namespace HyperText.Painting.Fonts.Web;

// The fonts of a style sheet with the same name
internal sealed class WebFontFamily
{
    // The fonts for the same styles belong together, because each of them can be for other characters.
    private readonly Dictionary<FontCapabilities, List<WebFont>> _groups = [];
    private FontCapabilities? _bounds;

    public void Add(WebFont font)
    {
        if (!_groups.TryGetValue(font.Capabilities, out var group))
        {
            group = [];
            _groups.Add(font.Capabilities, group);
        }

        group.Add(font);
        _bounds = _bounds?.Unite(font.Capabilities) ?? font.Capabilities;
    }

    // The fonts that are closest to a style. The last one is the most important.
    public List<WebFont> FindBest(FontRequest request)
    {
        var matcher = new FontMatcher(request, _bounds!.Value);
        FontCapabilities? best = null;
        foreach (var capabilities in _groups.Keys)
        {
            if (best is null || matcher.IsBetter(capabilities, best.Value))
            {
                best = capabilities;
            }
        }

        return _groups[best!.Value];
    }
}
