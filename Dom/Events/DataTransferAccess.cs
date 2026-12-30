namespace HyperText.Dom.Events;

// What listeners can do with the content of a clipboard or drag event.
internal enum DataTransferAccess
{
    // Everything, while a copy or a drag starts.
    ReadWrite,

    // Only reading, after a drop or a paste.
    ReadOnly,

    // Only the types are visible, because the content is still on its way over the document.
    Protected,
}
