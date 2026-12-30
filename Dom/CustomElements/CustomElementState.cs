namespace HyperText.Dom.CustomElements;

// How far the creation of a custom element is.
internal enum CustomElementState
{
    // Nothing has happened yet, usually because the name does not have a definition.
    Undefined,

    // The factory reported an error. The element stays an ordinary one for good.
    Failed,

    // The factory is running.
    Precustomized,

    // The element has its behavior.
    Custom,
}
