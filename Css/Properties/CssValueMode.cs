namespace HyperText.Css.Properties;

// Where a value is. Some places are more tolerant than others.
internal enum CssValueMode : byte
{
    Standard,

    // A page whose document type is old or missing. For some properties, the unit of a length is
    // optional there.
    Quirks,

    // An attribute of an SVG element. All lengths can lack the unit.
    SvgAttribute,

    // The style sheet that every page has.
    BuiltIn,

    // The rule "@font-face".
    FontFace,

    // Other rules that do not apply to elements, such as "@counter-style".
    Descriptor,
}
