namespace HyperText.Css.ObjectModel;

/// <summary>The kinds of rules in a style sheet.</summary>
public enum StyleSheetRuleKind
{
    /// <summary>A rule with a selector, for example <c>p { color: red }</c>.</summary>
    Style,

    /// <summary>
    /// Declarations behind a nested rule or directly in a nested <c>@media</c>, for example
    /// <c>color: red</c> in <c>p { b { color: blue } color: red }</c>. They apply to the elements
    /// of the rule around them.
    /// </summary>
    NestedDeclarations,

    /// <summary>The rule <c>@import</c>, which refers to another style sheet.</summary>
    Import,

    /// <summary>The rule <c>@namespace</c>.</summary>
    Namespace,

    /// <summary>
    /// The rule <c>@media</c>, which contains rules for certain screens or for paper.
    /// </summary>
    Media,

    /// <summary>The rule <c>@supports</c>.</summary>
    Supports,

    /// <summary>The rule <c>@container</c>.</summary>
    Container,

    /// <summary>The rule <c>@starting-style</c>.</summary>
    StartingStyle,

    /// <summary>The rule <c>@scope</c>.</summary>
    Scope,

    /// <summary>The rule <c>@layer</c> with other rules in it.</summary>
    Layer,

    /// <summary>
    /// The rule <c>@layer</c> as a list such as <c>@layer reset, base;</c>, which only defines the
    /// order of layers.
    /// </summary>
    LayerOrder,

    /// <summary>The rule <c>@keyframes</c>, which contains the steps of an animation.</summary>
    Keyframes,

    /// <summary>A step of an animation, for example <c>50% { opacity: 0 }</c>.</summary>
    Keyframe,

    /// <summary>The rule <c>@page</c> for paper.</summary>
    Page,

    /// <summary>
    /// The content of a part of the edge of a page, for example <c>@top-left</c>.
    /// </summary>
    PageMargin,

    /// <summary>The rule <c>@font-face</c>.</summary>
    FontFace,

    /// <summary>The rule <c>@font-palette-values</c>.</summary>
    FontPaletteValues,

    /// <summary>
    /// The rule <c>@font-feature-values</c>. An application can only read and replace it as a
    /// whole.
    /// </summary>
    FontFeatureValues,

    /// <summary>The rule <c>@counter-style</c>.</summary>
    CounterStyle,

    /// <summary>The rule <c>@property</c>, which defines the type of a variable.</summary>
    Property,

    /// <summary>The rule <c>@position-try</c>.</summary>
    PositionTry,

    /// <summary>The rule <c>@view-transition</c>.</summary>
    ViewTransition,

    /// <summary>The rule <c>@function</c>.</summary>
    Function,

    /// <summary>The local variables and the result in a rule <c>@function</c>.</summary>
    FunctionDeclarations,
}
