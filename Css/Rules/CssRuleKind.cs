namespace HyperText.Css.Rules;

// The kinds of rules, and of the smaller parts that look like rules.
internal enum CssRuleKind : byte
{
    // Selectors with declarations.
    Style,

    // Declarations after a nested rule. They do not have selectors of their own.
    NestedDeclarations,

    Charset,
    Import,
    Namespace,

    // Rules that contain other rules.
    Media,
    Supports,
    Container,
    StartingStyle,
    Scope,

    // A layer with a block, or a list of layers that only defines the order.
    Layer,

    Keyframes,
    Keyframe,
    Page,

    // A part of the edge of a page, such as "@top-left".
    PageMargin,

    FontFace,
    FontPaletteValues,
    FontFeatureValues,

    // A group of features in "@font-feature-values", such as "@swash".
    FontFeatures,

    CounterStyle,
    Property,
    PositionTry,
    ViewTransition,
    Function,
}
