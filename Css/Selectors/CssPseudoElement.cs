namespace HyperText.Css.Selectors;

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

    // An element that the browser puts inside of another one, such as "::-webkit-slider-thumb".
    // Every name that starts with "-webkit-" is valid.
    InnerElement,
    InterestButton,
    Marker,
    Part,
    PermissionIcon,
    Picker,
    PickerIcon,
    Placeholder,
    ScrollButton,

    // The four boxes for "::scroll-button()". A selector only contains the general element above,
    // with a direction as its argument.
    ScrollButtonBlockStart,
    ScrollButtonInlineStart,
    ScrollButtonInlineEnd,
    ScrollButtonBlockEnd,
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
