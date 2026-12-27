namespace Std.Html.Css.Selectors;

// All pseudo-elements that a page can use in Chromium.
internal enum CssPseudoElement : byte
{
    After,
    Backdrop,
    Before,
    Checkmark,
    Column,

    // "::cue()" with an argument. "::cue" alone counts as an inner element.
    Cue,
    DetailsContent,
    FileSelectorButton,
    FirstLetter,
    FirstLine,
    GrammarError,
    Highlight,

    // An element that the browser puts inside of another one, such as "::-webkit-slider-thumb". Every name that starts with
    // "-webkit-" is valid.
    InnerElement,
    InterestButton,
    Marker,
    Part,
    PermissionIcon,
    Picker,
    PickerIcon,
    Placeholder,
    ScrollButton,
    ScrollMarker,
    ScrollMarkerGroup,
    SearchText,
    Selection,
    SelectListbox,
    Slotted,
    SpellingError,
    TargetText,
    ViewTransition,
    ViewTransitionGroup,
    ViewTransitionGroupChildren,
    ViewTransitionImagePair,
    ViewTransitionNew,
    ViewTransitionOld,

    // The parts of a scroll bar.
    Resizer,
    Scrollbar,
    ScrollbarButton,
    ScrollbarCorner,
    ScrollbarThumb,
    ScrollbarTrack,
    ScrollbarTrackPiece,
}
