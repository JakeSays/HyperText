namespace HyperText.Css.Colors;

// Which colors a place supports.
internal enum CssColorRestriction : byte
{
    None,

    // The numbers must not depend on an element. Media queries and descriptors do not have one.
    WithoutElement,

    // The color must also be the same in every theme.
    Absolute,
}
