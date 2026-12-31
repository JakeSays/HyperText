namespace HyperText.Dom.CustomElements;

// Where the registry of an element comes from.
internal enum RegistrySource
{
    // The registry of the document counts. In a template, this is missing.
    Document,

    // Code or an attribute in the markup chose it. This can also be none at all.
    Own,

    // The markup says that a shadow tree gets its registry later. Until then, there is none, even
    // in another document.
    Waiting,
}
