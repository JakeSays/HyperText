namespace HyperText.Css.Selectors;

// All pseudo-classes that a page can use in Chromium.
internal enum CssPseudoClass : byte
{
    Active,
    ActiveViewTransition,
    ActiveViewTransitionType,

    // ":-webkit-any()", an older form of ":is()".
    Any,
    AnyLink,
    Autofill,
    Buffering,
    Checked,
    Current,

    // ":-internal-multi-select-focus", for the option that the arrow keys have gone to in a list
    // with several choices. Only the default style sheet can use it.
    CurrentOption,
    Default,
    Defined,
    Dir,
    Disabled,

    // ":-webkit-drag", while the user drags the element.
    Drag,
    Empty,
    Enabled,
    FirstChild,
    FirstOfType,
    Focus,
    FocusVisible,
    FocusWithin,
    Fullscreen,

    // ":-webkit-full-screen-ancestor"
    FullscreenAncestor,

    // ":-webkit-full-page-media", for a document that consists of a single image or video.
    FullPageMedia,
    Future,
    Has,

    // ":-internal-has-datalist", for a field with suggestions. Only the default style sheet can use
    // it.
    HasDataList,
    Host,
    HostContext,
    Hover,
    Indeterminate,
    InRange,
    InterestSource,
    InterestTarget,

    // States such as ":-internal-autofill-selected". They are valid in a page but only occur inside
    // of a browser.
    Internal,

    // ":-internal-shadow-host-has-non-auto-appearance", for a part of a field that the theme draws.
    // Only the default style sheet can use it.
    InThemedField,
    Invalid,
    Is,
    Lang,
    LastChild,
    LastOfType,
    Link,
    Modal,
    Muted,
    NavigationSource,
    Not,
    NthChild,
    NthLastChild,
    NthLastOfType,
    NthOfType,
    OnlyChild,
    OnlyOfType,
    Open,
    Optional,
    OutOfRange,
    Past,
    Paused,
    PermissionGranted,
    PictureInPicture,
    PlaceholderShown,
    Playing,
    PopoverOpen,
    ReadOnly,
    ReadWrite,
    Required,
    Root,
    Scope,
    Seeking,
    Stalled,
    State,
    Target,
    TargetAfter,
    TargetBefore,
    TargetCurrent,
    Unbounded,
    UserInvalid,
    UserValid,
    Valid,
    Visited,
    VolumeLocked,
    Where,
    XrOverlay,

    // The parts of a scroll bar.
    CornerPresent,
    Decrement,
    DoubleButton,
    End,
    Horizontal,
    Increment,
    NoButton,
    SingleButton,
    Start,
    Vertical,
    WindowInactive,
}
