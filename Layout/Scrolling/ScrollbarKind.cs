namespace Std.Html.Layout.Scrolling;

// How the scroll bars of a page look
internal enum ScrollbarKind : byte
{
    // Nobody can scroll, for example on paper. Chrome also has this setting, for comparisons with pictures.
    Hidden,

    // Beside the content, which has less room because of them
    Standard,

    // On top of the content
    Overlay,
}
