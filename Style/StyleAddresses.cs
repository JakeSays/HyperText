using Std.Html.Css.Values;
using Std.Html.Dom;
using Std.Html.Dom.Addresses;

namespace Std.Html.Style;

// The meaning of relative addresses in style sheets.
internal static class StyleAddresses
{
    // The result is null if the address is not valid.
    public static string? Resolve(Document document, CssUrlValue url)
    {
        // An address in a file relates to the file.
        return url.BaseAddress is null
            ? document.ResolveAddress(url.Address)?.Href
            : WebAddress.Parse(url.Address, WebAddress.Parse(url.BaseAddress))?.Href;
    }
}
