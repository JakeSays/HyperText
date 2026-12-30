namespace HyperText.Layout.Positions;

// How some characters of the document relate to those of the layout.
internal enum TextMapKind : byte
{
    // Each character is the same one, apart from its case.
    Identity,

    // The characters disappear, for example several spaces after another one.
    Collapsed,

    // The number of characters changes, for example when "ß" becomes "SS".
    Variable,
}
