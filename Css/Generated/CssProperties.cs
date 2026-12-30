// CodeGenerator produced this file from CssLonghands.txt. Change that file and run the tool again.

using System;
using System.Collections.Immutable;
using HyperText.Css.Properties;

namespace HyperText.Css;

internal static class CssProperties
{
    public const int Count = 607;
    public const int MaximumNameLength = 39;
    public const CssPropertyId FirstLonghand = CssPropertyId.WebkitBorderHorizontalSpacing;
    public const CssPropertyId FirstShorthand = CssPropertyId.WebkitColumnBreakAfter;

    private static readonly ImmutableArray<string> Names =
    [
        "",
        "all",
        "-webkit-border-horizontal-spacing",
        "-webkit-border-image",
        "-webkit-border-vertical-spacing",
        "-webkit-box-align",
        "-webkit-box-decoration-break",
        "-webkit-box-direction",
        "-webkit-box-flex",
        "-webkit-box-ordinal-group",
        "-webkit-box-orient",
        "-webkit-box-pack",
        "-webkit-box-reflect",
        "-webkit-font-smoothing",
        "-webkit-line-break",
        "-webkit-line-clamp",
        "-webkit-locale",
        "-webkit-mask-box-image-outset",
        "-webkit-mask-box-image-repeat",
        "-webkit-mask-box-image-slice",
        "-webkit-mask-box-image-source",
        "-webkit-mask-box-image-width",
        "-webkit-mask-position-x",
        "-webkit-mask-position-y",
        "-webkit-perspective-origin-x",
        "-webkit-perspective-origin-y",
        "-webkit-rtl-ordering",
        "-webkit-ruby-position",
        "-webkit-tap-highlight-color",
        "-webkit-text-combine",
        "-webkit-text-decorations-in-effect",
        "-webkit-text-fill-color",
        "-webkit-text-orientation",
        "-webkit-text-security",
        "-webkit-text-stroke-color",
        "-webkit-text-stroke-width",
        "-webkit-transform-origin-x",
        "-webkit-transform-origin-y",
        "-webkit-transform-origin-z",
        "-webkit-user-drag",
        "-webkit-user-modify",
        "-webkit-writing-mode",
        "accent-color",
        "align-content",
        "align-items",
        "align-self",
        "alignment-baseline",
        "anchor-name",
        "anchor-scope",
        "animation-composition",
        "animation-delay",
        "animation-direction",
        "animation-duration",
        "animation-fill-mode",
        "animation-iteration-count",
        "animation-name",
        "animation-play-state",
        "animation-range-end",
        "animation-range-start",
        "animation-timeline",
        "animation-timing-function",
        "animation-trigger",
        "app-region",
        "appearance",
        "aspect-ratio",
        "backdrop-filter",
        "backface-visibility",
        "background-attachment",
        "background-blend-mode",
        "background-clip",
        "background-color",
        "background-image",
        "background-origin",
        "background-position-x",
        "background-position-y",
        "background-repeat",
        "background-size",
        "baseline-shift",
        "baseline-source",
        "block-size",
        "border-block-end-color",
        "border-block-end-style",
        "border-block-end-width",
        "border-block-start-color",
        "border-block-start-style",
        "border-block-start-width",
        "border-bottom-color",
        "border-bottom-left-radius",
        "border-bottom-right-radius",
        "border-bottom-style",
        "border-bottom-width",
        "border-collapse",
        "border-end-end-radius",
        "border-end-start-radius",
        "border-image-outset",
        "border-image-repeat",
        "border-image-slice",
        "border-image-source",
        "border-image-width",
        "border-inline-end-color",
        "border-inline-end-style",
        "border-inline-end-width",
        "border-inline-start-color",
        "border-inline-start-style",
        "border-inline-start-width",
        "border-left-color",
        "border-left-style",
        "border-left-width",
        "border-right-color",
        "border-right-style",
        "border-right-width",
        "border-shape",
        "border-start-end-radius",
        "border-start-start-radius",
        "border-top-color",
        "border-top-left-radius",
        "border-top-right-radius",
        "border-top-style",
        "border-top-width",
        "bottom",
        "box-decoration-break",
        "box-shadow",
        "box-sizing",
        "break-after",
        "break-before",
        "break-inside",
        "buffered-rendering",
        "caption-side",
        "caret-animation",
        "caret-color",
        "caret-shape",
        "clear",
        "clip",
        "clip-path",
        "clip-rule",
        "color",
        "color-interpolation",
        "color-interpolation-filters",
        "color-rendering",
        "color-scheme",
        "column-count",
        "column-fill",
        "column-gap",
        "column-height",
        "column-rule-break",
        "column-rule-color",
        "column-rule-inset-cap-end",
        "column-rule-inset-cap-start",
        "column-rule-inset-junction-end",
        "column-rule-inset-junction-start",
        "column-rule-style",
        "column-rule-visibility-items",
        "column-rule-width",
        "column-span",
        "column-width",
        "column-wrap",
        "contain",
        "contain-intrinsic-block-size",
        "contain-intrinsic-height",
        "contain-intrinsic-inline-size",
        "contain-intrinsic-width",
        "container-name",
        "container-type",
        "content",
        "content-visibility",
        "corner-bottom-left-shape",
        "corner-bottom-right-shape",
        "corner-end-end-shape",
        "corner-end-start-shape",
        "corner-start-end-shape",
        "corner-start-start-shape",
        "corner-top-left-shape",
        "corner-top-right-shape",
        "counter-increment",
        "counter-reset",
        "counter-set",
        "cursor",
        "cx",
        "cy",
        "d",
        "direction",
        "display",
        "dominant-baseline",
        "dynamic-range-limit",
        "empty-cells",
        "field-sizing",
        "fill",
        "fill-opacity",
        "fill-rule",
        "filter",
        "flex-basis",
        "flex-direction",
        "flex-grow",
        "flex-line-count",
        "flex-shrink",
        "flex-wrap",
        "float",
        "flood-color",
        "flood-opacity",
        "font-family",
        "font-feature-settings",
        "font-kerning",
        "font-language-override",
        "font-optical-sizing",
        "font-palette",
        "font-size",
        "font-size-adjust",
        "font-stretch",
        "font-style",
        "font-synthesis-small-caps",
        "font-synthesis-style",
        "font-synthesis-weight",
        "font-variant-alternates",
        "font-variant-caps",
        "font-variant-east-asian",
        "font-variant-emoji",
        "font-variant-ligatures",
        "font-variant-numeric",
        "font-variant-position",
        "font-variation-settings",
        "font-weight",
        "forced-color-adjust",
        "frame-sizing",
        "grid-auto-columns",
        "grid-auto-flow",
        "grid-auto-rows",
        "grid-column-end",
        "grid-column-start",
        "grid-row-end",
        "grid-row-start",
        "grid-template-areas",
        "grid-template-columns",
        "grid-template-rows",
        "height",
        "hyphenate-character",
        "hyphenate-limit-chars",
        "hyphens",
        "image-orientation",
        "image-rendering",
        "initial-letter",
        "inline-size",
        "inset-block-end",
        "inset-block-start",
        "inset-inline-end",
        "inset-inline-start",
        "interactivity",
        "interest-delay-end",
        "interest-delay-start",
        "interpolate-size",
        "isolation",
        "justify-content",
        "justify-items",
        "justify-self",
        "left",
        "letter-spacing",
        "lighting-color",
        "line-break",
        "line-height",
        "list-style-image",
        "list-style-position",
        "list-style-type",
        "margin-block-end",
        "margin-block-start",
        "margin-bottom",
        "margin-inline-end",
        "margin-inline-start",
        "margin-left",
        "margin-right",
        "margin-top",
        "margin-trim",
        "marker-end",
        "marker-mid",
        "marker-start",
        "mask-clip",
        "mask-composite",
        "mask-image",
        "mask-mode",
        "mask-origin",
        "mask-repeat",
        "mask-size",
        "mask-type",
        "math-depth",
        "math-shift",
        "math-style",
        "max-block-size",
        "max-height",
        "max-inline-size",
        "max-width",
        "min-block-size",
        "min-height",
        "min-inline-size",
        "min-width",
        "mix-blend-mode",
        "object-fit",
        "object-position",
        "object-view-box",
        "offset-anchor",
        "offset-distance",
        "offset-path",
        "offset-position",
        "offset-rotate",
        "opacity",
        "order",
        "orphans",
        "outline-color",
        "outline-offset",
        "outline-style",
        "outline-width",
        "overflow-anchor",
        "overflow-block",
        "overflow-clip-margin",
        "overflow-inline",
        "overflow-wrap",
        "overflow-x",
        "overflow-y",
        "overlay",
        "overscroll-behavior-block",
        "overscroll-behavior-inline",
        "overscroll-behavior-x",
        "overscroll-behavior-y",
        "padding-block-end",
        "padding-block-start",
        "padding-bottom",
        "padding-inline-end",
        "padding-inline-start",
        "padding-left",
        "padding-right",
        "padding-top",
        "page",
        "page-margin-safety",
        "page-orientation",
        "paint-order",
        "perspective",
        "perspective-origin",
        "pointer-events",
        "position",
        "position-anchor",
        "position-area",
        "position-try-fallbacks",
        "position-try-order",
        "position-visibility",
        "print-color-adjust",
        "quotes",
        "r",
        "reading-flow",
        "reading-order",
        "resize",
        "right",
        "rotate",
        "row-gap",
        "row-rule-break",
        "row-rule-color",
        "row-rule-inset-cap-end",
        "row-rule-inset-cap-start",
        "row-rule-inset-junction-end",
        "row-rule-inset-junction-start",
        "row-rule-style",
        "row-rule-visibility-items",
        "row-rule-width",
        "ruby-align",
        "ruby-overhang",
        "ruby-position",
        "rule-overlap",
        "rx",
        "ry",
        "scale",
        "scroll-axis-lock",
        "scroll-behavior",
        "scroll-initial-target",
        "scroll-margin-block-end",
        "scroll-margin-block-start",
        "scroll-margin-bottom",
        "scroll-margin-inline-end",
        "scroll-margin-inline-start",
        "scroll-margin-left",
        "scroll-margin-right",
        "scroll-margin-top",
        "scroll-marker-group",
        "scroll-padding-block-end",
        "scroll-padding-block-start",
        "scroll-padding-bottom",
        "scroll-padding-inline-end",
        "scroll-padding-inline-start",
        "scroll-padding-left",
        "scroll-padding-right",
        "scroll-padding-top",
        "scroll-snap-align",
        "scroll-snap-stop",
        "scroll-snap-type",
        "scroll-target-group",
        "scroll-timeline-axis",
        "scroll-timeline-name",
        "scrollbar-color",
        "scrollbar-gutter",
        "scrollbar-width",
        "shape-image-threshold",
        "shape-margin",
        "shape-outside",
        "shape-rendering",
        "size",
        "speak",
        "stop-color",
        "stop-opacity",
        "stroke",
        "stroke-dasharray",
        "stroke-dashoffset",
        "stroke-linecap",
        "stroke-linejoin",
        "stroke-miterlimit",
        "stroke-opacity",
        "stroke-width",
        "tab-size",
        "table-layout",
        "text-align",
        "text-align-last",
        "text-anchor",
        "text-autospace",
        "text-box-edge",
        "text-box-trim",
        "text-combine-upright",
        "text-decoration-color",
        "text-decoration-inset",
        "text-decoration-line",
        "text-decoration-skip-ink",
        "text-decoration-style",
        "text-decoration-thickness",
        "text-emphasis-color",
        "text-emphasis-position",
        "text-emphasis-style",
        "text-fit",
        "text-indent",
        "text-justify",
        "text-orientation",
        "text-overflow",
        "text-rendering",
        "text-shadow",
        "text-size-adjust",
        "text-spacing-trim",
        "text-transform",
        "text-underline-offset",
        "text-underline-position",
        "text-wrap-mode",
        "text-wrap-style",
        "timeline-scope",
        "timeline-trigger-activation-range-end",
        "timeline-trigger-activation-range-start",
        "timeline-trigger-active-range-end",
        "timeline-trigger-active-range-start",
        "timeline-trigger-name",
        "timeline-trigger-source",
        "top",
        "touch-action",
        "transform",
        "transform-box",
        "transform-origin",
        "transform-style",
        "transition-behavior",
        "transition-delay",
        "transition-duration",
        "transition-property",
        "transition-timing-function",
        "translate",
        "trigger-scope",
        "unicode-bidi",
        "user-select",
        "vector-effect",
        "vertical-align",
        "view-timeline-axis",
        "view-timeline-inset",
        "view-timeline-name",
        "view-transition-class",
        "view-transition-group",
        "view-transition-name",
        "view-transition-scope",
        "visibility",
        "white-space-collapse",
        "widows",
        "width",
        "will-change",
        "window-drag",
        "word-break",
        "word-spacing",
        "writing-mode",
        "x",
        "y",
        "z-index",
        "zoom",
        "-webkit-column-break-after",
        "-webkit-column-break-before",
        "-webkit-column-break-inside",
        "-webkit-mask-box-image",
        "-webkit-text-stroke",
        "animation",
        "animation-range",
        "background",
        "background-position",
        "border",
        "border-block",
        "border-block-color",
        "border-block-end",
        "border-block-start",
        "border-block-style",
        "border-block-width",
        "border-bottom",
        "border-color",
        "border-image",
        "border-inline",
        "border-inline-color",
        "border-inline-end",
        "border-inline-start",
        "border-inline-style",
        "border-inline-width",
        "border-left",
        "border-radius",
        "border-right",
        "border-spacing",
        "border-style",
        "border-top",
        "border-width",
        "column-rule",
        "column-rule-inset",
        "column-rule-inset-cap",
        "column-rule-inset-end",
        "column-rule-inset-junction",
        "column-rule-inset-start",
        "columns",
        "contain-intrinsic-size",
        "container",
        "corner-block-end-shape",
        "corner-block-start-shape",
        "corner-bottom-shape",
        "corner-inline-end-shape",
        "corner-inline-start-shape",
        "corner-left-shape",
        "corner-right-shape",
        "corner-shape",
        "corner-top-shape",
        "flex",
        "flex-flow",
        "font",
        "font-synthesis",
        "font-variant",
        "gap",
        "grid",
        "grid-area",
        "grid-column",
        "grid-row",
        "grid-template",
        "inset",
        "inset-block",
        "inset-inline",
        "interest-delay",
        "list-style",
        "margin",
        "margin-block",
        "margin-inline",
        "marker",
        "mask",
        "mask-position",
        "offset",
        "outline",
        "overflow",
        "overscroll-behavior",
        "padding",
        "padding-block",
        "padding-inline",
        "page-break-after",
        "page-break-before",
        "page-break-inside",
        "place-content",
        "place-items",
        "place-self",
        "position-try",
        "row-rule",
        "row-rule-inset",
        "row-rule-inset-cap",
        "row-rule-inset-end",
        "row-rule-inset-junction",
        "row-rule-inset-start",
        "rule",
        "rule-break",
        "rule-color",
        "rule-inset",
        "rule-inset-cap",
        "rule-inset-end",
        "rule-inset-junction",
        "rule-inset-start",
        "rule-style",
        "rule-visibility-items",
        "rule-width",
        "scroll-margin",
        "scroll-margin-block",
        "scroll-margin-inline",
        "scroll-padding",
        "scroll-padding-block",
        "scroll-padding-inline",
        "scroll-timeline",
        "text-box",
        "text-decoration",
        "text-emphasis",
        "text-wrap",
        "timeline-trigger",
        "timeline-trigger-activation-range",
        "timeline-trigger-active-range",
        "transition",
        "view-timeline",
        "white-space",
    ];

    private static readonly ImmutableArray<CssPropertyTraits> Traits =
    [
        CssPropertyTraits.Inherited | CssPropertyTraits.FirstLetter,
        CssPropertyTraits.NotInAll | CssPropertyTraits.FirstLetter,
        CssPropertyTraits.Inherited | CssPropertyTraits.FirstLetter,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.CurrentColor,
        CssPropertyTraits.Inherited | CssPropertyTraits.FirstLetter | CssPropertyTraits.FirstLine,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.Inherited,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.CurrentColor,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.NotInAll,
        CssPropertyTraits.NotInAll,
        CssPropertyTraits.Inherited,
        CssPropertyTraits.Inherited,
        CssPropertyTraits.Inherited | CssPropertyTraits.CurrentColor,
        CssPropertyTraits.Inherited,
        CssPropertyTraits.Inherited,
        CssPropertyTraits.Inherited,
        CssPropertyTraits.Inherited | CssPropertyTraits.Marker,
        CssPropertyTraits.Inherited,
        CssPropertyTraits.Inherited | CssPropertyTraits.CurrentColor,
        CssPropertyTraits.Inherited,
        CssPropertyTraits.NotInAll,
        CssPropertyTraits.NotInAll,
        CssPropertyTraits.NotInAll,
        CssPropertyTraits.None,
        CssPropertyTraits.Inherited | CssPropertyTraits.NotInAll,
        CssPropertyTraits.Inherited,
        CssPropertyTraits.Inherited | CssPropertyTraits.CurrentColor,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.InPositionTry,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.Marker,
        CssPropertyTraits.NotInKeyframes | CssPropertyTraits.Marker,
        CssPropertyTraits.NotInKeyframes | CssPropertyTraits.Marker,
        CssPropertyTraits.NotInKeyframes | CssPropertyTraits.Marker,
        CssPropertyTraits.NotInKeyframes | CssPropertyTraits.Marker,
        CssPropertyTraits.NotInKeyframes | CssPropertyTraits.Marker,
        CssPropertyTraits.NotInKeyframes | CssPropertyTraits.Marker,
        CssPropertyTraits.NotInKeyframes | CssPropertyTraits.Marker,
        CssPropertyTraits.NotInKeyframes | CssPropertyTraits.Marker,
        CssPropertyTraits.NotInKeyframes | CssPropertyTraits.Marker,
        CssPropertyTraits.Marker,
        CssPropertyTraits.Marker,
        CssPropertyTraits.Marker,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.CurrentColor,
        CssPropertyTraits.None,
        CssPropertyTraits.FirstLetter | CssPropertyTraits.FirstLine | CssPropertyTraits.Cue | CssPropertyTraits.Page,
        CssPropertyTraits.FirstLetter | CssPropertyTraits.FirstLine | CssPropertyTraits.Page,
        CssPropertyTraits.FirstLetter | CssPropertyTraits.FirstLine | CssPropertyTraits.Cue | CssPropertyTraits.Page,
        CssPropertyTraits.CurrentColor | CssPropertyTraits.FirstLetter | CssPropertyTraits.FirstLine | CssPropertyTraits.Cue | CssPropertyTraits.Highlight | CssPropertyTraits.Page,
        CssPropertyTraits.CurrentColor | CssPropertyTraits.FirstLetter | CssPropertyTraits.FirstLine | CssPropertyTraits.Cue | CssPropertyTraits.Page,
        CssPropertyTraits.FirstLetter | CssPropertyTraits.FirstLine | CssPropertyTraits.Cue | CssPropertyTraits.Page,
        CssPropertyTraits.FirstLetter | CssPropertyTraits.FirstLine | CssPropertyTraits.Cue | CssPropertyTraits.Page,
        CssPropertyTraits.FirstLetter | CssPropertyTraits.FirstLine | CssPropertyTraits.Cue | CssPropertyTraits.Page,
        CssPropertyTraits.FirstLetter | CssPropertyTraits.FirstLine | CssPropertyTraits.Cue | CssPropertyTraits.Page,
        CssPropertyTraits.FirstLetter | CssPropertyTraits.FirstLine | CssPropertyTraits.Cue | CssPropertyTraits.Page,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.InPositionTry | CssPropertyTraits.Page,
        CssPropertyTraits.FirstLetter | CssPropertyTraits.Page,
        CssPropertyTraits.FirstLetter | CssPropertyTraits.Page,
        CssPropertyTraits.FirstLetter | CssPropertyTraits.Page,
        CssPropertyTraits.FirstLetter | CssPropertyTraits.Page,
        CssPropertyTraits.FirstLetter | CssPropertyTraits.Page,
        CssPropertyTraits.FirstLetter | CssPropertyTraits.Page,
        CssPropertyTraits.CurrentColor | CssPropertyTraits.FirstLetter | CssPropertyTraits.Page,
        CssPropertyTraits.FirstLetter | CssPropertyTraits.Page,
        CssPropertyTraits.FirstLetter | CssPropertyTraits.Page,
        CssPropertyTraits.FirstLetter | CssPropertyTraits.Page,
        CssPropertyTraits.FirstLetter | CssPropertyTraits.Page,
        CssPropertyTraits.Inherited,
        CssPropertyTraits.FirstLetter | CssPropertyTraits.Page,
        CssPropertyTraits.FirstLetter | CssPropertyTraits.Page,
        CssPropertyTraits.FirstLetter,
        CssPropertyTraits.FirstLetter,
        CssPropertyTraits.FirstLetter,
        CssPropertyTraits.CurrentColor | CssPropertyTraits.FirstLetter,
        CssPropertyTraits.FirstLetter,
        CssPropertyTraits.FirstLetter | CssPropertyTraits.Page,
        CssPropertyTraits.FirstLetter | CssPropertyTraits.Page,
        CssPropertyTraits.FirstLetter | CssPropertyTraits.Page,
        CssPropertyTraits.FirstLetter | CssPropertyTraits.Page,
        CssPropertyTraits.FirstLetter | CssPropertyTraits.Page,
        CssPropertyTraits.FirstLetter | CssPropertyTraits.Page,
        CssPropertyTraits.CurrentColor | CssPropertyTraits.FirstLetter | CssPropertyTraits.Page,
        CssPropertyTraits.FirstLetter | CssPropertyTraits.Page,
        CssPropertyTraits.FirstLetter | CssPropertyTraits.Page,
        CssPropertyTraits.CurrentColor | CssPropertyTraits.FirstLetter | CssPropertyTraits.Page,
        CssPropertyTraits.FirstLetter | CssPropertyTraits.Page,
        CssPropertyTraits.FirstLetter | CssPropertyTraits.Page,
        CssPropertyTraits.None,
        CssPropertyTraits.FirstLetter | CssPropertyTraits.Page,
        CssPropertyTraits.FirstLetter | CssPropertyTraits.Page,
        CssPropertyTraits.CurrentColor | CssPropertyTraits.FirstLetter | CssPropertyTraits.Page,
        CssPropertyTraits.FirstLetter | CssPropertyTraits.Page,
        CssPropertyTraits.FirstLetter | CssPropertyTraits.Page,
        CssPropertyTraits.FirstLetter | CssPropertyTraits.Page,
        CssPropertyTraits.FirstLetter | CssPropertyTraits.Page,
        CssPropertyTraits.InPositionTry,
        CssPropertyTraits.None,
        CssPropertyTraits.CurrentColor | CssPropertyTraits.FirstLetter | CssPropertyTraits.FirstLine,
        CssPropertyTraits.Page,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.Inherited,
        CssPropertyTraits.Inherited,
        CssPropertyTraits.Inherited | CssPropertyTraits.CurrentColor,
        CssPropertyTraits.Inherited,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.Inherited,
        CssPropertyTraits.Inherited | CssPropertyTraits.FirstLetter | CssPropertyTraits.FirstLine | CssPropertyTraits.Marker | CssPropertyTraits.Cue | CssPropertyTraits.Highlight | CssPropertyTraits.Page,
        CssPropertyTraits.Inherited,
        CssPropertyTraits.Inherited,
        CssPropertyTraits.Inherited,
        CssPropertyTraits.Inherited,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.CurrentColor,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.Marker | CssPropertyTraits.Page,
        CssPropertyTraits.None,
        CssPropertyTraits.FirstLetter | CssPropertyTraits.Page,
        CssPropertyTraits.FirstLetter | CssPropertyTraits.Page,
        CssPropertyTraits.FirstLetter | CssPropertyTraits.Page,
        CssPropertyTraits.FirstLetter | CssPropertyTraits.Page,
        CssPropertyTraits.FirstLetter | CssPropertyTraits.Page,
        CssPropertyTraits.FirstLetter | CssPropertyTraits.Page,
        CssPropertyTraits.FirstLetter | CssPropertyTraits.Page,
        CssPropertyTraits.FirstLetter | CssPropertyTraits.Page,
        CssPropertyTraits.Page,
        CssPropertyTraits.Page,
        CssPropertyTraits.Page,
        CssPropertyTraits.Inherited | CssPropertyTraits.Marker,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.Inherited | CssPropertyTraits.NotInAll | CssPropertyTraits.Marker | CssPropertyTraits.Page,
        CssPropertyTraits.None,
        CssPropertyTraits.Inherited,
        CssPropertyTraits.Inherited,
        CssPropertyTraits.Inherited,
        CssPropertyTraits.None,
        CssPropertyTraits.Inherited | CssPropertyTraits.CurrentColor | CssPropertyTraits.Highlight,
        CssPropertyTraits.Inherited,
        CssPropertyTraits.Inherited,
        CssPropertyTraits.CurrentColor,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.FirstLetter,
        CssPropertyTraits.CurrentColor,
        CssPropertyTraits.None,
        CssPropertyTraits.Inherited | CssPropertyTraits.FirstLetter | CssPropertyTraits.FirstLine | CssPropertyTraits.Marker | CssPropertyTraits.Cue | CssPropertyTraits.Page,
        CssPropertyTraits.Inherited | CssPropertyTraits.FirstLetter | CssPropertyTraits.FirstLine | CssPropertyTraits.Marker,
        CssPropertyTraits.Inherited | CssPropertyTraits.FirstLetter | CssPropertyTraits.FirstLine | CssPropertyTraits.Marker | CssPropertyTraits.Page,
        CssPropertyTraits.Inherited,
        CssPropertyTraits.Inherited | CssPropertyTraits.FirstLetter | CssPropertyTraits.FirstLine | CssPropertyTraits.Marker | CssPropertyTraits.Page,
        CssPropertyTraits.Inherited | CssPropertyTraits.FirstLetter | CssPropertyTraits.FirstLine | CssPropertyTraits.Marker | CssPropertyTraits.Page,
        CssPropertyTraits.Inherited | CssPropertyTraits.FirstLetter | CssPropertyTraits.FirstLine | CssPropertyTraits.Marker | CssPropertyTraits.Cue | CssPropertyTraits.Page,
        CssPropertyTraits.Inherited | CssPropertyTraits.FirstLetter | CssPropertyTraits.FirstLine | CssPropertyTraits.Marker | CssPropertyTraits.Page,
        CssPropertyTraits.Inherited | CssPropertyTraits.FirstLetter | CssPropertyTraits.FirstLine | CssPropertyTraits.Marker | CssPropertyTraits.Cue | CssPropertyTraits.Page,
        CssPropertyTraits.Inherited | CssPropertyTraits.FirstLetter | CssPropertyTraits.FirstLine | CssPropertyTraits.Marker | CssPropertyTraits.Cue | CssPropertyTraits.Page,
        CssPropertyTraits.Inherited | CssPropertyTraits.FirstLetter | CssPropertyTraits.FirstLine | CssPropertyTraits.Marker,
        CssPropertyTraits.Inherited | CssPropertyTraits.FirstLetter | CssPropertyTraits.FirstLine | CssPropertyTraits.Marker,
        CssPropertyTraits.Inherited | CssPropertyTraits.FirstLetter | CssPropertyTraits.FirstLine | CssPropertyTraits.Marker,
        CssPropertyTraits.Inherited | CssPropertyTraits.FirstLetter | CssPropertyTraits.FirstLine | CssPropertyTraits.Marker,
        CssPropertyTraits.Inherited | CssPropertyTraits.FirstLetter | CssPropertyTraits.FirstLine | CssPropertyTraits.Marker,
        CssPropertyTraits.Inherited | CssPropertyTraits.FirstLetter | CssPropertyTraits.FirstLine | CssPropertyTraits.Marker,
        CssPropertyTraits.Inherited | CssPropertyTraits.FirstLetter | CssPropertyTraits.FirstLine | CssPropertyTraits.Marker,
        CssPropertyTraits.Inherited | CssPropertyTraits.FirstLetter | CssPropertyTraits.FirstLine | CssPropertyTraits.Marker,
        CssPropertyTraits.Inherited | CssPropertyTraits.FirstLetter | CssPropertyTraits.FirstLine | CssPropertyTraits.Marker,
        CssPropertyTraits.Inherited | CssPropertyTraits.FirstLetter | CssPropertyTraits.FirstLine | CssPropertyTraits.Marker,
        CssPropertyTraits.Inherited | CssPropertyTraits.FirstLetter | CssPropertyTraits.FirstLine | CssPropertyTraits.Marker | CssPropertyTraits.Cue,
        CssPropertyTraits.Inherited | CssPropertyTraits.FirstLetter | CssPropertyTraits.FirstLine | CssPropertyTraits.Marker | CssPropertyTraits.Cue | CssPropertyTraits.Page,
        CssPropertyTraits.Inherited,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.InPositionTry | CssPropertyTraits.Page,
        CssPropertyTraits.Inherited,
        CssPropertyTraits.Inherited,
        CssPropertyTraits.Inherited | CssPropertyTraits.Marker,
        CssPropertyTraits.Inherited,
        CssPropertyTraits.Inherited,
        CssPropertyTraits.FirstLetter,
        CssPropertyTraits.InPositionTry | CssPropertyTraits.Page,
        CssPropertyTraits.InPositionTry | CssPropertyTraits.Page,
        CssPropertyTraits.InPositionTry,
        CssPropertyTraits.InPositionTry,
        CssPropertyTraits.InPositionTry,
        CssPropertyTraits.Inherited,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.Inherited,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.InPositionTry,
        CssPropertyTraits.InPositionTry,
        CssPropertyTraits.Inherited | CssPropertyTraits.FirstLetter | CssPropertyTraits.FirstLine | CssPropertyTraits.Marker | CssPropertyTraits.Page,
        CssPropertyTraits.CurrentColor,
        CssPropertyTraits.Inherited | CssPropertyTraits.Marker,
        CssPropertyTraits.Inherited | CssPropertyTraits.FirstLetter | CssPropertyTraits.FirstLine | CssPropertyTraits.Marker | CssPropertyTraits.Cue | CssPropertyTraits.Page,
        CssPropertyTraits.Inherited | CssPropertyTraits.CurrentColor,
        CssPropertyTraits.Inherited,
        CssPropertyTraits.Inherited,
        CssPropertyTraits.InPositionTry | CssPropertyTraits.FirstLetter | CssPropertyTraits.Page,
        CssPropertyTraits.InPositionTry | CssPropertyTraits.FirstLetter | CssPropertyTraits.Page,
        CssPropertyTraits.InPositionTry | CssPropertyTraits.FirstLetter | CssPropertyTraits.Page,
        CssPropertyTraits.InPositionTry | CssPropertyTraits.FirstLetter | CssPropertyTraits.Page,
        CssPropertyTraits.InPositionTry | CssPropertyTraits.FirstLetter | CssPropertyTraits.Page,
        CssPropertyTraits.InPositionTry | CssPropertyTraits.FirstLetter | CssPropertyTraits.Page,
        CssPropertyTraits.InPositionTry | CssPropertyTraits.FirstLetter | CssPropertyTraits.Page,
        CssPropertyTraits.InPositionTry | CssPropertyTraits.FirstLetter | CssPropertyTraits.Page,
        CssPropertyTraits.None,
        CssPropertyTraits.Inherited,
        CssPropertyTraits.Inherited,
        CssPropertyTraits.Inherited,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.CurrentColor,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.Inherited,
        CssPropertyTraits.Inherited,
        CssPropertyTraits.Inherited,
        CssPropertyTraits.InPositionTry | CssPropertyTraits.Page,
        CssPropertyTraits.InPositionTry | CssPropertyTraits.Page,
        CssPropertyTraits.InPositionTry | CssPropertyTraits.Page,
        CssPropertyTraits.InPositionTry | CssPropertyTraits.Page,
        CssPropertyTraits.InPositionTry | CssPropertyTraits.Page,
        CssPropertyTraits.InPositionTry | CssPropertyTraits.Page,
        CssPropertyTraits.InPositionTry | CssPropertyTraits.Page,
        CssPropertyTraits.InPositionTry | CssPropertyTraits.Page,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.FirstLetter | CssPropertyTraits.FirstLine | CssPropertyTraits.Cue,
        CssPropertyTraits.None,
        CssPropertyTraits.Inherited,
        CssPropertyTraits.CurrentColor | CssPropertyTraits.Cue | CssPropertyTraits.Page,
        CssPropertyTraits.Cue | CssPropertyTraits.Page,
        CssPropertyTraits.Cue | CssPropertyTraits.Page,
        CssPropertyTraits.Cue | CssPropertyTraits.Page,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.Inherited | CssPropertyTraits.Marker,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.Page,
        CssPropertyTraits.Page,
        CssPropertyTraits.FirstLetter | CssPropertyTraits.Page,
        CssPropertyTraits.Page,
        CssPropertyTraits.Page,
        CssPropertyTraits.FirstLetter | CssPropertyTraits.Page,
        CssPropertyTraits.FirstLetter | CssPropertyTraits.Page,
        CssPropertyTraits.FirstLetter | CssPropertyTraits.Page,
        CssPropertyTraits.None,
        CssPropertyTraits.Page,
        CssPropertyTraits.Page,
        CssPropertyTraits.Inherited,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.Inherited,
        CssPropertyTraits.None,
        CssPropertyTraits.InPositionTry,
        CssPropertyTraits.InPositionTry,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.Inherited,
        CssPropertyTraits.Inherited | CssPropertyTraits.Marker | CssPropertyTraits.Page,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.InPositionTry,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.CurrentColor,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.Inherited,
        CssPropertyTraits.Inherited,
        CssPropertyTraits.Inherited | CssPropertyTraits.FirstLine,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.Inherited,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.Inherited,
        CssPropertyTraits.Page,
        CssPropertyTraits.Inherited,
        CssPropertyTraits.CurrentColor,
        CssPropertyTraits.None,
        CssPropertyTraits.Inherited | CssPropertyTraits.CurrentColor | CssPropertyTraits.Highlight,
        CssPropertyTraits.Inherited,
        CssPropertyTraits.Inherited,
        CssPropertyTraits.Inherited,
        CssPropertyTraits.Inherited,
        CssPropertyTraits.Inherited,
        CssPropertyTraits.Inherited,
        CssPropertyTraits.Inherited | CssPropertyTraits.Highlight,
        CssPropertyTraits.Inherited | CssPropertyTraits.Marker,
        CssPropertyTraits.None,
        CssPropertyTraits.Inherited | CssPropertyTraits.Page,
        CssPropertyTraits.Inherited | CssPropertyTraits.Page,
        CssPropertyTraits.Inherited,
        CssPropertyTraits.Inherited,
        CssPropertyTraits.Inherited,
        CssPropertyTraits.None,
        CssPropertyTraits.Inherited | CssPropertyTraits.Marker,
        CssPropertyTraits.CurrentColor | CssPropertyTraits.FirstLetter | CssPropertyTraits.FirstLine | CssPropertyTraits.Cue | CssPropertyTraits.Highlight | CssPropertyTraits.Page,
        CssPropertyTraits.FirstLetter | CssPropertyTraits.FirstLine | CssPropertyTraits.Highlight | CssPropertyTraits.Page,
        CssPropertyTraits.FirstLetter | CssPropertyTraits.FirstLine | CssPropertyTraits.Cue | CssPropertyTraits.Highlight | CssPropertyTraits.Page,
        CssPropertyTraits.Inherited | CssPropertyTraits.FirstLetter | CssPropertyTraits.FirstLine | CssPropertyTraits.Marker | CssPropertyTraits.Cue | CssPropertyTraits.Highlight | CssPropertyTraits.Page,
        CssPropertyTraits.FirstLetter | CssPropertyTraits.FirstLine | CssPropertyTraits.Cue | CssPropertyTraits.Highlight | CssPropertyTraits.Page,
        CssPropertyTraits.FirstLetter | CssPropertyTraits.FirstLine | CssPropertyTraits.Highlight | CssPropertyTraits.Page,
        CssPropertyTraits.Inherited | CssPropertyTraits.CurrentColor | CssPropertyTraits.Marker | CssPropertyTraits.Highlight,
        CssPropertyTraits.Inherited | CssPropertyTraits.Marker,
        CssPropertyTraits.Inherited | CssPropertyTraits.Marker,
        CssPropertyTraits.Inherited,
        CssPropertyTraits.Inherited | CssPropertyTraits.Page,
        CssPropertyTraits.Inherited | CssPropertyTraits.FirstLetter | CssPropertyTraits.FirstLine,
        CssPropertyTraits.Inherited | CssPropertyTraits.Marker,
        CssPropertyTraits.Page,
        CssPropertyTraits.Inherited,
        CssPropertyTraits.Inherited | CssPropertyTraits.CurrentColor | CssPropertyTraits.FirstLetter | CssPropertyTraits.FirstLine | CssPropertyTraits.Marker | CssPropertyTraits.Cue | CssPropertyTraits.Highlight | CssPropertyTraits.Page,
        CssPropertyTraits.Inherited,
        CssPropertyTraits.Inherited,
        CssPropertyTraits.Inherited | CssPropertyTraits.FirstLetter | CssPropertyTraits.FirstLine | CssPropertyTraits.Marker | CssPropertyTraits.Page,
        CssPropertyTraits.Inherited | CssPropertyTraits.FirstLetter | CssPropertyTraits.FirstLine | CssPropertyTraits.Highlight | CssPropertyTraits.Page,
        CssPropertyTraits.Inherited | CssPropertyTraits.FirstLetter | CssPropertyTraits.FirstLine | CssPropertyTraits.Page,
        CssPropertyTraits.Inherited | CssPropertyTraits.Marker | CssPropertyTraits.Cue | CssPropertyTraits.Page,
        CssPropertyTraits.Inherited | CssPropertyTraits.Marker | CssPropertyTraits.Cue | CssPropertyTraits.Page,
        CssPropertyTraits.None,
        CssPropertyTraits.Marker,
        CssPropertyTraits.Marker,
        CssPropertyTraits.Marker,
        CssPropertyTraits.Marker,
        CssPropertyTraits.Marker,
        CssPropertyTraits.Marker,
        CssPropertyTraits.InPositionTry,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.Marker,
        CssPropertyTraits.Marker,
        CssPropertyTraits.Marker,
        CssPropertyTraits.Marker,
        CssPropertyTraits.Marker,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.NotInAll | CssPropertyTraits.Marker,
        CssPropertyTraits.Inherited,
        CssPropertyTraits.None,
        CssPropertyTraits.FirstLetter | CssPropertyTraits.FirstLine | CssPropertyTraits.Page,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.Inherited | CssPropertyTraits.FirstLetter | CssPropertyTraits.FirstLine | CssPropertyTraits.Cue | CssPropertyTraits.Page,
        CssPropertyTraits.Inherited | CssPropertyTraits.Marker | CssPropertyTraits.Cue | CssPropertyTraits.Page,
        CssPropertyTraits.Inherited,
        CssPropertyTraits.InPositionTry | CssPropertyTraits.Page,
        CssPropertyTraits.None,
        CssPropertyTraits.Inherited,
        CssPropertyTraits.Inherited | CssPropertyTraits.Marker,
        CssPropertyTraits.Inherited | CssPropertyTraits.FirstLetter | CssPropertyTraits.FirstLine | CssPropertyTraits.Marker | CssPropertyTraits.Page,
        CssPropertyTraits.Inherited | CssPropertyTraits.Page,
        CssPropertyTraits.None,
        CssPropertyTraits.None,
        CssPropertyTraits.Page,
        CssPropertyTraits.None,
    ];

    private static readonly ImmutableArray<string> InitialTexts =
    [
        "0px",
        "none",
        "0px",
        "stretch",
        "slice",
        "normal",
        "0",
        "1",
        "horizontal",
        "start",
        "none",
        "auto",
        "auto",
        "none",
        "auto",
        "0",
        "stretch",
        "0 fill",
        "none",
        "auto",
        "0%",
        "0%",
        "50%",
        "50%",
        "logical",
        "before",
        "rgba(0, 0, 0, 0.18)",
        "none",
        "none",
        "currentcolor",
        "vertical-right",
        "none",
        "currentcolor",
        "0px",
        "50%",
        "50%",
        "0px",
        "auto",
        "read-only",
        "horizontal-tb",
        "auto",
        "normal",
        "normal",
        "auto",
        "auto",
        "none",
        "none",
        "replace",
        "0s",
        "normal",
        "auto",
        "none",
        "1",
        "none",
        "running",
        "normal",
        "normal",
        "auto",
        "ease",
        "none",
        "none",
        "none",
        "auto",
        "none",
        "visible",
        "scroll",
        "normal",
        "border-box",
        "transparent",
        "none",
        "padding-box",
        "0%",
        "0%",
        "repeat",
        "auto",
        "0px",
        "auto",
        "auto",
        "currentcolor",
        "none",
        "medium",
        "currentcolor",
        "none",
        "medium",
        "currentcolor",
        "0px",
        "0px",
        "none",
        "medium",
        "separate",
        "0px",
        "0px",
        "0",
        "stretch",
        "100%",
        "none",
        "1",
        "currentcolor",
        "none",
        "medium",
        "currentcolor",
        "none",
        "medium",
        "currentcolor",
        "none",
        "medium",
        "currentcolor",
        "none",
        "medium",
        "none",
        "0px",
        "0px",
        "currentcolor",
        "0px",
        "0px",
        "none",
        "medium",
        "auto",
        "slice",
        "none",
        "content-box",
        "auto",
        "auto",
        "auto",
        "auto",
        "top",
        "auto",
        "auto",
        "auto",
        "none",
        "auto",
        "none",
        "nonzero",
        "canvastext",
        "srgb",
        "linearrgb",
        "auto",
        "normal",
        "auto",
        "balance",
        "normal",
        "auto",
        "normal",
        "currentcolor",
        "0px",
        "0px",
        "0px",
        "0px",
        "none",
        "normal",
        "medium",
        "none",
        "auto",
        "auto",
        "none",
        "none",
        "none",
        "none",
        "none",
        "none",
        "normal",
        "normal",
        "visible",
        "superellipse(1)",
        "superellipse(1)",
        "superellipse(1)",
        "superellipse(1)",
        "superellipse(1)",
        "superellipse(1)",
        "superellipse(1)",
        "superellipse(1)",
        "none",
        "none",
        "none",
        "auto",
        "0px",
        "0px",
        "none",
        "ltr",
        "inline",
        "auto",
        "no-limit",
        "show",
        "fixed",
        "black",
        "1",
        "nonzero",
        "none",
        "auto",
        "row",
        "0",
        "1",
        "1",
        "nowrap",
        "none",
        "black",
        "1",
        "serif",
        "normal",
        "auto",
        "normal",
        "auto",
        "normal",
        "medium",
        "none",
        "normal",
        "normal",
        "auto",
        "auto",
        "auto",
        "normal",
        "normal",
        "normal",
        "normal",
        "normal",
        "normal",
        "normal",
        "normal",
        "normal",
        "auto",
        "auto",
        "auto",
        "row",
        "auto",
        "auto",
        "auto",
        "auto",
        "auto",
        "none",
        "none",
        "none",
        "auto",
        "auto",
        "auto",
        "manual",
        "from-image",
        "auto",
        "normal",
        "auto",
        "auto",
        "auto",
        "auto",
        "auto",
        "auto",
        "normal",
        "normal",
        "numeric-only",
        "auto",
        "normal",
        "normal",
        "auto",
        "auto",
        "normal",
        "white",
        "auto",
        "normal",
        "none",
        "outside",
        "disc",
        "0px",
        "0px",
        "0px",
        "0px",
        "0px",
        "0px",
        "0px",
        "0px",
        "none",
        "none",
        "none",
        "none",
        "border-box",
        "add",
        "none",
        "match-source",
        "border-box",
        "repeat",
        "auto",
        "luminance",
        "0",
        "normal",
        "normal",
        "none",
        "none",
        "none",
        "none",
        "0px",
        "auto",
        "0px",
        "auto",
        "normal",
        "fill",
        "50% 50%",
        "none",
        "auto",
        "0px",
        "none",
        "normal",
        "auto",
        "1",
        "0",
        "2",
        "currentcolor",
        "0px",
        "none",
        "medium",
        "auto",
        "visible",
        "0px",
        "visible",
        "normal",
        "visible",
        "visible",
        "none",
        "auto",
        "auto",
        "auto",
        "auto",
        "0px",
        "0px",
        "0px",
        "0px",
        "0px",
        "0px",
        "0px",
        "0px",
        "auto",
        "none",
        "upright",
        "normal",
        "none",
        "50% 50%",
        "auto",
        "static",
        "normal",
        "none",
        "none",
        "normal",
        "anchor-visible",
        "economy",
        "auto",
        "0px",
        "normal",
        "0",
        "none",
        "auto",
        "none",
        "normal",
        "normal",
        "currentcolor",
        "0px",
        "0px",
        "0px",
        "0px",
        "none",
        "normal",
        "medium",
        "space-around",
        "auto",
        "over",
        "row-over-column",
        "auto",
        "auto",
        "none",
        "auto",
        "auto",
        "none",
        "0px",
        "0px",
        "0px",
        "0px",
        "0px",
        "0px",
        "0px",
        "0px",
        "none",
        "auto",
        "auto",
        "auto",
        "auto",
        "auto",
        "auto",
        "auto",
        "auto",
        "none",
        "normal",
        "none",
        "none",
        "block",
        "none",
        "auto",
        "auto",
        "auto",
        "0",
        "0px",
        "none",
        "auto",
        "auto",
        "normal",
        "black",
        "1",
        "none",
        "none",
        "0px",
        "butt",
        "miter",
        "4",
        "1",
        "1px",
        "8",
        "auto",
        "start",
        "auto",
        "start",
        "no-autospace",
        "auto",
        "none",
        "none",
        "currentcolor",
        "0px",
        "none",
        "auto",
        "solid",
        "auto",
        "currentcolor",
        "over",
        "none",
        "none",
        "0px",
        "auto",
        "mixed",
        "clip",
        "auto",
        "none",
        "auto",
        "normal",
        "none",
        "auto",
        "auto",
        "wrap",
        "auto",
        "none",
        "normal",
        "normal",
        "auto",
        "auto",
        "none",
        "auto",
        "auto",
        "auto",
        "none",
        "view-box",
        "50% 50%",
        "flat",
        "normal",
        "0s",
        "0s",
        "all",
        "ease",
        "none",
        "none",
        "normal",
        "auto",
        "none",
        "baseline",
        "block",
        "auto",
        "none",
        "none",
        "normal",
        "none",
        "none",
        "visible",
        "collapse",
        "2",
        "auto",
        "auto",
        "none",
        "normal",
        "0px",
        "horizontal-tb",
        "0px",
        "0px",
        "auto",
        "1",
    ];

    private static readonly ImmutableArray<ImmutableArray<CssPropertyId>> Longhands =
    [
        [CssPropertyId.BreakAfter],
        [CssPropertyId.BreakBefore],
        [CssPropertyId.BreakInside],
        [CssPropertyId.WebkitMaskBoxImageSource, CssPropertyId.WebkitMaskBoxImageSlice, CssPropertyId.WebkitMaskBoxImageWidth, CssPropertyId.WebkitMaskBoxImageOutset, CssPropertyId.WebkitMaskBoxImageRepeat],
        [CssPropertyId.WebkitTextStrokeWidth, CssPropertyId.WebkitTextStrokeColor],
        [CssPropertyId.AnimationDuration, CssPropertyId.AnimationTimingFunction, CssPropertyId.AnimationDelay, CssPropertyId.AnimationIterationCount, CssPropertyId.AnimationDirection, CssPropertyId.AnimationFillMode, CssPropertyId.AnimationPlayState, CssPropertyId.AnimationName, CssPropertyId.AnimationTimeline, CssPropertyId.AnimationRangeStart, CssPropertyId.AnimationRangeEnd],
        [CssPropertyId.AnimationRangeStart, CssPropertyId.AnimationRangeEnd],
        [CssPropertyId.BackgroundImage, CssPropertyId.BackgroundPositionX, CssPropertyId.BackgroundPositionY, CssPropertyId.BackgroundSize, CssPropertyId.BackgroundRepeat, CssPropertyId.BackgroundAttachment, CssPropertyId.BackgroundOrigin, CssPropertyId.BackgroundClip, CssPropertyId.BackgroundColor],
        [CssPropertyId.BackgroundPositionX, CssPropertyId.BackgroundPositionY],
        [CssPropertyId.BorderTopColor, CssPropertyId.BorderTopStyle, CssPropertyId.BorderTopWidth, CssPropertyId.BorderRightColor, CssPropertyId.BorderRightStyle, CssPropertyId.BorderRightWidth, CssPropertyId.BorderBottomColor, CssPropertyId.BorderBottomStyle, CssPropertyId.BorderBottomWidth, CssPropertyId.BorderLeftColor, CssPropertyId.BorderLeftStyle, CssPropertyId.BorderLeftWidth, CssPropertyId.BorderImageSource, CssPropertyId.BorderImageSlice, CssPropertyId.BorderImageWidth, CssPropertyId.BorderImageOutset, CssPropertyId.BorderImageRepeat],
        [CssPropertyId.BorderBlockStartColor, CssPropertyId.BorderBlockStartStyle, CssPropertyId.BorderBlockStartWidth, CssPropertyId.BorderBlockEndColor, CssPropertyId.BorderBlockEndStyle, CssPropertyId.BorderBlockEndWidth],
        [CssPropertyId.BorderBlockStartColor, CssPropertyId.BorderBlockEndColor],
        [CssPropertyId.BorderBlockEndWidth, CssPropertyId.BorderBlockEndStyle, CssPropertyId.BorderBlockEndColor],
        [CssPropertyId.BorderBlockStartWidth, CssPropertyId.BorderBlockStartStyle, CssPropertyId.BorderBlockStartColor],
        [CssPropertyId.BorderBlockStartStyle, CssPropertyId.BorderBlockEndStyle],
        [CssPropertyId.BorderBlockStartWidth, CssPropertyId.BorderBlockEndWidth],
        [CssPropertyId.BorderBottomWidth, CssPropertyId.BorderBottomStyle, CssPropertyId.BorderBottomColor],
        [CssPropertyId.BorderTopColor, CssPropertyId.BorderRightColor, CssPropertyId.BorderBottomColor, CssPropertyId.BorderLeftColor],
        [CssPropertyId.BorderImageSource, CssPropertyId.BorderImageSlice, CssPropertyId.BorderImageWidth, CssPropertyId.BorderImageOutset, CssPropertyId.BorderImageRepeat],
        [CssPropertyId.BorderInlineStartColor, CssPropertyId.BorderInlineStartStyle, CssPropertyId.BorderInlineStartWidth, CssPropertyId.BorderInlineEndColor, CssPropertyId.BorderInlineEndStyle, CssPropertyId.BorderInlineEndWidth],
        [CssPropertyId.BorderInlineStartColor, CssPropertyId.BorderInlineEndColor],
        [CssPropertyId.BorderInlineEndWidth, CssPropertyId.BorderInlineEndStyle, CssPropertyId.BorderInlineEndColor],
        [CssPropertyId.BorderInlineStartWidth, CssPropertyId.BorderInlineStartStyle, CssPropertyId.BorderInlineStartColor],
        [CssPropertyId.BorderInlineStartStyle, CssPropertyId.BorderInlineEndStyle],
        [CssPropertyId.BorderInlineStartWidth, CssPropertyId.BorderInlineEndWidth],
        [CssPropertyId.BorderLeftWidth, CssPropertyId.BorderLeftStyle, CssPropertyId.BorderLeftColor],
        [CssPropertyId.BorderTopLeftRadius, CssPropertyId.BorderTopRightRadius, CssPropertyId.BorderBottomRightRadius, CssPropertyId.BorderBottomLeftRadius],
        [CssPropertyId.BorderRightWidth, CssPropertyId.BorderRightStyle, CssPropertyId.BorderRightColor],
        [CssPropertyId.WebkitBorderHorizontalSpacing, CssPropertyId.WebkitBorderVerticalSpacing],
        [CssPropertyId.BorderTopStyle, CssPropertyId.BorderRightStyle, CssPropertyId.BorderBottomStyle, CssPropertyId.BorderLeftStyle],
        [CssPropertyId.BorderTopWidth, CssPropertyId.BorderTopStyle, CssPropertyId.BorderTopColor],
        [CssPropertyId.BorderTopWidth, CssPropertyId.BorderRightWidth, CssPropertyId.BorderBottomWidth, CssPropertyId.BorderLeftWidth],
        [CssPropertyId.ColumnRuleWidth, CssPropertyId.ColumnRuleStyle, CssPropertyId.ColumnRuleColor],
        [CssPropertyId.ColumnRuleInsetCapStart, CssPropertyId.ColumnRuleInsetCapEnd, CssPropertyId.ColumnRuleInsetJunctionStart, CssPropertyId.ColumnRuleInsetJunctionEnd],
        [CssPropertyId.ColumnRuleInsetCapStart, CssPropertyId.ColumnRuleInsetCapEnd],
        [CssPropertyId.ColumnRuleInsetCapEnd, CssPropertyId.ColumnRuleInsetJunctionEnd],
        [CssPropertyId.ColumnRuleInsetJunctionStart, CssPropertyId.ColumnRuleInsetJunctionEnd],
        [CssPropertyId.ColumnRuleInsetCapStart, CssPropertyId.ColumnRuleInsetJunctionStart],
        [CssPropertyId.ColumnWidth, CssPropertyId.ColumnCount, CssPropertyId.ColumnHeight, CssPropertyId.ColumnWrap],
        [CssPropertyId.ContainIntrinsicWidth, CssPropertyId.ContainIntrinsicHeight],
        [CssPropertyId.ContainerName, CssPropertyId.ContainerType],
        [CssPropertyId.CornerEndStartShape, CssPropertyId.CornerEndEndShape],
        [CssPropertyId.CornerStartStartShape, CssPropertyId.CornerStartEndShape],
        [CssPropertyId.CornerBottomLeftShape, CssPropertyId.CornerBottomRightShape],
        [CssPropertyId.CornerStartEndShape, CssPropertyId.CornerEndEndShape],
        [CssPropertyId.CornerStartStartShape, CssPropertyId.CornerEndStartShape],
        [CssPropertyId.CornerTopLeftShape, CssPropertyId.CornerBottomLeftShape],
        [CssPropertyId.CornerTopRightShape, CssPropertyId.CornerBottomRightShape],
        [CssPropertyId.CornerTopLeftShape, CssPropertyId.CornerTopRightShape, CssPropertyId.CornerBottomRightShape, CssPropertyId.CornerBottomLeftShape],
        [CssPropertyId.CornerTopLeftShape, CssPropertyId.CornerTopRightShape],
        [CssPropertyId.FlexGrow, CssPropertyId.FlexShrink, CssPropertyId.FlexBasis],
        [CssPropertyId.FlexDirection, CssPropertyId.FlexWrap],
        [CssPropertyId.FontStyle, CssPropertyId.FontVariantLigatures, CssPropertyId.FontVariantCaps, CssPropertyId.FontVariantNumeric, CssPropertyId.FontVariantEastAsian, CssPropertyId.FontVariantAlternates, CssPropertyId.FontVariantPosition, CssPropertyId.FontVariantEmoji, CssPropertyId.FontWeight, CssPropertyId.FontStretch, CssPropertyId.FontSize, CssPropertyId.LineHeight, CssPropertyId.FontFamily, CssPropertyId.FontOpticalSizing, CssPropertyId.FontSizeAdjust, CssPropertyId.FontKerning, CssPropertyId.FontFeatureSettings, CssPropertyId.FontVariationSettings, CssPropertyId.FontLanguageOverride],
        [CssPropertyId.FontSynthesisWeight, CssPropertyId.FontSynthesisStyle, CssPropertyId.FontSynthesisSmallCaps],
        [CssPropertyId.FontVariantLigatures, CssPropertyId.FontVariantCaps, CssPropertyId.FontVariantAlternates, CssPropertyId.FontVariantNumeric, CssPropertyId.FontVariantEastAsian, CssPropertyId.FontVariantPosition, CssPropertyId.FontVariantEmoji],
        [CssPropertyId.RowGap, CssPropertyId.ColumnGap],
        [CssPropertyId.GridTemplateRows, CssPropertyId.GridTemplateColumns, CssPropertyId.GridTemplateAreas, CssPropertyId.GridAutoFlow, CssPropertyId.GridAutoRows, CssPropertyId.GridAutoColumns],
        [CssPropertyId.GridRowStart, CssPropertyId.GridColumnStart, CssPropertyId.GridRowEnd, CssPropertyId.GridColumnEnd],
        [CssPropertyId.GridColumnStart, CssPropertyId.GridColumnEnd],
        [CssPropertyId.GridRowStart, CssPropertyId.GridRowEnd],
        [CssPropertyId.GridTemplateRows, CssPropertyId.GridTemplateColumns, CssPropertyId.GridTemplateAreas],
        [CssPropertyId.Top, CssPropertyId.Right, CssPropertyId.Bottom, CssPropertyId.Left],
        [CssPropertyId.InsetBlockStart, CssPropertyId.InsetBlockEnd],
        [CssPropertyId.InsetInlineStart, CssPropertyId.InsetInlineEnd],
        [CssPropertyId.InterestDelayStart, CssPropertyId.InterestDelayEnd],
        [CssPropertyId.ListStylePosition, CssPropertyId.ListStyleImage, CssPropertyId.ListStyleType],
        [CssPropertyId.MarginTop, CssPropertyId.MarginRight, CssPropertyId.MarginBottom, CssPropertyId.MarginLeft],
        [CssPropertyId.MarginBlockStart, CssPropertyId.MarginBlockEnd],
        [CssPropertyId.MarginInlineStart, CssPropertyId.MarginInlineEnd],
        [CssPropertyId.MarkerStart, CssPropertyId.MarkerMid, CssPropertyId.MarkerEnd],
        [CssPropertyId.MaskImage, CssPropertyId.WebkitMaskPositionX, CssPropertyId.WebkitMaskPositionY, CssPropertyId.MaskSize, CssPropertyId.MaskRepeat, CssPropertyId.MaskOrigin, CssPropertyId.MaskClip, CssPropertyId.MaskComposite, CssPropertyId.MaskMode],
        [CssPropertyId.WebkitMaskPositionX, CssPropertyId.WebkitMaskPositionY],
        [CssPropertyId.OffsetPosition, CssPropertyId.OffsetPath, CssPropertyId.OffsetDistance, CssPropertyId.OffsetRotate, CssPropertyId.OffsetAnchor],
        [CssPropertyId.OutlineWidth, CssPropertyId.OutlineStyle, CssPropertyId.OutlineColor],
        [CssPropertyId.OverflowX, CssPropertyId.OverflowY],
        [CssPropertyId.OverscrollBehaviorX, CssPropertyId.OverscrollBehaviorY],
        [CssPropertyId.PaddingTop, CssPropertyId.PaddingRight, CssPropertyId.PaddingBottom, CssPropertyId.PaddingLeft],
        [CssPropertyId.PaddingBlockStart, CssPropertyId.PaddingBlockEnd],
        [CssPropertyId.PaddingInlineStart, CssPropertyId.PaddingInlineEnd],
        [CssPropertyId.BreakAfter],
        [CssPropertyId.BreakBefore],
        [CssPropertyId.BreakInside],
        [CssPropertyId.AlignContent, CssPropertyId.JustifyContent],
        [CssPropertyId.AlignItems, CssPropertyId.JustifyItems],
        [CssPropertyId.AlignSelf, CssPropertyId.JustifySelf],
        [CssPropertyId.PositionTryOrder, CssPropertyId.PositionTryFallbacks],
        [CssPropertyId.RowRuleWidth, CssPropertyId.RowRuleStyle, CssPropertyId.RowRuleColor],
        [CssPropertyId.RowRuleInsetCapStart, CssPropertyId.RowRuleInsetCapEnd, CssPropertyId.RowRuleInsetJunctionStart, CssPropertyId.RowRuleInsetJunctionEnd],
        [CssPropertyId.RowRuleInsetCapStart, CssPropertyId.RowRuleInsetCapEnd],
        [CssPropertyId.RowRuleInsetCapEnd, CssPropertyId.RowRuleInsetJunctionEnd],
        [CssPropertyId.RowRuleInsetJunctionStart, CssPropertyId.RowRuleInsetJunctionEnd],
        [CssPropertyId.RowRuleInsetCapStart, CssPropertyId.RowRuleInsetJunctionStart],
        [CssPropertyId.ColumnRuleWidth, CssPropertyId.ColumnRuleStyle, CssPropertyId.ColumnRuleColor, CssPropertyId.RowRuleWidth, CssPropertyId.RowRuleStyle, CssPropertyId.RowRuleColor],
        [CssPropertyId.RowRuleBreak, CssPropertyId.ColumnRuleBreak],
        [CssPropertyId.ColumnRuleColor, CssPropertyId.RowRuleColor],
        [CssPropertyId.RowRuleInsetCapStart, CssPropertyId.RowRuleInsetCapEnd, CssPropertyId.RowRuleInsetJunctionStart, CssPropertyId.RowRuleInsetJunctionEnd, CssPropertyId.ColumnRuleInsetCapStart, CssPropertyId.ColumnRuleInsetCapEnd, CssPropertyId.ColumnRuleInsetJunctionStart, CssPropertyId.ColumnRuleInsetJunctionEnd],
        [CssPropertyId.RowRuleInsetCapStart, CssPropertyId.RowRuleInsetCapEnd, CssPropertyId.ColumnRuleInsetCapStart, CssPropertyId.ColumnRuleInsetCapEnd],
        [CssPropertyId.ColumnRuleInsetCapEnd, CssPropertyId.ColumnRuleInsetJunctionEnd, CssPropertyId.RowRuleInsetCapEnd, CssPropertyId.RowRuleInsetJunctionEnd],
        [CssPropertyId.RowRuleInsetJunctionStart, CssPropertyId.RowRuleInsetJunctionEnd, CssPropertyId.ColumnRuleInsetJunctionStart, CssPropertyId.ColumnRuleInsetJunctionEnd],
        [CssPropertyId.ColumnRuleInsetCapStart, CssPropertyId.ColumnRuleInsetJunctionStart, CssPropertyId.RowRuleInsetCapStart, CssPropertyId.RowRuleInsetJunctionStart],
        [CssPropertyId.ColumnRuleStyle, CssPropertyId.RowRuleStyle],
        [CssPropertyId.ColumnRuleVisibilityItems, CssPropertyId.RowRuleVisibilityItems],
        [CssPropertyId.ColumnRuleWidth, CssPropertyId.RowRuleWidth],
        [CssPropertyId.ScrollMarginTop, CssPropertyId.ScrollMarginRight, CssPropertyId.ScrollMarginBottom, CssPropertyId.ScrollMarginLeft],
        [CssPropertyId.ScrollMarginBlockStart, CssPropertyId.ScrollMarginBlockEnd],
        [CssPropertyId.ScrollMarginInlineStart, CssPropertyId.ScrollMarginInlineEnd],
        [CssPropertyId.ScrollPaddingTop, CssPropertyId.ScrollPaddingRight, CssPropertyId.ScrollPaddingBottom, CssPropertyId.ScrollPaddingLeft],
        [CssPropertyId.ScrollPaddingBlockStart, CssPropertyId.ScrollPaddingBlockEnd],
        [CssPropertyId.ScrollPaddingInlineStart, CssPropertyId.ScrollPaddingInlineEnd],
        [CssPropertyId.ScrollTimelineName, CssPropertyId.ScrollTimelineAxis],
        [CssPropertyId.TextBoxTrim, CssPropertyId.TextBoxEdge],
        [CssPropertyId.TextDecorationLine, CssPropertyId.TextDecorationThickness, CssPropertyId.TextDecorationStyle, CssPropertyId.TextDecorationColor],
        [CssPropertyId.TextEmphasisStyle, CssPropertyId.TextEmphasisColor],
        [CssPropertyId.TextWrapMode, CssPropertyId.TextWrapStyle],
        [CssPropertyId.TimelineTriggerName, CssPropertyId.TimelineTriggerSource, CssPropertyId.TimelineTriggerActivationRangeStart, CssPropertyId.TimelineTriggerActivationRangeEnd, CssPropertyId.TimelineTriggerActiveRangeStart, CssPropertyId.TimelineTriggerActiveRangeEnd],
        [CssPropertyId.TimelineTriggerActivationRangeStart, CssPropertyId.TimelineTriggerActivationRangeEnd],
        [CssPropertyId.TimelineTriggerActiveRangeStart, CssPropertyId.TimelineTriggerActiveRangeEnd],
        [CssPropertyId.TransitionProperty, CssPropertyId.TransitionDuration, CssPropertyId.TransitionTimingFunction, CssPropertyId.TransitionDelay, CssPropertyId.TransitionBehavior],
        [CssPropertyId.ViewTimelineName, CssPropertyId.ViewTimelineAxis, CssPropertyId.ViewTimelineInset],
        [CssPropertyId.WhiteSpaceCollapse, CssPropertyId.TextWrapMode],
    ];

    // A custom property does not have a name here.
    public static string GetName(CssPropertyId property)
    {
        return Names[(int)property];
    }

    public static bool IsShorthand(CssPropertyId property)
    {
        return property >= FirstShorthand;
    }

    public static CssPropertyTraits GetTraits(CssPropertyId property)
    {
        return Traits[property - FirstLonghand];
    }

    public static string GetInitialText(CssPropertyId property)
    {
        return InitialTexts[property - FirstLonghand];
    }

    public static ImmutableArray<CssPropertyId> GetLonghands(CssPropertyId property)
    {
        return Longhands[property - FirstShorthand];
    }

    // The comparison is exact, so HTML text has to be in lower case already.
    public static CssPropertyId? Find(ReadOnlySpan<char> name)
    {
        switch (name.Length)
        {
            case 1:
                return FindWithLength1(name);
            case 2:
                return FindWithLength2(name);
            case 3:
                return FindWithLength3(name);
            case 4:
                return FindWithLength4(name);
            case 5:
                return FindWithLength5(name);
            case 6:
                return FindWithLength6(name);
            case 7:
                return FindWithLength7(name);
            case 8:
                return FindWithLength8(name);
            case 9:
                return FindWithLength9(name);
            case 10:
                return FindWithLength10(name);
            case 11:
                return FindWithLength11(name);
            case 12:
                return FindWithLength12(name);
            case 13:
                return FindWithLength13(name);
            case 14:
                return FindWithLength14(name);
            case 15:
                return FindWithLength15(name);
            case 16:
                return FindWithLength16(name);
            case 17:
                return FindWithLength17(name);
            case 18:
                return FindWithLength18(name);
            case 19:
                return FindWithLength19(name);
            case 20:
                return FindWithLength20(name);
            case 21:
                return FindWithLength21(name);
            case 22:
                return FindWithLength22(name);
            case 23:
                return FindWithLength23(name);
            case 24:
                return FindWithLength24(name);
            case 25:
                return FindWithLength25(name);
            case 26:
                return FindWithLength26(name);
            case 27:
                return FindWithLength27(name);
            case 28:
                return FindWithLength28(name);
            case 29:
                return FindWithLength29(name);
            case 30:
                return FindWithLength30(name);
            case 31:
                return FindWithLength31(name);
            case 32:
                return FindWithLength32(name);
            case 33:
                return FindWithLength33(name);
            case 34:
                return FindWithLength34(name);
            case 35:
                return FindWithLength35(name);
            case 37:
                return FindWithLength37(name);
            case 39:
                return FindWithLength39(name);
            default:
                return null;
        }
    }

    private static CssPropertyId? FindWithLength1(ReadOnlySpan<char> name)
    {
        switch (name[0])
        {
            case 'd':
                return CssPropertyId.D;
            case 'r':
                return CssPropertyId.R;
            case 'x':
                return CssPropertyId.X;
            case 'y':
                return CssPropertyId.Y;
            default:
                return null;
        }
    }

    private static CssPropertyId? FindWithLength2(ReadOnlySpan<char> name)
    {
        switch (name[0])
        {
            case 'c':
                switch (name[1])
                {
                    case 'x':
                        return CssPropertyId.Cx;
                    case 'y':
                        return CssPropertyId.Cy;
                    default:
                        return null;
                }
            case 'r':
                switch (name[1])
                {
                    case 'x':
                        return CssPropertyId.Rx;
                    case 'y':
                        return CssPropertyId.Ry;
                    default:
                        return null;
                }
            default:
                return null;
        }
    }

    private static CssPropertyId? FindWithLength3(ReadOnlySpan<char> name)
    {
        switch (name[0])
        {
            case 'a':
                if (name is [_, 'l', 'l'])
                {
                    return CssPropertyId.All;
                }

                return null;
            case 'g':
                if (name is [_, 'a', 'p'])
                {
                    return CssPropertyId.Gap;
                }

                return null;
            case 't':
                if (name is [_, 'o', 'p'])
                {
                    return CssPropertyId.Top;
                }

                return null;
            default:
                return null;
        }
    }

    private static CssPropertyId? FindWithLength4(ReadOnlySpan<char> name)
    {
        switch (name[0])
        {
            case 'c':
                if (name is [_, 'l', 'i', 'p'])
                {
                    return CssPropertyId.Clip;
                }

                return null;
            case 'f':
                switch (name[1])
                {
                    case 'i':
                        if (name is [_, _, 'l', 'l'])
                        {
                            return CssPropertyId.Fill;
                        }

                        return null;
                    case 'l':
                        if (name is [_, _, 'e', 'x'])
                        {
                            return CssPropertyId.Flex;
                        }

                        return null;
                    case 'o':
                        if (name is [_, _, 'n', 't'])
                        {
                            return CssPropertyId.Font;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'g':
                if (name is [_, 'r', 'i', 'd'])
                {
                    return CssPropertyId.Grid;
                }

                return null;
            case 'l':
                if (name is [_, 'e', 'f', 't'])
                {
                    return CssPropertyId.Left;
                }

                return null;
            case 'm':
                if (name is [_, 'a', 's', 'k'])
                {
                    return CssPropertyId.Mask;
                }

                return null;
            case 'p':
                if (name is [_, 'a', 'g', 'e'])
                {
                    return CssPropertyId.Page;
                }

                return null;
            case 'r':
                if (name is [_, 'u', 'l', 'e'])
                {
                    return CssPropertyId.Rule;
                }

                return null;
            case 's':
                if (name is [_, 'i', 'z', 'e'])
                {
                    return CssPropertyId.Size;
                }

                return null;
            case 'z':
                if (name is [_, 'o', 'o', 'm'])
                {
                    return CssPropertyId.Zoom;
                }

                return null;
            default:
                return null;
        }
    }

    private static CssPropertyId? FindWithLength5(ReadOnlySpan<char> name)
    {
        switch (name[0])
        {
            case 'c':
                switch (name[1])
                {
                    case 'l':
                        if (name is [_, _, 'e', 'a', 'r'])
                        {
                            return CssPropertyId.Clear;
                        }

                        return null;
                    case 'o':
                        if (name is [_, _, 'l', 'o', 'r'])
                        {
                            return CssPropertyId.Color;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'f':
                if (name is [_, 'l', 'o', 'a', 't'])
                {
                    return CssPropertyId.Float;
                }

                return null;
            case 'i':
                if (name is [_, 'n', 's', 'e', 't'])
                {
                    return CssPropertyId.Inset;
                }

                return null;
            case 'o':
                if (name is [_, 'r', 'd', 'e', 'r'])
                {
                    return CssPropertyId.Order;
                }

                return null;
            case 'r':
                if (name is [_, 'i', 'g', 'h', 't'])
                {
                    return CssPropertyId.Right;
                }

                return null;
            case 's':
                switch (name[1])
                {
                    case 'c':
                        if (name is [_, _, 'a', 'l', 'e'])
                        {
                            return CssPropertyId.Scale;
                        }

                        return null;
                    case 'p':
                        if (name is [_, _, 'e', 'a', 'k'])
                        {
                            return CssPropertyId.Speak;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'w':
                if (name is [_, 'i', 'd', 't', 'h'])
                {
                    return CssPropertyId.Width;
                }

                return null;
            default:
                return null;
        }
    }

    private static CssPropertyId? FindWithLength6(ReadOnlySpan<char> name)
    {
        switch (name[0])
        {
            case 'b':
                switch (name[2])
                {
                    case 'r':
                        if (name is [_, 'o', _, 'd', 'e', 'r'])
                        {
                            return CssPropertyId.Border;
                        }

                        return null;
                    case 't':
                        if (name is [_, 'o', _, 't', 'o', 'm'])
                        {
                            return CssPropertyId.Bottom;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'c':
                if (name is [_, 'u', 'r', 's', 'o', 'r'])
                {
                    return CssPropertyId.Cursor;
                }

                return null;
            case 'f':
                if (name is [_, 'i', 'l', 't', 'e', 'r'])
                {
                    return CssPropertyId.Filter;
                }

                return null;
            case 'h':
                if (name is [_, 'e', 'i', 'g', 'h', 't'])
                {
                    return CssPropertyId.Height;
                }

                return null;
            case 'm':
                switch (name[3])
                {
                    case 'g':
                        if (name is [_, 'a', 'r', _, 'i', 'n'])
                        {
                            return CssPropertyId.Margin;
                        }

                        return null;
                    case 'k':
                        if (name is [_, 'a', 'r', _, 'e', 'r'])
                        {
                            return CssPropertyId.Marker;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'o':
                if (name is [_, 'f', 'f', 's', 'e', 't'])
                {
                    return CssPropertyId.Offset;
                }

                return null;
            case 'q':
                if (name is [_, 'u', 'o', 't', 'e', 's'])
                {
                    return CssPropertyId.Quotes;
                }

                return null;
            case 'r':
                switch (name[1])
                {
                    case 'e':
                        if (name is [_, _, 's', 'i', 'z', 'e'])
                        {
                            return CssPropertyId.Resize;
                        }

                        return null;
                    case 'o':
                        if (name is [_, _, 't', 'a', 't', 'e'])
                        {
                            return CssPropertyId.Rotate;
                        }

                        return null;
                    default:
                        return null;
                }
            case 's':
                if (name is [_, 't', 'r', 'o', 'k', 'e'])
                {
                    return CssPropertyId.Stroke;
                }

                return null;
            case 'w':
                if (name is [_, 'i', 'd', 'o', 'w', 's'])
                {
                    return CssPropertyId.Widows;
                }

                return null;
            default:
                return null;
        }
    }

    private static CssPropertyId? FindWithLength7(ReadOnlySpan<char> name)
    {
        switch (name[2])
        {
            case 'a':
                if (name is ['o', 'p', _, 'c', 'i', 't', 'y'])
                {
                    return CssPropertyId.Opacity;
                }

                return null;
            case 'd':
                if (name is ['p', 'a', _, 'd', 'i', 'n', 'g'])
                {
                    return CssPropertyId.Padding;
                }

                return null;
            case 'e':
                if (name is ['o', 'v', _, 'r', 'l', 'a', 'y'])
                {
                    return CssPropertyId.Overlay;
                }

                return null;
            case 'i':
                if (name is ['z', '-', _, 'n', 'd', 'e', 'x'])
                {
                    return CssPropertyId.ZIndex;
                }

                return null;
            case 'l':
                if (name is ['c', 'o', _, 'u', 'm', 'n', 's'])
                {
                    return CssPropertyId.Columns;
                }

                return null;
            case 'n':
                switch (name[4])
                {
                    case 'a':
                        if (name is ['c', 'o', _, 't', _, 'i', 'n'])
                        {
                            return CssPropertyId.Contain;
                        }

                        return null;
                    case 'e':
                        if (name is ['c', 'o', _, 't', _, 'n', 't'])
                        {
                            return CssPropertyId.Content;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'p':
                switch (name[0])
                {
                    case 'h':
                        if (name is [_, 'y', _, 'h', 'e', 'n', 's'])
                        {
                            return CssPropertyId.Hyphens;
                        }

                        return null;
                    case 'o':
                        if (name is [_, 'r', _, 'h', 'a', 'n', 's'])
                        {
                            return CssPropertyId.Orphans;
                        }

                        return null;
                    default:
                        return null;
                }
            case 's':
                if (name is ['d', 'i', _, 'p', 'l', 'a', 'y'])
                {
                    return CssPropertyId.Display;
                }

                return null;
            case 't':
                if (name is ['o', 'u', _, 'l', 'i', 'n', 'e'])
                {
                    return CssPropertyId.Outline;
                }

                return null;
            case 'w':
                if (name is ['r', 'o', _, '-', 'g', 'a', 'p'])
                {
                    return CssPropertyId.RowGap;
                }

                return null;
            default:
                return null;
        }
    }

    private static CssPropertyId? FindWithLength8(ReadOnlySpan<char> name)
    {
        switch (name[5])
        {
            case 'b':
                if (name is ['t', 'e', 'x', 't', '-', _, 'o', 'x'])
                {
                    return CssPropertyId.TextBox;
                }

                return null;
            case 'f':
                if (name is ['t', 'e', 'x', 't', '-', _, 'i', 't'])
                {
                    return CssPropertyId.TextFit;
                }

                return null;
            case 'g':
                if (name is ['g', 'r', 'i', 'd', '-', _, 'a', 'p'])
                {
                    return CssPropertyId.Gap;
                }

                return null;
            case 'i':
                switch (name[0])
                {
                    case 'p':
                        if (name is [_, 'o', 's', 'i', 't', _, 'o', 'n'])
                        {
                            return CssPropertyId.Position;
                        }

                        return null;
                    case 't':
                        if (name is [_, 'a', 'b', '-', 's', _, 'z', 'e'])
                        {
                            return CssPropertyId.TabSize;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'l':
                if (name is ['o', 'v', 'e', 'r', 'f', _, 'o', 'w'])
                {
                    return CssPropertyId.Overflow;
                }

                return null;
            case 'r':
                if (name is ['g', 'r', 'i', 'd', '-', _, 'o', 'w'])
                {
                    return CssPropertyId.GridRow;
                }

                return null;
            case 'u':
                if (name is ['r', 'o', 'w', '-', 'r', _, 'l', 'e'])
                {
                    return CssPropertyId.RowRule;
                }

                return null;
            default:
                return null;
        }
    }

    private static CssPropertyId? FindWithLength9(ReadOnlySpan<char> name)
    {
        switch (name[5])
        {
            case 'a':
                if (name is ['g', 'r', 'i', 'd', '-', _, 'r', 'e', 'a'])
                {
                    return CssPropertyId.GridArea;
                }

                return null;
            case 'c':
                if (name is ['m', 'a', 's', 'k', '-', _, 'l', 'i', 'p'])
                {
                    return CssPropertyId.MaskClip;
                }

                return null;
            case 'f':
                switch (name[0])
                {
                    case 'f':
                        if (name is [_, 'l', 'e', 'x', '-', _, 'l', 'o', 'w'])
                        {
                            return CssPropertyId.FlexFlow;
                        }

                        return null;
                    case 't':
                        if (name is [_, 'r', 'a', 'n', 's', _, 'o', 'r', 'm'])
                        {
                            return CssPropertyId.Transform;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'g':
                if (name is ['f', 'l', 'e', 'x', '-', _, 'r', 'o', 'w'])
                {
                    return CssPropertyId.FlexGrow;
                }

                return null;
            case 'i':
                switch (name[1])
                {
                    case 'a':
                        if (name is ['m', _, 'x', '-', 'w', _, 'd', 't', 'h'])
                        {
                            return CssPropertyId.MaxWidth;
                        }

                        return null;
                    case 'i':
                        if (name is ['m', _, 'n', '-', 'w', _, 'd', 't', 'h'])
                        {
                            return CssPropertyId.MinWidth;
                        }

                        return null;
                    case 'o':
                        if (name is ['c', _, 'n', 't', 'a', _, 'n', 'e', 'r'])
                        {
                            return CssPropertyId.Container;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'l':
                if (name is ['t', 'r', 'a', 'n', 's', _, 'a', 't', 'e'])
                {
                    return CssPropertyId.Translate;
                }

                return null;
            case 'm':
                if (name is ['m', 'a', 's', 'k', '-', _, 'o', 'd', 'e'])
                {
                    return CssPropertyId.MaskMode;
                }

                return null;
            case 'p':
                if (name is ['c', 'l', 'i', 'p', '-', _, 'a', 't', 'h'])
                {
                    return CssPropertyId.ClipPath;
                }

                return null;
            case 'r':
                switch (name[0])
                {
                    case 'c':
                        if (name is [_, 'l', 'i', 'p', '-', _, 'u', 'l', 'e'])
                        {
                            return CssPropertyId.ClipRule;
                        }

                        return null;
                    case 'f':
                        if (name is [_, 'i', 'l', 'l', '-', _, 'u', 'l', 'e'])
                        {
                            return CssPropertyId.FillRule;
                        }

                        return null;
                    default:
                        return null;
                }
            case 's':
                switch (name[0])
                {
                    case 'f':
                        if (name is [_, 'o', 'n', 't', '-', _, 'i', 'z', 'e'])
                        {
                            return CssPropertyId.FontSize;
                        }

                        return null;
                    case 'm':
                        if (name is [_, 'a', 's', 'k', '-', _, 'i', 'z', 'e'])
                        {
                            return CssPropertyId.MaskSize;
                        }

                        return null;
                    default:
                        return null;
                }
            case 't':
                switch (name[0])
                {
                    case 'a':
                        if (name is [_, 'n', 'i', 'm', 'a', _, 'i', 'o', 'n'])
                        {
                            return CssPropertyId.Animation;
                        }

                        return null;
                    case 'd':
                        if (name is [_, 'i', 'r', 'e', 'c', _, 'i', 'o', 'n'])
                        {
                            return CssPropertyId.Direction;
                        }

                        return null;
                    case 'i':
                        if (name is [_, 's', 'o', 'l', 'a', _, 'i', 'o', 'n'])
                        {
                            return CssPropertyId.Isolation;
                        }

                        return null;
                    case 'm':
                        if (name is [_, 'a', 's', 'k', '-', _, 'y', 'p', 'e'])
                        {
                            return CssPropertyId.MaskType;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'w':
                switch (name[0])
                {
                    case 'f':
                        if (name is [_, 'l', 'e', 'x', '-', _, 'r', 'a', 'p'])
                        {
                            return CssPropertyId.FlexWrap;
                        }

                        return null;
                    case 't':
                        if (name is [_, 'e', 'x', 't', '-', _, 'r', 'a', 'p'])
                        {
                            return CssPropertyId.TextWrap;
                        }

                        return null;
                    case 'w':
                        if (name is [_, 'o', 'r', 'd', '-', _, 'r', 'a', 'p'])
                        {
                            return CssPropertyId.OverflowWrap;
                        }

                        return null;
                    default:
                        return null;
                }
            default:
                return null;
        }
    }

    private static CssPropertyId? FindWithLength10(ReadOnlySpan<char> name)
    {
        switch (name[3])
        {
            case '-':
                switch (name[1])
                {
                    case 'a':
                        if (name is ['m', _, 'x', _, 'h', 'e', 'i', 'g', 'h', 't'])
                        {
                            return CssPropertyId.MaxHeight;
                        }

                        return null;
                    case 'i':
                        if (name is ['m', _, 'n', _, 'h', 'e', 'i', 'g', 'h', 't'])
                        {
                            return CssPropertyId.MinHeight;
                        }

                        return null;
                    case 'o':
                        switch (name[5])
                        {
                            case 'h':
                                if (name is ['b', _, 'x', _, 's', _, 'a', 'd', 'o', 'w'])
                                {
                                    return CssPropertyId.BoxShadow;
                                }

                                return null;
                            case 'i':
                                if (name is ['b', _, 'x', _, 's', _, 'z', 'i', 'n', 'g'])
                                {
                                    return CssPropertyId.BoxSizing;
                                }

                                return null;
                            default:
                                return null;
                        }
                    case 'p':
                        if (name is ['a', _, 'p', _, 'r', 'e', 'g', 'i', 'o', 'n'])
                        {
                            return CssPropertyId.AppRegion;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'c':
                switch (name[0])
                {
                    case 'b':
                        if (name is [_, 'l', 'o', _, 'k', '-', 's', 'i', 'z', 'e'])
                        {
                            return CssPropertyId.BlockSize;
                        }

                        return null;
                    case 'p':
                        if (name is [_, 'l', 'a', _, 'e', '-', 's', 'e', 'l', 'f'])
                        {
                            return CssPropertyId.PlaceSelf;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'd':
                switch (name[0])
                {
                    case 'b':
                        if (name is [_, 'o', 'r', _, 'e', 'r', '-', 't', 'o', 'p'])
                        {
                            return CssPropertyId.BorderTop;
                        }

                        return null;
                    case 'w':
                        if (name is [_, 'o', 'r', _, '-', 'b', 'r', 'e', 'a', 'k'])
                        {
                            return CssPropertyId.WordBreak;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'e':
                switch (name[5])
                {
                    case 'b':
                        switch (name[0])
                        {
                            case 'l':
                                if (name is [_, 'i', 'n', _, '-', _, 'r', 'e', 'a', 'k'])
                                {
                                    return CssPropertyId.LineBreak;
                                }

                                return null;
                            case 'r':
                                if (name is [_, 'u', 'l', _, '-', _, 'r', 'e', 'a', 'k'])
                                {
                                    return CssPropertyId.RuleBreak;
                                }

                                return null;
                            default:
                                return null;
                        }
                    case 'c':
                        if (name is ['r', 'u', 'l', _, '-', _, 'o', 'l', 'o', 'r'])
                        {
                            return CssPropertyId.RuleColor;
                        }

                        return null;
                    case 'i':
                        if (name is ['r', 'u', 'l', _, '-', _, 'n', 's', 'e', 't'])
                        {
                            return CssPropertyId.RuleInset;
                        }

                        return null;
                    case 'r':
                        if (name is ['a', 'p', 'p', _, 'a', _, 'a', 'n', 'c', 'e'])
                        {
                            return CssPropertyId.Appearance;
                        }

                        return null;
                    case 's':
                        if (name is ['r', 'u', 'l', _, '-', _, 't', 'y', 'l', 'e'])
                        {
                            return CssPropertyId.RuleStyle;
                        }

                        return null;
                    case 't':
                        if (name is ['o', 'b', 'j', _, 'c', _, '-', 'f', 'i', 't'])
                        {
                            return CssPropertyId.ObjectFit;
                        }

                        return null;
                    case 'w':
                        if (name is ['r', 'u', 'l', _, '-', _, 'i', 'd', 't', 'h'])
                        {
                            return CssPropertyId.RuleWidth;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'g':
                switch (name[0])
                {
                    case 'a':
                        if (name is [_, 'l', 'i', _, 'n', '-', 's', 'e', 'l', 'f'])
                        {
                            return CssPropertyId.AlignSelf;
                        }

                        return null;
                    case 'm':
                        if (name is [_, 'a', 'r', _, 'i', 'n', '-', 't', 'o', 'p'])
                        {
                            return CssPropertyId.MarginTop;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'h':
                switch (name[6])
                {
                    case 'e':
                        if (name is ['m', 'a', 't', _, '-', 'd', _, 'p', 't', 'h'])
                        {
                            return CssPropertyId.MathDepth;
                        }

                        return null;
                    case 'h':
                        if (name is ['m', 'a', 't', _, '-', 's', _, 'i', 'f', 't'])
                        {
                            return CssPropertyId.MathShift;
                        }

                        return null;
                    case 't':
                        if (name is ['m', 'a', 't', _, '-', 's', _, 'y', 'l', 'e'])
                        {
                            return CssPropertyId.MathStyle;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'i':
                if (name is ['v', 'i', 's', _, 'b', 'i', 'l', 'i', 't', 'y'])
                {
                    return CssPropertyId.Visibility;
                }

                return null;
            case 'k':
                switch (name[7])
                {
                    case 'a':
                        if (name is ['m', 'a', 's', _, '-', 'i', 'm', _, 'g', 'e'])
                        {
                            return CssPropertyId.MaskImage;
                        }

                        return null;
                    case 'e':
                        if (name is ['m', 'a', 'r', _, 'e', 'r', '-', _, 'n', 'd'])
                        {
                            return CssPropertyId.MarkerEnd;
                        }

                        return null;
                    case 'm':
                        if (name is ['m', 'a', 'r', _, 'e', 'r', '-', _, 'i', 'd'])
                        {
                            return CssPropertyId.MarkerMid;
                        }

                        return null;
                    case 'u':
                        if (name is ['b', 'a', 'c', _, 'g', 'r', 'o', _, 'n', 'd'])
                        {
                            return CssPropertyId.Background;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'n':
                if (name is ['t', 'r', 'a', _, 's', 'i', 't', 'i', 'o', 'n'])
                {
                    return CssPropertyId.Transition;
                }

                return null;
            case 'p':
                if (name is ['s', 't', 'o', _, '-', 'c', 'o', 'l', 'o', 'r'])
                {
                    return CssPropertyId.StopColor;
                }

                return null;
            case 'r':
                switch (name[9])
                {
                    case 'x':
                        if (name is ['o', 'v', 'e', _, 'f', 'l', 'o', 'w', '-', _])
                        {
                            return CssPropertyId.OverflowX;
                        }

                        return null;
                    case 'y':
                        if (name is ['o', 'v', 'e', _, 'f', 'l', 'o', 'w', '-', _])
                        {
                            return CssPropertyId.OverflowY;
                        }

                        return null;
                    default:
                        return null;
                }
            case 't':
                switch (name[0])
                {
                    case 'f':
                        if (name is [_, 'o', 'n', _, '-', 's', 't', 'y', 'l', 'e'])
                        {
                            return CssPropertyId.FontStyle;
                        }

                        return null;
                    case 'l':
                        if (name is [_, 'i', 's', _, '-', 's', 't', 'y', 'l', 'e'])
                        {
                            return CssPropertyId.ListStyle;
                        }

                        return null;
                    case 't':
                        if (name is [_, 'e', 'x', _, '-', 'a', 'l', 'i', 'g', 'n'])
                        {
                            return CssPropertyId.TextAlign;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'u':
                if (name is ['c', 'o', 'l', _, 'm', 'n', '-', 'g', 'a', 'p'])
                {
                    return CssPropertyId.ColumnGap;
                }

                return null;
            case 'x':
                if (name is ['f', 'l', 'e', _, '-', 'b', 'a', 's', 'i', 's'])
                {
                    return CssPropertyId.FlexBasis;
                }

                return null;
            case 'y':
                if (name is ['r', 'u', 'b', _, '-', 'a', 'l', 'i', 'g', 'n'])
                {
                    return CssPropertyId.RubyAlign;
                }

                return null;
            default:
                return null;
        }
    }

    private static CssPropertyId? FindWithLength11(ReadOnlySpan<char> name)
    {
        switch (name[7])
        {
            case '-':
                switch (name[0])
                {
                    case 'c':
                        if (name is [_, 'o', 'u', 'n', 't', 'e', 'r', _, 's', 'e', 't'])
                        {
                            return CssPropertyId.CounterSet;
                        }

                        return null;
                    case 'p':
                        if (name is [_, 'a', 'd', 'd', 'i', 'n', 'g', _, 't', 'o', 'p'])
                        {
                            return CssPropertyId.PaddingTop;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'a':
                switch (name[0])
                {
                    case 't':
                        if (name is [_, 'e', 'x', 't', '-', 's', 'h', _, 'd', 'o', 'w'])
                        {
                            return CssPropertyId.TextShadow;
                        }

                        return null;
                    case 'w':
                        if (name is [_, 'i', 'l', 'l', '-', 'c', 'h', _, 'n', 'g', 'e'])
                        {
                            return CssPropertyId.WillChange;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'c':
                if (name is ['t', 'e', 'x', 't', '-', 'a', 'n', _, 'h', 'o', 'r'])
                {
                    return CssPropertyId.TextAnchor;
                }

                return null;
            case 'd':
                switch (name[0])
                {
                    case 't':
                        if (name is [_, 'e', 'x', 't', '-', 'i', 'n', _, 'e', 'n', 't'])
                        {
                            return CssPropertyId.TextIndent;
                        }

                        return null;
                    case 'w':
                        if (name is [_, 'i', 'n', 'd', 'o', 'w', '-', _, 'r', 'a', 'g'])
                        {
                            return CssPropertyId.WindowDrag;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'e':
                if (name is ['e', 'm', 'p', 't', 'y', '-', 'c', _, 'l', 'l', 's'])
                {
                    return CssPropertyId.EmptyCells;
                }

                return null;
            case 'f':
                switch (name[0])
                {
                    case 'b':
                        if (name is [_, 'r', 'e', 'a', 'k', '-', 'a', _, 't', 'e', 'r'])
                        {
                            return CssPropertyId.BreakAfter;
                        }

                        return null;
                    case 'c':
                        if (name is [_, 'o', 'l', 'u', 'm', 'n', '-', _, 'i', 'l', 'l'])
                        {
                            return CssPropertyId.ColumnFill;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'h':
                if (name is ['c', 'a', 'r', 'e', 't', '-', 's', _, 'a', 'p', 'e'])
                {
                    return CssPropertyId.CaretShape;
                }

                return null;
            case 'i':
                switch (name[0])
                {
                    case 'f':
                        if (name is [_, 'o', 'n', 't', '-', 'w', 'e', _, 'g', 'h', 't'])
                        {
                            return CssPropertyId.FontWeight;
                        }

                        return null;
                    case 'l':
                        if (name is [_, 'i', 'n', 'e', '-', 'h', 'e', _, 'g', 'h', 't'])
                        {
                            return CssPropertyId.LineHeight;
                        }

                        return null;
                    case 'm':
                        if (name is [_, 'a', 's', 'k', '-', 'o', 'r', _, 'g', 'i', 'n'])
                        {
                            return CssPropertyId.MaskOrigin;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'l':
                switch (name[0])
                {
                    case 'b':
                        if (name is [_, 'o', 'r', 'd', 'e', 'r', '-', _, 'e', 'f', 't'])
                        {
                            return CssPropertyId.BorderLeft;
                        }

                        return null;
                    case 'g':
                        if (name is [_, 'r', 'i', 'd', '-', 'c', 'o', _, 'u', 'm', 'n'])
                        {
                            return CssPropertyId.GridColumn;
                        }

                        return null;
                    case 'i':
                        if (name is [_, 'n', 's', 'e', 't', '-', 'b', _, 'o', 'c', 'k'])
                        {
                            return CssPropertyId.InsetBlock;
                        }

                        return null;
                    case 'm':
                        if (name is [_, 'a', 'r', 'g', 'i', 'n', '-', _, 'e', 'f', 't'])
                        {
                            return CssPropertyId.MarginLeft;
                        }

                        return null;
                    case 'u':
                        if (name is [_, 's', 'e', 'r', '-', 's', 'e', _, 'e', 'c', 't'])
                        {
                            return CssPropertyId.UserSelect;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'm':
                if (name is ['f', 'o', 'n', 't', '-', 'f', 'a', _, 'i', 'l', 'y'])
                {
                    return CssPropertyId.FontFamily;
                }

                return null;
            case 'n':
                if (name is ['a', 'n', 'c', 'h', 'o', 'r', '-', _, 'a', 'm', 'e'])
                {
                    return CssPropertyId.AnchorName;
                }

                return null;
            case 'o':
                switch (name[0])
                {
                    case 'c':
                        if (name is [_, 'a', 'r', 'e', 't', '-', 'c', _, 'l', 'o', 'r'])
                        {
                            return CssPropertyId.CaretColor;
                        }

                        return null;
                    case 'f':
                        if (name is [_, 'l', 'o', 'o', 'd', '-', 'c', _, 'l', 'o', 'r'])
                        {
                            return CssPropertyId.FloodColor;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'p':
                switch (name[0])
                {
                    case 'm':
                        if (name is [_, 'a', 's', 'k', '-', 'r', 'e', _, 'e', 'a', 't'])
                        {
                            return CssPropertyId.MaskRepeat;
                        }

                        return null;
                    case 'o':
                        if (name is [_, 'f', 'f', 's', 'e', 't', '-', _, 'a', 't', 'h'])
                        {
                            return CssPropertyId.OffsetPath;
                        }

                        return null;
                    case 'w':
                        if (name is [_, 'h', 'i', 't', 'e', '-', 's', _, 'a', 'c', 'e'])
                        {
                            return CssPropertyId.WhiteSpace;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'r':
                switch (name[0])
                {
                    case 'c':
                        if (name is [_, 'o', 'l', 'u', 'm', 'n', '-', _, 'u', 'l', 'e'])
                        {
                            return CssPropertyId.ColumnRule;
                        }

                        return null;
                    case 'f':
                        if (name is [_, 'l', 'e', 'x', '-', 's', 'h', _, 'i', 'n', 'k'])
                        {
                            return CssPropertyId.FlexShrink;
                        }

                        return null;
                    case 'p':
                        if (name is [_, 'a', 'i', 'n', 't', '-', 'o', _, 'd', 'e', 'r'])
                        {
                            return CssPropertyId.PaintOrder;
                        }

                        return null;
                    default:
                        return null;
                }
            case 's':
                switch (name[0])
                {
                    case 'c':
                        if (name is [_, 'o', 'l', 'u', 'm', 'n', '-', _, 'p', 'a', 'n'])
                        {
                            return CssPropertyId.ColumnSpan;
                        }

                        return null;
                    case 'i':
                        if (name is [_, 'n', 'l', 'i', 'n', 'e', '-', _, 'i', 'z', 'e'])
                        {
                            return CssPropertyId.InlineSize;
                        }

                        return null;
                    default:
                        return null;
                }
            case 't':
                switch (name[4])
                {
                    case 'e':
                        if (name is ['p', 'l', 'a', 'c', _, '-', 'i', _, 'e', 'm', 's'])
                        {
                            return CssPropertyId.PlaceItems;
                        }

                        return null;
                    case 'i':
                        if (name is ['m', 'a', 'r', 'g', _, 'n', '-', _, 'r', 'i', 'm'])
                        {
                            return CssPropertyId.MarginTrim;
                        }

                        return null;
                    case 'n':
                        if (name is ['a', 'l', 'i', 'g', _, '-', 'i', _, 'e', 'm', 's'])
                        {
                            return CssPropertyId.AlignItems;
                        }

                        return null;
                    case 'p':
                        if (name is ['p', 'e', 'r', 's', _, 'e', 'c', _, 'i', 'v', 'e'])
                        {
                            return CssPropertyId.Perspective;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'w':
                if (name is ['c', 'o', 'l', 'u', 'm', 'n', '-', _, 'r', 'a', 'p'])
                {
                    return CssPropertyId.ColumnWrap;
                }

                return null;
            default:
                return null;
        }
    }

    private static CssPropertyId? FindWithLength12(ReadOnlySpan<char> name)
    {
        switch (name[8])
        {
            case '-':
                switch (name[9])
                {
                    case 'e':
                        if (name is ['g', 'r', 'i', 'd', '-', 'r', 'o', 'w', _, _, 'n', 'd'])
                        {
                            return CssPropertyId.GridRowEnd;
                        }

                        return null;
                    case 'g':
                        if (name is ['g', 'r', 'i', 'd', '-', 'r', 'o', 'w', _, _, 'a', 'p'])
                        {
                            return CssPropertyId.RowGap;
                        }

                        return null;
                    case 't':
                        if (name is ['p', 'o', 's', 'i', 't', 'i', 'o', 'n', _, _, 'r', 'y'])
                        {
                            return CssPropertyId.PositionTry;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'a':
                if (name is ['a', 's', 'p', 'e', 'c', 't', '-', 'r', _, 't', 'i', 'o'])
                {
                    return CssPropertyId.AspectRatio;
                }

                return null;
            case 'b':
                if (name is ['u', 'n', 'i', 'c', 'o', 'd', 'e', '-', _, 'i', 'd', 'i'])
                {
                    return CssPropertyId.UnicodeBidi;
                }

                return null;
            case 'c':
                switch (name[0])
                {
                    case 'a':
                        if (name is [_, 'n', 'c', 'h', 'o', 'r', '-', 's', _, 'o', 'p', 'e'])
                        {
                            return CssPropertyId.AnchorScope;
                        }

                        return null;
                    case 'f':
                        if (name is [_, 'i', 'l', 'l', '-', 'o', 'p', 'a', _, 'i', 't', 'y'])
                        {
                            return CssPropertyId.FillOpacity;
                        }

                        return null;
                    case 's':
                        if (name is [_, 't', 'o', 'p', '-', 'o', 'p', 'a', _, 'i', 't', 'y'])
                        {
                            return CssPropertyId.StopOpacity;
                        }

                        return null;
                    case 'w':
                        if (name is [_, 'o', 'r', 'd', '-', 's', 'p', 'a', _, 'i', 'n', 'g'])
                        {
                            return CssPropertyId.WordSpacing;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'e':
                switch (name[5])
                {
                    case 'p':
                        if (name is ['f', 'o', 'n', 't', '-', _, 'a', 'l', _, 't', 't', 'e'])
                        {
                            return CssPropertyId.FontPalette;
                        }

                        return null;
                    case 's':
                        if (name is ['f', 'o', 'n', 't', '-', _, 't', 'r', _, 't', 'c', 'h'])
                        {
                            return CssPropertyId.FontStretch;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'f':
                switch (name[0])
                {
                    case '-':
                        if (name is [_, 'w', 'e', 'b', 'k', 'i', 't', '-', _, 'l', 'e', 'x'])
                        {
                            return CssPropertyId.Flex;
                        }

                        return null;
                    case 'b':
                        if (name is [_, 'r', 'e', 'a', 'k', '-', 'b', 'e', _, 'o', 'r', 'e'])
                        {
                            return CssPropertyId.BreakBefore;
                        }

                        return null;
                    case 'r':
                        if (name is [_, 'e', 'a', 'd', 'i', 'n', 'g', '-', _, 'l', 'o', 'w'])
                        {
                            return CssPropertyId.ReadingFlow;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'h':
                switch (name[3])
                {
                    case 'd':
                        if (name is ['b', 'o', 'r', _, 'e', 'r', '-', 's', _, 'a', 'p', 'e'])
                        {
                            return CssPropertyId.BorderShape;
                        }

                        return null;
                    case 'n':
                        if (name is ['c', 'o', 'r', _, 'e', 'r', '-', 's', _, 'a', 'p', 'e'])
                        {
                            return CssPropertyId.CornerShape;
                        }

                        return null;
                    case 'o':
                        if (name is ['c', 'o', 'l', _, 'r', '-', 's', 'c', _, 'e', 'm', 'e'])
                        {
                            return CssPropertyId.ColorScheme;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'i':
                switch (name[0])
                {
                    case 'b':
                        switch (name[7])
                        {
                            case 'r':
                                if (name is [_, 'o', 'r', 'd', 'e', 'r', '-', _, _, 'g', 'h', 't'])
                                {
                                    return CssPropertyId.BorderRight;
                                }

                                return null;
                            case 'w':
                                if (name is [_, 'o', 'r', 'd', 'e', 'r', '-', _, _, 'd', 't', 'h'])
                                {
                                    return CssPropertyId.BorderWidth;
                                }

                                return null;
                            default:
                                return null;
                        }
                    case 'c':
                        if (name is [_, 'o', 'l', 'u', 'm', 'n', '-', 'w', _, 'd', 't', 'h'])
                        {
                            return CssPropertyId.ColumnWidth;
                        }

                        return null;
                    case 'f':
                        if (name is [_, 'o', 'n', 't', '-', 'v', 'a', 'r', _, 'a', 'n', 't'])
                        {
                            return CssPropertyId.FontVariant;
                        }

                        return null;
                    case 'm':
                        if (name is [_, 'a', 'r', 'g', 'i', 'n', '-', 'r', _, 'g', 'h', 't'])
                        {
                            return CssPropertyId.MarginRight;
                        }

                        return null;
                    case 's':
                        if (name is [_, 't', 'r', 'o', 'k', 'e', '-', 'w', _, 'd', 't', 'h'])
                        {
                            return CssPropertyId.StrokeWidth;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'l':
                switch (name[0])
                {
                    case 'b':
                        if (name is [_, 'o', 'r', 'd', 'e', 'r', '-', 'b', _, 'o', 'c', 'k'])
                        {
                            return CssPropertyId.BorderBlock;
                        }

                        return null;
                    case 'i':
                        if (name is [_, 'n', 's', 'e', 't', '-', 'i', 'n', _, 'i', 'n', 'e'])
                        {
                            return CssPropertyId.InsetInline;
                        }

                        return null;
                    case 'm':
                        if (name is [_, 'a', 'r', 'g', 'i', 'n', '-', 'b', _, 'o', 'c', 'k'])
                        {
                            return CssPropertyId.MarginBlock;
                        }

                        return null;
                    case 'p':
                        if (name is [_, 'a', 'd', 'd', 'i', 'n', 'g', '-', _, 'e', 'f', 't'])
                        {
                            return CssPropertyId.PaddingLeft;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'm':
                switch (name[0])
                {
                    case '-':
                        if (name is [_, 'w', 'e', 'b', 'k', 'i', 't', '-', _, 'a', 's', 'k'])
                        {
                            return CssPropertyId.Mask;
                        }

                        return null;
                    case 'b':
                        if (name is [_, 'o', 'r', 'd', 'e', 'r', '-', 'i', _, 'a', 'g', 'e'])
                        {
                            return CssPropertyId.BorderImage;
                        }

                        return null;
                    case 'w':
                        if (name is [_, 'r', 'i', 't', 'i', 'n', 'g', '-', _, 'o', 'd', 'e'])
                        {
                            return CssPropertyId.WritingMode;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'n':
                if (name is ['f', 'o', 'n', 't', '-', 'k', 'e', 'r', _, 'i', 'n', 'g'])
                {
                    return CssPropertyId.FontKerning;
                }

                return null;
            case 'o':
                switch (name[0])
                {
                    case 'a':
                        if (name is [_, 'c', 'c', 'e', 'n', 't', '-', 'c', _, 'l', 'o', 'r'])
                        {
                            return CssPropertyId.AccentColor;
                        }

                        return null;
                    case 'b':
                        if (name is [_, 'o', 'r', 'd', 'e', 'r', '-', 'c', _, 'l', 'o', 'r'])
                        {
                            return CssPropertyId.BorderColor;
                        }

                        return null;
                    case 'c':
                        if (name is [_, 'o', 'l', 'u', 'm', 'n', '-', 'c', _, 'u', 'n', 't'])
                        {
                            return CssPropertyId.ColumnCount;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'r':
                switch (name[0])
                {
                    case 'r':
                        if (name is [_, 'u', 'l', 'e', '-', 'o', 'v', 'e', _, 'l', 'a', 'p'])
                        {
                            return CssPropertyId.RuleOverlap;
                        }

                        return null;
                    case 's':
                        if (name is [_, 'h', 'a', 'p', 'e', '-', 'm', 'a', _, 'g', 'i', 'n'])
                        {
                            return CssPropertyId.ShapeMargin;
                        }

                        return null;
                    default:
                        return null;
                }
            case 's':
                switch (name[0])
                {
                    case 'b':
                        if (name is [_, 'r', 'e', 'a', 'k', '-', 'i', 'n', _, 'i', 'd', 'e'])
                        {
                            return CssPropertyId.BreakInside;
                        }

                        return null;
                    case 'c':
                        if (name is [_, 'a', 'p', 't', 'i', 'o', 'n', '-', _, 'i', 'd', 'e'])
                        {
                            return CssPropertyId.CaptionSide;
                        }

                        return null;
                    case 'j':
                        if (name is [_, 'u', 's', 't', 'i', 'f', 'y', '-', _, 'e', 'l', 'f'])
                        {
                            return CssPropertyId.JustifySelf;
                        }

                        return null;
                    default:
                        return null;
                }
            case 't':
                switch (name[3])
                {
                    case 'c':
                        if (name is ['t', 'o', 'u', _, 'h', '-', 'a', 'c', _, 'i', 'o', 'n'])
                        {
                            return CssPropertyId.TouchAction;
                        }

                        return null;
                    case 'd':
                        if (name is ['b', 'o', 'r', _, 'e', 'r', '-', 's', _, 'y', 'l', 'e'])
                        {
                            return CssPropertyId.BorderStyle;
                        }

                        return null;
                    case 'k':
                        if (name is ['m', 'a', 'r', _, 'e', 'r', '-', 's', _, 'a', 'r', 't'])
                        {
                            return CssPropertyId.MarkerStart;
                        }

                        return null;
                    case 't':
                        if (name is ['t', 'e', 'x', _, '-', 'j', 'u', 's', _, 'i', 'f', 'y'])
                        {
                            return CssPropertyId.TextJustify;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'y':
                if (name is ['t', 'a', 'b', 'l', 'e', '-', 'l', 'a', _, 'o', 'u', 't'])
                {
                    return CssPropertyId.TableLayout;
                }

                return null;
            case 'z':
                switch (name[1])
                {
                    case 'i':
                        if (name is ['f', _, 'e', 'l', 'd', '-', 's', 'i', _, 'i', 'n', 'g'])
                        {
                            return CssPropertyId.FieldSizing;
                        }

                        return null;
                    case 'r':
                        if (name is ['f', _, 'a', 'm', 'e', '-', 's', 'i', _, 'i', 'n', 'g'])
                        {
                            return CssPropertyId.FrameSizing;
                        }

                        return null;
                    default:
                        return null;
                }
            default:
                return null;
        }
    }

    private static CssPropertyId? FindWithLength13(ReadOnlySpan<char> name)
    {
        switch (name[3])
        {
            case 'b':
                if (name is ['-', 'w', 'e', _, 'k', 'i', 't', '-', 'o', 'r', 'd', 'e', 'r'])
                {
                    return CssPropertyId.Order;
                }

                return null;
            case 'c':
                if (name is ['p', 'l', 'a', _, 'e', '-', 'c', 'o', 'n', 't', 'e', 'n', 't'])
                {
                    return CssPropertyId.PlaceContent;
                }

                return null;
            case 'd':
                switch (name[11])
                {
                    case 'c':
                        if (name is ['p', 'a', 'd', _, 'i', 'n', 'g', '-', 'b', 'l', 'o', _, 'k'])
                        {
                            return CssPropertyId.PaddingBlock;
                        }

                        return null;
                    case 'e':
                        if (name is ['r', 'e', 'a', _, 'i', 'n', 'g', '-', 'o', 'r', 'd', _, 'r'])
                        {
                            return CssPropertyId.ReadingOrder;
                        }

                        return null;
                    case 'h':
                        if (name is ['p', 'a', 'd', _, 'i', 'n', 'g', '-', 'r', 'i', 'g', _, 't'])
                        {
                            return CssPropertyId.PaddingRight;
                        }

                        return null;
                    case 'n':
                        if (name is ['b', 'o', 'r', _, 'e', 'r', '-', 'i', 'n', 'l', 'i', _, 'e'])
                        {
                            return CssPropertyId.BorderInline;
                        }

                        return null;
                    case 'o':
                        if (name is ['b', 'o', 'r', _, 'e', 'r', '-', 'b', 'o', 't', 't', _, 'm'])
                        {
                            return CssPropertyId.BorderBottom;
                        }

                        return null;
                    case 't':
                        if (name is ['g', 'r', 'i', _, '-', 't', 'e', 'm', 'p', 'l', 'a', _, 'e'])
                        {
                            return CssPropertyId.GridTemplate;
                        }

                        return null;
                    case 'u':
                        if (name is ['b', 'o', 'r', _, 'e', 'r', '-', 'r', 'a', 'd', 'i', _, 's'])
                        {
                            return CssPropertyId.BorderRadius;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'e':
                if (name is ['i', 'n', 't', _, 'r', 'a', 'c', 't', 'i', 'v', 'i', 't', 'y'])
                {
                    return CssPropertyId.Interactivity;
                }

                return null;
            case 'g':
                switch (name[7])
                {
                    case '-':
                        if (name is ['t', 'r', 'i', _, 'g', 'e', 'r', _, 's', 'c', 'o', 'p', 'e'])
                        {
                            return CssPropertyId.TriggerScope;
                        }

                        return null;
                    case 'b':
                        if (name is ['m', 'a', 'r', _, 'i', 'n', '-', _, 'o', 't', 't', 'o', 'm'])
                        {
                            return CssPropertyId.MarginBottom;
                        }

                        return null;
                    case 'i':
                        if (name is ['m', 'a', 'r', _, 'i', 'n', '-', _, 'n', 'l', 'i', 'n', 'e'])
                        {
                            return CssPropertyId.MarginInline;
                        }

                        return null;
                    case 'o':
                        if (name is ['a', 'l', 'i', _, 'n', '-', 'c', _, 'n', 't', 'e', 'n', 't'])
                        {
                            return CssPropertyId.AlignContent;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'i':
                if (name is ['p', 'o', 's', _, 't', 'i', 'o', 'n', '-', 'a', 'r', 'e', 'a'])
                {
                    return CssPropertyId.PositionArea;
                }

                return null;
            case 'k':
                if (name is ['m', 'a', 's', _, '-', 'p', 'o', 's', 'i', 't', 'i', 'o', 'n'])
                {
                    return CssPropertyId.MaskPosition;
                }

                return null;
            case 'l':
                switch (name[8])
                {
                    case 'c':
                        if (name is ['o', 'u', 't', _, 'i', 'n', 'e', '-', _, 'o', 'l', 'o', 'r'])
                        {
                            return CssPropertyId.OutlineColor;
                        }

                        return null;
                    case 's':
                        if (name is ['o', 'u', 't', _, 'i', 'n', 'e', '-', _, 't', 'y', 'l', 'e'])
                        {
                            return CssPropertyId.OutlineStyle;
                        }

                        return null;
                    case 'w':
                        if (name is ['o', 'u', 't', _, 'i', 'n', 'e', '-', _, 'i', 'd', 't', 'h'])
                        {
                            return CssPropertyId.OutlineWidth;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'n':
                switch (name[0])
                {
                    case 'c':
                        if (name is [_, 'o', 'u', _, 't', 'e', 'r', '-', 'r', 'e', 's', 'e', 't'])
                        {
                            return CssPropertyId.CounterReset;
                        }

                        return null;
                    case 't':
                        if (name is [_, 'r', 'a', _, 's', 'f', 'o', 'r', 'm', '-', 'b', 'o', 'x'])
                        {
                            return CssPropertyId.TransformBox;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'o':
                switch (name[0])
                {
                    case 'f':
                        if (name is [_, 'l', 'o', _, 'd', '-', 'o', 'p', 'a', 'c', 'i', 't', 'y'])
                        {
                            return CssPropertyId.FloodOpacity;
                        }

                        return null;
                    case 's':
                        if (name is [_, 'c', 'r', _, 'l', 'l', '-', 'm', 'a', 'r', 'g', 'i', 'n'])
                        {
                            return CssPropertyId.ScrollMargin;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'p':
                if (name is ['s', 'h', 'a', _, 'e', '-', 'o', 'u', 't', 's', 'i', 'd', 'e'])
                {
                    return CssPropertyId.ShapeOutside;
                }

                return null;
            case 'r':
                if (name is ['o', 'v', 'e', _, 'f', 'l', 'o', 'w', '-', 'w', 'r', 'a', 'p'])
                {
                    return CssPropertyId.OverflowWrap;
                }

                return null;
            case 's':
                switch (name[7])
                {
                    case 'a':
                        if (name is ['o', 'f', 'f', _, 'e', 't', '-', _, 'n', 'c', 'h', 'o', 'r'])
                        {
                            return CssPropertyId.OffsetAnchor;
                        }

                        return null;
                    case 'r':
                        if (name is ['o', 'f', 'f', _, 'e', 't', '-', _, 'o', 't', 'a', 't', 'e'])
                        {
                            return CssPropertyId.OffsetRotate;
                        }

                        return null;
                    default:
                        return null;
                }
            case 't':
                switch (name[5])
                {
                    case 'b':
                        switch (name[9])
                        {
                            case 'e':
                                if (name is ['t', 'e', 'x', _, '-', _, 'o', 'x', '-', _, 'd', 'g', 'e'])
                                {
                                    return CssPropertyId.TextBoxEdge;
                                }

                                return null;
                            case 't':
                                if (name is ['t', 'e', 'x', _, '-', _, 'o', 'x', '-', _, 'r', 'i', 'm'])
                                {
                                    return CssPropertyId.TextBoxTrim;
                                }

                                return null;
                            default:
                                return null;
                        }
                    case 'e':
                        if (name is ['t', 'e', 'x', _, '-', _, 'm', 'p', 'h', 'a', 's', 'i', 's'])
                        {
                            return CssPropertyId.TextEmphasis;
                        }

                        return null;
                    case 'f':
                        if (name is ['j', 'u', 's', _, 'i', _, 'y', '-', 'i', 't', 'e', 'm', 's'])
                        {
                            return CssPropertyId.JustifyItems;
                        }

                        return null;
                    case 'o':
                        if (name is ['t', 'e', 'x', _, '-', _, 'v', 'e', 'r', 'f', 'l', 'o', 'w'])
                        {
                            return CssPropertyId.TextOverflow;
                        }

                        return null;
                    case 'r':
                        if (name is ['v', 'e', 'c', _, 'o', _, '-', 'e', 'f', 'f', 'e', 'c', 't'])
                        {
                            return CssPropertyId.VectorEffect;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'u':
                if (name is ['c', 'o', 'l', _, 'm', 'n', '-', 'h', 'e', 'i', 'g', 'h', 't'])
                {
                    return CssPropertyId.ColumnHeight;
                }

                return null;
            case 'w':
                if (name is ['v', 'i', 'e', _, '-', 't', 'i', 'm', 'e', 'l', 'i', 'n', 'e'])
                {
                    return CssPropertyId.ViewTimeline;
                }

                return null;
            case 'y':
                switch (name[5])
                {
                    case 'o':
                        if (name is ['r', 'u', 'b', _, '-', _, 'v', 'e', 'r', 'h', 'a', 'n', 'g'])
                        {
                            return CssPropertyId.RubyOverhang;
                        }

                        return null;
                    case 'p':
                        if (name is ['r', 'u', 'b', _, '-', _, 'o', 's', 'i', 't', 'i', 'o', 'n'])
                        {
                            return CssPropertyId.RubyPosition;
                        }

                        return null;
                    default:
                        return null;
                }
            default:
                return null;
        }
    }

    private static CssPropertyId? FindWithLength14(ReadOnlySpan<char> name)
    {
        switch (name[12])
        {
            case 'a':
                switch (name[1])
                {
                    case 'n':
                        if (name is ['i', _, 't', 'e', 'r', 'e', 's', 't', '-', 'd', 'e', 'l', _, 'y'])
                        {
                            return CssPropertyId.InterestDelay;
                        }

                        return null;
                    case 'o':
                        if (name is ['r', _, 'w', '-', 'r', 'u', 'l', 'e', '-', 'b', 'r', 'e', _, 'k'])
                        {
                            return CssPropertyId.RowRuleBreak;
                        }

                        return null;
                    case 't':
                        if (name is ['s', _, 'r', 'o', 'k', 'e', '-', 'l', 'i', 'n', 'e', 'c', _, 'p'])
                        {
                            return CssPropertyId.StrokeLinecap;
                        }

                        return null;
                    case 'u':
                        if (name is ['r', _, 'l', 'e', '-', 'i', 'n', 's', 'e', 't', '-', 'c', _, 'p'])
                        {
                            return CssPropertyId.RuleInsetCap;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'c':
                switch (name[0])
                {
                    case 'o':
                        if (name is [_, 'v', 'e', 'r', 'f', 'l', 'o', 'w', '-', 'b', 'l', 'o', _, 'k'])
                        {
                            return CssPropertyId.OverflowBlock;
                        }

                        return null;
                    case 't':
                        if (name is [_, 'e', 'x', 't', '-', 'a', 'u', 't', 'o', 's', 'p', 'a', _, 'e'])
                        {
                            return CssPropertyId.TextAutospace;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'd':
                switch (name[0])
                {
                    case 'm':
                        if (name is [_, 'i', 'x', '-', 'b', 'l', 'e', 'n', 'd', '-', 'm', 'o', _, 'e'])
                        {
                            return CssPropertyId.MixBlendMode;
                        }

                        return null;
                    case 't':
                        if (name is [_, 'e', 'x', 't', '-', 'w', 'r', 'a', 'p', '-', 'm', 'o', _, 'e'])
                        {
                            return CssPropertyId.TextWrapMode;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'e':
                switch (name[0])
                {
                    case '-':
                        if (name is [_, 'w', 'e', 'b', 'k', 'i', 't', '-', 'f', 'i', 'l', 't', _, 'r'])
                        {
                            return CssPropertyId.Filter;
                        }

                        return null;
                    case 'i':
                        if (name is [_, 'n', 'i', 't', 'i', 'a', 'l', '-', 'l', 'e', 't', 't', _, 'r'])
                        {
                            return CssPropertyId.InitialLetter;
                        }

                        return null;
                    case 'o':
                        if (name is [_, 'u', 't', 'l', 'i', 'n', 'e', '-', 'o', 'f', 'f', 's', _, 't'])
                        {
                            return CssPropertyId.OutlineOffset;
                        }

                        return null;
                    case 'r':
                        if (name is [_, 'o', 'w', '-', 'r', 'u', 'l', 'e', '-', 'i', 'n', 's', _, 't'])
                        {
                            return CssPropertyId.RowRuleInset;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'f':
                if (name is ['b', 'a', 's', 'e', 'l', 'i', 'n', 'e', '-', 's', 'h', 'i', _, 't'])
                {
                    return CssPropertyId.BaselineShift;
                }

                return null;
            case 'g':
                if (name is ['v', 'e', 'r', 't', 'i', 'c', 'a', 'l', '-', 'a', 'l', 'i', _, 'n'])
                {
                    return CssPropertyId.VerticalAlign;
                }

                return null;
            case 'i':
                if (name is ['f', 'o', 'n', 't', '-', 's', 'y', 'n', 't', 'h', 'e', 's', _, 's'])
                {
                    return CssPropertyId.FontSynthesis;
                }

                return null;
            case 'l':
                switch (name[0])
                {
                    case '-':
                        if (name is [_, 'w', 'e', 'b', 'k', 'i', 't', '-', 'l', 'o', 'c', 'a', _, 'e'])
                        {
                            return CssPropertyId.WebkitLocale;
                        }

                        return null;
                    case 'r':
                        if (name is [_, 'o', 'w', '-', 'r', 'u', 'l', 'e', '-', 's', 't', 'y', _, 'e'])
                        {
                            return CssPropertyId.RowRuleStyle;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'm':
                switch (name[0])
                {
                    case 'a':
                        if (name is [_, 'n', 'i', 'm', 'a', 't', 'i', 'o', 'n', '-', 'n', 'a', _, 'e'])
                        {
                            return CssPropertyId.AnimationName;
                        }

                        return null;
                    case 'c':
                        if (name is [_, 'o', 'n', 't', 'a', 'i', 'n', 'e', 'r', '-', 'n', 'a', _, 'e'])
                        {
                            return CssPropertyId.ContainerName;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'n':
                switch (name[0])
                {
                    case 'b':
                        if (name is [_, 'o', 'r', 'd', 'e', 'r', '-', 's', 'p', 'a', 'c', 'i', _, 'g'])
                        {
                            return CssPropertyId.BorderSpacing;
                        }

                        return null;
                    case 'l':
                        if (name is [_, 'e', 't', 't', 'e', 'r', '-', 's', 'p', 'a', 'c', 'i', _, 'g'])
                        {
                            return CssPropertyId.LetterSpacing;
                        }

                        return null;
                    case 'p':
                        if (name is [_, 'a', 'd', 'd', 'i', 'n', 'g', '-', 'i', 'n', 'l', 'i', _, 'e'])
                        {
                            return CssPropertyId.PaddingInline;
                        }

                        return null;
                    case 'r':
                        if (name is [_, 'u', 'l', 'e', '-', 'i', 'n', 's', 'e', 't', '-', 'e', _, 'd'])
                        {
                            return CssPropertyId.RuleInsetEnd;
                        }

                        return null;
                    case 's':
                        if (name is [_, 'c', 'r', 'o', 'l', 'l', '-', 'p', 'a', 'd', 'd', 'i', _, 'g'])
                        {
                            return CssPropertyId.ScrollPadding;
                        }

                        return null;
                    case 't':
                        if (name is [_, 'e', 'x', 't', '-', 'r', 'e', 'n', 'd', 'e', 'r', 'i', _, 'g'])
                        {
                            return CssPropertyId.TextRendering;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'o':
                switch (name[0])
                {
                    case 'f':
                        if (name is [_, 'l', 'e', 'x', '-', 'd', 'i', 'r', 'e', 'c', 't', 'i', _, 'n'])
                        {
                            return CssPropertyId.FlexDirection;
                        }

                        return null;
                    case 'g':
                        if (name is [_, 'r', 'i', 'd', '-', 'a', 'u', 't', 'o', '-', 'f', 'l', _, 'w'])
                        {
                            return CssPropertyId.GridAutoFlow;
                        }

                        return null;
                    case 'l':
                        if (name is [_, 'i', 'g', 'h', 't', 'i', 'n', 'g', '-', 'c', 'o', 'l', _, 'r'])
                        {
                            return CssPropertyId.LightingColor;
                        }

                        return null;
                    case 'p':
                        if (name is [_, 'a', 'd', 'd', 'i', 'n', 'g', '-', 'b', 'o', 't', 't', _, 'm'])
                        {
                            return CssPropertyId.PaddingBottom;
                        }

                        return null;
                    case 'r':
                        if (name is [_, 'o', 'w', '-', 'r', 'u', 'l', 'e', '-', 'c', 'o', 'l', _, 'r'])
                        {
                            return CssPropertyId.RowRuleColor;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'p':
                switch (name[0])
                {
                    case 'c':
                        if (name is [_, 'o', 'n', 't', 'a', 'i', 'n', 'e', 'r', '-', 't', 'y', _, 'e'])
                        {
                            return CssPropertyId.ContainerType;
                        }

                        return null;
                    case 't':
                        if (name is [_, 'i', 'm', 'e', 'l', 'i', 'n', 'e', '-', 's', 'c', 'o', _, 'e'])
                        {
                            return CssPropertyId.TimelineScope;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'r':
                switch (name[0])
                {
                    case 'g':
                        if (name is [_, 'r', 'i', 'd', '-', 'r', 'o', 'w', '-', 's', 't', 'a', _, 't'])
                        {
                            return CssPropertyId.GridRowStart;
                        }

                        return null;
                    case 't':
                        if (name is [_, 'e', 'x', 't', '-', 't', 'r', 'a', 'n', 's', 'f', 'o', _, 'm'])
                        {
                            return CssPropertyId.TextTransform;
                        }

                        return null;
                    default:
                        return null;
                }
            case 't':
                switch (name[0])
                {
                    case 'm':
                        if (name is [_, 'a', 's', 'k', '-', 'c', 'o', 'm', 'p', 'o', 's', 'i', _, 'e'])
                        {
                            return CssPropertyId.MaskComposite;
                        }

                        return null;
                    case 'p':
                        if (name is [_, 'o', 'i', 'n', 't', 'e', 'r', '-', 'e', 'v', 'e', 'n', _, 's'])
                        {
                            return CssPropertyId.PointerEvents;
                        }

                        return null;
                    case 'r':
                        if (name is [_, 'o', 'w', '-', 'r', 'u', 'l', 'e', '-', 'w', 'i', 'd', _, 'h'])
                        {
                            return CssPropertyId.RowRuleWidth;
                        }

                        return null;
                    case 's':
                        if (name is [_, 't', 'r', 'o', 'k', 'e', '-', 'o', 'p', 'a', 'c', 'i', _, 'y'])
                        {
                            return CssPropertyId.StrokeOpacity;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'w':
                if (name is ['g', 'r', 'i', 'd', '-', 'a', 'u', 't', 'o', '-', 'r', 'o', _, 's'])
                {
                    return CssPropertyId.GridAutoRows;
                }

                return null;
            case 'z':
                switch (name[1])
                {
                    case 'a':
                        if (name is ['m', _, 'x', '-', 'b', 'l', 'o', 'c', 'k', '-', 's', 'i', _, 'e'])
                        {
                            return CssPropertyId.MaxBlockSize;
                        }

                        return null;
                    case 'i':
                        if (name is ['m', _, 'n', '-', 'b', 'l', 'o', 'c', 'k', '-', 's', 'i', _, 'e'])
                        {
                            return CssPropertyId.MinBlockSize;
                        }

                        return null;
                    default:
                        return null;
                }
            default:
                return null;
        }
    }

    private static CssPropertyId? FindWithLength15(ReadOnlySpan<char> name)
    {
        switch (name[7])
        {
            case '-':
                switch (name[10])
                {
                    case 'a':
                        if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', _, 'o', 'p', _, 'c', 'i', 't', 'y'])
                        {
                            return CssPropertyId.Opacity;
                        }

                        return null;
                    case 'l':
                        if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', _, 'c', 'o', _, 'u', 'm', 'n', 's'])
                        {
                            return CssPropertyId.Columns;
                        }

                        return null;
                    case 'n':
                        if (name is ['j', 'u', 's', 't', 'i', 'f', 'y', _, 'c', 'o', _, 't', 'e', 'n', 't'])
                        {
                            return CssPropertyId.JustifyContent;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'a':
                switch (name[10])
                {
                    case 'c':
                        if (name is ['s', 'c', 'r', 'o', 'l', 'l', 'b', _, 'r', '-', _, 'o', 'l', 'o', 'r'])
                        {
                            return CssPropertyId.ScrollbarColor;
                        }

                        return null;
                    case 's':
                        if (name is ['t', 'e', 'x', 't', '-', 'w', 'r', _, 'p', '-', _, 't', 'y', 'l', 'e'])
                        {
                            return CssPropertyId.TextWrapStyle;
                        }

                        return null;
                    case 'w':
                        if (name is ['s', 'c', 'r', 'o', 'l', 'l', 'b', _, 'r', '-', _, 'i', 'd', 't', 'h'])
                        {
                            return CssPropertyId.ScrollbarWidth;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'b':
                if (name is ['s', 'c', 'r', 'o', 'l', 'l', '-', _, 'e', 'h', 'a', 'v', 'i', 'o', 'r'])
                {
                    return CssPropertyId.ScrollBehavior;
                }

                return null;
            case 'c':
                switch (name[0])
                {
                    case 'b':
                        if (name is [_, 'o', 'r', 'd', 'e', 'r', '-', _, 'o', 'l', 'l', 'a', 'p', 's', 'e'])
                        {
                            return CssPropertyId.BorderCollapse;
                        }

                        return null;
                    case 't':
                        if (name is [_, 'e', 'x', 't', '-', 'd', 'e', _, 'o', 'r', 'a', 't', 'i', 'o', 'n'])
                        {
                            return CssPropertyId.TextDecoration;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'd':
                if (name is ['o', 'f', 'f', 's', 'e', 't', '-', _, 'i', 's', 't', 'a', 'n', 'c', 'e'])
                {
                    return CssPropertyId.OffsetDistance;
                }

                return null;
            case 'e':
                switch (name[0])
                {
                    case 'b':
                        if (name is [_, 'a', 's', 'e', 'l', 'i', 'n', _, '-', 's', 'o', 'u', 'r', 'c', 'e'])
                        {
                            return CssPropertyId.BaselineSource;
                        }

                        return null;
                    case 'c':
                        if (name is [_, 'o', 'l', 'o', 'r', '-', 'r', _, 'n', 'd', 'e', 'r', 'i', 'n', 'g'])
                        {
                            return CssPropertyId.ColorRendering;
                        }

                        return null;
                    case 'i':
                        if (name is [_, 'm', 'a', 'g', 'e', '-', 'r', _, 'n', 'd', 'e', 'r', 'i', 'n', 'g'])
                        {
                            return CssPropertyId.ImageRendering;
                        }

                        return null;
                    case 's':
                        if (name is [_, 'h', 'a', 'p', 'e', '-', 'r', _, 'n', 'd', 'e', 'r', 'i', 'n', 'g'])
                        {
                            return CssPropertyId.ShapeRendering;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'i':
                switch (name[1])
                {
                    case 'a':
                        if (name is ['m', _, 'x', '-', 'i', 'n', 'l', _, 'n', 'e', '-', 's', 'i', 'z', 'e'])
                        {
                            return CssPropertyId.MaxInlineSize;
                        }

                        return null;
                    case 'e':
                        if (name is ['t', _, 'x', 't', '-', 'a', 'l', _, 'g', 'n', '-', 'l', 'a', 's', 't'])
                        {
                            return CssPropertyId.TextAlignLast;
                        }

                        return null;
                    case 'i':
                        if (name is ['m', _, 'n', '-', 'i', 'n', 'l', _, 'n', 'e', '-', 's', 'i', 'z', 'e'])
                        {
                            return CssPropertyId.MinInlineSize;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'l':
                switch (name[0])
                {
                    case 'g':
                        switch (name[12])
                        {
                            case 'e':
                                if (name is [_, 'r', 'i', 'd', '-', 'c', 'o', _, 'u', 'm', 'n', '-', _, 'n', 'd'])
                                {
                                    return CssPropertyId.GridColumnEnd;
                                }

                                return null;
                            case 'g':
                                if (name is [_, 'r', 'i', 'd', '-', 'c', 'o', _, 'u', 'm', 'n', '-', _, 'a', 'p'])
                                {
                                    return CssPropertyId.ColumnGap;
                                }

                                return null;
                            default:
                                return null;
                        }
                    case 'i':
                        if (name is [_, 'n', 's', 'e', 't', '-', 'b', _, 'o', 'c', 'k', '-', 'e', 'n', 'd'])
                        {
                            return CssPropertyId.InsetBlockEnd;
                        }

                        return null;
                    case 's':
                        if (name is [_, 't', 'r', 'o', 'k', 'e', '-', _, 'i', 'n', 'e', 'j', 'o', 'i', 'n'])
                        {
                            return CssPropertyId.StrokeLinejoin;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'n':
                switch (name[0])
                {
                    case 'c':
                        if (name is [_, 'a', 'r', 'e', 't', '-', 'a', _, 'i', 'm', 'a', 't', 'i', 'o', 'n'])
                        {
                            return CssPropertyId.CaretAnimation;
                        }

                        return null;
                    case 'f':
                        if (name is [_, 'l', 'e', 'x', '-', 'l', 'i', _, 'e', '-', 'c', 'o', 'u', 'n', 't'])
                        {
                            return CssPropertyId.FlexLineCount;
                        }

                        return null;
                    case 'p':
                        if (name is [_, 'o', 's', 'i', 't', 'i', 'o', _, '-', 'a', 'n', 'c', 'h', 'o', 'r'])
                        {
                            return CssPropertyId.PositionAnchor;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'o':
                switch (name[10])
                {
                    case 'd':
                        if (name is ['a', 'n', 'i', 'm', 'a', 't', 'i', _, 'n', '-', _, 'e', 'l', 'a', 'y'])
                        {
                            return CssPropertyId.AnimationDelay;
                        }

                        return null;
                    case 'r':
                        if (name is ['a', 'n', 'i', 'm', 'a', 't', 'i', _, 'n', '-', _, 'a', 'n', 'g', 'e'])
                        {
                            return CssPropertyId.AnimationRange;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'p':
                switch (name[1])
                {
                    case 'a':
                        if (name is ['b', _, 'c', 'k', 'd', 'r', 'o', _, '-', 'f', 'i', 'l', 't', 'e', 'r'])
                        {
                            return CssPropertyId.BackdropFilter;
                        }

                        return null;
                    case 'b':
                        if (name is ['o', _, 'j', 'e', 'c', 't', '-', _, 'o', 's', 'i', 't', 'i', 'o', 'n'])
                        {
                            return CssPropertyId.ObjectPosition;
                        }

                        return null;
                    case 'f':
                        if (name is ['o', _, 'f', 's', 'e', 't', '-', _, 'o', 's', 'i', 't', 'i', 'o', 'n'])
                        {
                            return CssPropertyId.OffsetPosition;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'r':
                if (name is ['t', 'r', 'a', 'n', 's', 'f', 'o', _, 'm', '-', 's', 't', 'y', 'l', 'e'])
                {
                    return CssPropertyId.TransformStyle;
                }

                return null;
            case 't':
                if (name is ['s', 'c', 'r', 'o', 'l', 'l', '-', _, 'i', 'm', 'e', 'l', 'i', 'n', 'e'])
                {
                    return CssPropertyId.ScrollTimeline;
                }

                return null;
            case 'u':
                switch (name[11])
                {
                    case 'c':
                        if (name is ['b', 'a', 'c', 'k', 'g', 'r', 'o', _, 'n', 'd', '-', _, 'l', 'i', 'p'])
                        {
                            return CssPropertyId.BackgroundClip;
                        }

                        return null;
                    case 's':
                        if (name is ['b', 'a', 'c', 'k', 'g', 'r', 'o', _, 'n', 'd', '-', _, 'i', 'z', 'e'])
                        {
                            return CssPropertyId.BackgroundSize;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'v':
                if (name is ['o', 'b', 'j', 'e', 'c', 't', '-', _, 'i', 'e', 'w', '-', 'b', 'o', 'x'])
                {
                    return CssPropertyId.ObjectViewBox;
                }

                return null;
            case 'w':
                switch (name[9])
                {
                    case 'a':
                        if (name is ['o', 'v', 'e', 'r', 'f', 'l', 'o', _, '-', _, 'n', 'c', 'h', 'o', 'r'])
                        {
                            return CssPropertyId.OverflowAnchor;
                        }

                        return null;
                    case 'i':
                        if (name is ['o', 'v', 'e', 'r', 'f', 'l', 'o', _, '-', _, 'n', 'l', 'i', 'n', 'e'])
                        {
                            return CssPropertyId.OverflowInline;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'y':
                if (name is ['l', 'i', 's', 't', '-', 's', 't', _, 'l', 'e', '-', 't', 'y', 'p', 'e'])
                {
                    return CssPropertyId.ListStyleType;
                }

                return null;
            default:
                return null;
        }
    }

    private static CssPropertyId? FindWithLength16(ReadOnlySpan<char> name)
    {
        switch (name[7])
        {
            case '-':
                switch (name[12])
                {
                    case 'f':
                        if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', _, 'b', 'o', 'x', '-', _, 'l', 'e', 'x'])
                        {
                            return CssPropertyId.WebkitBoxFlex;
                        }

                        return null;
                    case 'p':
                        if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', _, 'b', 'o', 'x', '-', _, 'a', 'c', 'k'])
                        {
                            return CssPropertyId.WebkitBoxPack;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'a':
                switch (name[6])
                {
                    case '-':
                        if (name is ['s', 'c', 'r', 'o', 'l', 'l', _, _, 'x', 'i', 's', '-', 'l', 'o', 'c', 'k'])
                        {
                            return CssPropertyId.ScrollAxisLock;
                        }

                        return null;
                    case 'b':
                        if (name is ['s', 'c', 'r', 'o', 'l', 'l', _, _, 'r', '-', 'g', 'u', 't', 't', 'e', 'r'])
                        {
                            return CssPropertyId.ScrollbarGutter;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'b':
                switch (name[0])
                {
                    case 'b':
                        if (name is [_, 'o', 'r', 'd', 'e', 'r', '-', _, 'l', 'o', 'c', 'k', '-', 'e', 'n', 'd'])
                        {
                            return CssPropertyId.BorderBlockEnd;
                        }

                        return null;
                    case 'm':
                        if (name is [_, 'a', 'r', 'g', 'i', 'n', '-', _, 'l', 'o', 'c', 'k', '-', 'e', 'n', 'd'])
                        {
                            return CssPropertyId.MarginBlockEnd;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'd':
                if (name is ['s', 't', 'r', 'o', 'k', 'e', '-', _, 'a', 's', 'h', 'a', 'r', 'r', 'a', 'y'])
                {
                    return CssPropertyId.StrokeDasharray;
                }

                return null;
            case 'e':
                switch (name[0])
                {
                    case 'p':
                        if (name is [_, 'a', 'g', 'e', '-', 'b', 'r', _, 'a', 'k', '-', 'a', 'f', 't', 'e', 'r'])
                        {
                            return CssPropertyId.PageBreakAfter;
                        }

                        return null;
                    case 't':
                        if (name is [_, 'i', 'm', 'e', 'l', 'i', 'n', _, '-', 't', 'r', 'i', 'g', 'g', 'e', 'r'])
                        {
                            return CssPropertyId.TimelineTrigger;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'i':
                switch (name[1])
                {
                    case 'a':
                        if (name is ['p', _, 'g', 'e', '-', 'o', 'r', _, 'e', 'n', 't', 'a', 't', 'i', 'o', 'n'])
                        {
                            return CssPropertyId.PageOrientation;
                        }

                        return null;
                    case 'e':
                        if (name is ['t', _, 'x', 't', '-', 'o', 'r', _, 'e', 'n', 't', 'a', 't', 'i', 'o', 'n'])
                        {
                            return CssPropertyId.TextOrientation;
                        }

                        return null;
                    case 'r':
                        if (name is ['t', _, 'a', 'n', 's', 'i', 't', _, 'o', 'n', '-', 'd', 'e', 'l', 'a', 'y'])
                        {
                            return CssPropertyId.TransitionDelay;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'l':
                if (name is ['i', 'n', 't', 'e', 'r', 'p', 'o', _, 'a', 't', 'e', '-', 's', 'i', 'z', 'e'])
                {
                    return CssPropertyId.InterpolateSize;
                }

                return null;
            case 'n':
                if (name is ['i', 'n', 's', 'e', 't', '-', 'i', _, 'l', 'i', 'n', 'e', '-', 'e', 'n', 'd'])
                {
                    return CssPropertyId.InsetInlineEnd;
                }

                return null;
            case 'o':
                if (name is ['-', 'e', 'p', 'u', 'b', '-', 'w', _, 'r', 'd', '-', 'b', 'r', 'e', 'a', 'k'])
                {
                    return CssPropertyId.WordBreak;
                }

                return null;
            case 'r':
                if (name is ['t', 'r', 'a', 'n', 's', 'f', 'o', _, 'm', '-', 'o', 'r', 'i', 'g', 'i', 'n'])
                {
                    return CssPropertyId.TransformOrigin;
                }

                return null;
            case 's':
                switch (name[13])
                {
                    case 'a':
                        if (name is ['r', 'u', 'l', 'e', '-', 'i', 'n', _, 'e', 't', '-', 's', 't', _, 'r', 't'])
                        {
                            return CssPropertyId.RuleInsetStart;
                        }

                        return null;
                    case 't':
                        if (name is ['s', 'c', 'r', 'o', 'l', 'l', '-', _, 'n', 'a', 'p', '-', 's', _, 'o', 'p'])
                        {
                            return CssPropertyId.ScrollSnapStop;
                        }

                        return null;
                    case 'y':
                        if (name is ['s', 'c', 'r', 'o', 'l', 'l', '-', _, 'n', 'a', 'p', '-', 't', _, 'p', 'e'])
                        {
                            return CssPropertyId.ScrollSnapType;
                        }

                        return null;
                    default:
                        return null;
                }
            case 't':
                switch (name[12])
                {
                    case 'h':
                        if (name is ['c', 'o', 'r', 'n', 'e', 'r', '-', _, 'o', 'p', '-', 's', _, 'a', 'p', 'e'])
                        {
                            return CssPropertyId.CornerTopShape;
                        }

                        return null;
                    case 'i':
                        if (name is ['b', 'o', 'r', 'd', 'e', 'r', '-', _, 'o', 'p', '-', 'w', _, 'd', 't', 'h'])
                        {
                            return CssPropertyId.BorderTopWidth;
                        }

                        return null;
                    case 'o':
                        if (name is ['b', 'o', 'r', 'd', 'e', 'r', '-', _, 'o', 'p', '-', 'c', _, 'l', 'o', 'r'])
                        {
                            return CssPropertyId.BorderTopColor;
                        }

                        return null;
                    case 't':
                        if (name is ['b', 'o', 'r', 'd', 'e', 'r', '-', _, 'o', 'p', '-', 's', _, 'y', 'l', 'e'])
                        {
                            return CssPropertyId.BorderTopStyle;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'u':
                switch (name[11])
                {
                    case 'c':
                        if (name is ['b', 'a', 'c', 'k', 'g', 'r', 'o', _, 'n', 'd', '-', _, 'o', 'l', 'o', 'r'])
                        {
                            return CssPropertyId.BackgroundColor;
                        }

                        return null;
                    case 'i':
                        if (name is ['b', 'a', 'c', 'k', 'g', 'r', 'o', _, 'n', 'd', '-', _, 'm', 'a', 'g', 'e'])
                        {
                            return CssPropertyId.BackgroundImage;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'y':
                if (name is ['l', 'i', 's', 't', '-', 's', 't', _, 'l', 'e', '-', 'i', 'm', 'a', 'g', 'e'])
                {
                    return CssPropertyId.ListStyleImage;
                }

                return null;
            case 'z':
                switch (name[0])
                {
                    case 'f':
                        if (name is [_, 'o', 'n', 't', '-', 's', 'i', _, 'e', '-', 'a', 'd', 'j', 'u', 's', 't'])
                        {
                            return CssPropertyId.FontSizeAdjust;
                        }

                        return null;
                    case 't':
                        if (name is [_, 'e', 'x', 't', '-', 's', 'i', _, 'e', '-', 'a', 'd', 'j', 'u', 's', 't'])
                        {
                            return CssPropertyId.TextSizeAdjust;
                        }

                        return null;
                    default:
                        return null;
                }
            default:
                return null;
        }
    }

    private static CssPropertyId? FindWithLength17(ReadOnlySpan<char> name)
    {
        switch (name[13])
        {
            case '-':
                switch (name[0])
                {
                    case 'b':
                        if (name is [_, 'o', 'r', 'd', 'e', 'r', '-', 'i', 'n', 'l', 'i', 'n', 'e', _, 'e', 'n', 'd'])
                        {
                            return CssPropertyId.BorderInlineEnd;
                        }

                        return null;
                    case 'm':
                        if (name is [_, 'a', 'r', 'g', 'i', 'n', '-', 'i', 'n', 'l', 'i', 'n', 'e', _, 'e', 'n', 'd'])
                        {
                            return CssPropertyId.MarginInlineEnd;
                        }

                        return null;
                    case 'p':
                        if (name is [_, 'a', 'd', 'd', 'i', 'n', 'g', '-', 'b', 'l', 'o', 'c', 'k', _, 'e', 'n', 'd'])
                        {
                            return CssPropertyId.PaddingBlockEnd;
                        }

                        return null;
                    case 's':
                        if (name is [_, 'c', 'r', 'o', 'l', 'l', '-', 'm', 'a', 'r', 'g', 'i', 'n', _, 't', 'o', 'p'])
                        {
                            return CssPropertyId.ScrollMarginTop;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'c':
                switch (name[0])
                {
                    case '-':
                        if (name is [_, 'w', 'e', 'b', 'k', 'i', 't', '-', 'm', 'a', 's', 'k', '-', _, 'l', 'i', 'p'])
                        {
                            return CssPropertyId.MaskClip;
                        }

                        return null;
                    case 'f':
                        if (name is [_, 'o', 'n', 't', '-', 'v', 'a', 'r', 'i', 'a', 'n', 't', '-', _, 'a', 'p', 's'])
                        {
                            return CssPropertyId.FontVariantCaps;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'd':
                if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', 'u', 's', 'e', 'r', '-', _, 'r', 'a', 'g'])
                {
                    return CssPropertyId.WebkitUserDrag;
                }

                return null;
            case 'f':
                switch (name[9])
                {
                    case 'k':
                        if (name is ['p', 'a', 'g', 'e', '-', 'b', 'r', 'e', 'a', _, '-', 'b', 'e', _, 'o', 'r', 'e'])
                        {
                            return CssPropertyId.PageBreakBefore;
                        }

                        return null;
                    case 'l':
                        if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', 'f', _, 'e', 'x', '-', _, 'l', 'o', 'w'])
                        {
                            return CssPropertyId.FlexFlow;
                        }

                        return null;
                    case 'r':
                        if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', 't', _, 'a', 'n', 's', _, 'o', 'r', 'm'])
                        {
                            return CssPropertyId.Transform;
                        }

                        return null;
                    case 's':
                        if (name is ['s', 't', 'r', 'o', 'k', 'e', '-', 'd', 'a', _, 'h', 'o', 'f', _, 's', 'e', 't'])
                        {
                            return CssPropertyId.StrokeDashoffset;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'g':
                switch (name[0])
                {
                    case '-':
                        if (name is [_, 'w', 'e', 'b', 'k', 'i', 't', '-', 'f', 'l', 'e', 'x', '-', _, 'r', 'o', 'w'])
                        {
                            return CssPropertyId.FlexGrow;
                        }

                        return null;
                    case 'a':
                        if (name is [_, 'n', 'i', 'm', 'a', 't', 'i', 'o', 'n', '-', 't', 'r', 'i', _, 'g', 'e', 'r'])
                        {
                            return CssPropertyId.AnimationTrigger;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'h':
                if (name is ['c', 'o', 'r', 'n', 'e', 'r', '-', 'l', 'e', 'f', 't', '-', 's', _, 'a', 'p', 'e'])
                {
                    return CssPropertyId.CornerLeftShape;
                }

                return null;
            case 'i':
                switch (name[3])
                {
                    case 'd':
                        if (name is ['b', 'o', 'r', _, 'e', 'r', '-', 'l', 'e', 'f', 't', '-', 'w', _, 'd', 't', 'h'])
                        {
                            return CssPropertyId.BorderLeftWidth;
                        }

                        return null;
                    case 'k':
                        if (name is ['b', 'a', 'c', _, 'g', 'r', 'o', 'u', 'n', 'd', '-', 'o', 'r', _, 'g', 'i', 'n'])
                        {
                            return CssPropertyId.BackgroundOrigin;
                        }

                        return null;
                    case 'o':
                        if (name is ['s', 't', 'r', _, 'k', 'e', '-', 'm', 'i', 't', 'e', 'r', 'l', _, 'm', 'i', 't'])
                        {
                            return CssPropertyId.StrokeMiterlimit;
                        }

                        return null;
                    case 'u':
                        if (name is ['c', 'o', 'l', _, 'm', 'n', '-', 'r', 'u', 'l', 'e', '-', 'w', _, 'd', 't', 'h'])
                        {
                            return CssPropertyId.ColumnRuleWidth;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'l':
                switch (name[0])
                {
                    case '-':
                        if (name is [_, 'w', 'e', 'b', 'k', 'i', 't', '-', 'b', 'o', 'x', '-', 'a', _, 'i', 'g', 'n'])
                        {
                            return CssPropertyId.WebkitBoxAlign;
                        }

                        return null;
                    case 'd':
                        if (name is [_, 'o', 'm', 'i', 'n', 'a', 'n', 't', '-', 'b', 'a', 's', 'e', _, 'i', 'n', 'e'])
                        {
                            return CssPropertyId.DominantBaseline;
                        }

                        return null;
                    case 's':
                        if (name is [_, 'c', 'r', 'o', 'l', 'l', '-', 's', 'n', 'a', 'p', '-', 'a', _, 'i', 'g', 'n'])
                        {
                            return CssPropertyId.ScrollSnapAlign;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'm':
                if (name is ['c', 'o', 'u', 'n', 't', 'e', 'r', '-', 'i', 'n', 'c', 'r', 'e', _, 'e', 'n', 't'])
                {
                    return CssPropertyId.CounterIncrement;
                }

                return null;
            case 'n':
                if (name is ['c', 'o', 'l', 'u', 'm', 'n', '-', 'r', 'u', 'l', 'e', '-', 'i', _, 's', 'e', 't'])
                {
                    return CssPropertyId.ColumnRuleInset;
                }

                return null;
            case 'o':
                switch (name[0])
                {
                    case 'b':
                        if (name is [_, 'o', 'r', 'd', 'e', 'r', '-', 'l', 'e', 'f', 't', '-', 'c', _, 'l', 'o', 'r'])
                        {
                            return CssPropertyId.BorderLeftColor;
                        }

                        return null;
                    case 'c':
                        if (name is [_, 'o', 'l', 'u', 'm', 'n', '-', 'r', 'u', 'l', 'e', '-', 'c', _, 'l', 'o', 'r'])
                        {
                            return CssPropertyId.ColumnRuleColor;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'p':
                switch (name[0])
                {
                    case '-':
                        if (name is [_, 'w', 'e', 'b', 'k', 'i', 't', '-', 'c', 'l', 'i', 'p', '-', _, 'a', 't', 'h'])
                        {
                            return CssPropertyId.ClipPath;
                        }

                        return null;
                    case 'b':
                        if (name is [_, 'a', 'c', 'k', 'g', 'r', 'o', 'u', 'n', 'd', '-', 'r', 'e', _, 'e', 'a', 't'])
                        {
                            return CssPropertyId.BackgroundRepeat;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'r':
                if (name is ['c', 'o', 'l', 'u', 'm', 'n', '-', 'r', 'u', 'l', 'e', '-', 'b', _, 'e', 'a', 'k'])
                {
                    return CssPropertyId.ColumnRuleBreak;
                }

                return null;
            case 's':
                switch (name[0])
                {
                    case '-':
                        if (name is [_, 'w', 'e', 'b', 'k', 'i', 't', '-', 'm', 'a', 's', 'k', '-', _, 'i', 'z', 'e'])
                        {
                            return CssPropertyId.MaskSize;
                        }

                        return null;
                    case 'p':
                        if (name is [_, 'a', 'g', 'e', '-', 'b', 'r', 'e', 'a', 'k', '-', 'i', 'n', _, 'i', 'd', 'e'])
                        {
                            return CssPropertyId.PageBreakInside;
                        }

                        return null;
                    default:
                        return null;
                }
            case 't':
                switch (name[2])
                {
                    case 'a':
                        if (name is ['i', 'm', _, 'g', 'e', '-', 'o', 'r', 'i', 'e', 'n', 't', 'a', _, 'i', 'o', 'n'])
                        {
                            return CssPropertyId.ImageOrientation;
                        }

                        return null;
                    case 'e':
                        if (name is ['-', 'w', _, 'b', 'k', 'i', 't', '-', 'a', 'n', 'i', 'm', 'a', _, 'i', 'o', 'n'])
                        {
                            return CssPropertyId.Animation;
                        }

                        return null;
                    case 'i':
                        if (name is ['g', 'r', _, 'd', '-', 'c', 'o', 'l', 'u', 'm', 'n', '-', 's', _, 'a', 'r', 't'])
                        {
                            return CssPropertyId.GridColumnStart;
                        }

                        return null;
                    case 'l':
                        if (name is ['c', 'o', _, 'u', 'm', 'n', '-', 'r', 'u', 'l', 'e', '-', 's', _, 'y', 'l', 'e'])
                        {
                            return CssPropertyId.ColumnRuleStyle;
                        }

                        return null;
                    case 'r':
                        if (name is ['b', 'o', _, 'd', 'e', 'r', '-', 'l', 'e', 'f', 't', '-', 's', _, 'y', 'l', 'e'])
                        {
                            return CssPropertyId.BorderLeftStyle;
                        }

                        return null;
                    case 's':
                        if (name is ['i', 'n', _, 'e', 't', '-', 'b', 'l', 'o', 'c', 'k', '-', 's', _, 'a', 'r', 't'])
                        {
                            return CssPropertyId.InsetBlockStart;
                        }

                        return null;
                    case 'x':
                        if (name is ['t', 'e', _, 't', '-', 's', 'p', 'a', 'c', 'i', 'n', 'g', '-', _, 'r', 'i', 'm'])
                        {
                            return CssPropertyId.TextSpacingTrim;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'u':
                if (name is ['g', 'r', 'i', 'd', '-', 'a', 'u', 't', 'o', '-', 'c', 'o', 'l', _, 'm', 'n', 's'])
                {
                    return CssPropertyId.GridAutoColumns;
                }

                return null;
            case 'w':
                if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', 'f', 'l', 'e', 'x', '-', _, 'r', 'a', 'p'])
                {
                    return CssPropertyId.FlexWrap;
                }

                return null;
            default:
                return null;
        }
    }

    private static CssPropertyId? FindWithLength18(ReadOnlySpan<char> name)
    {
        switch (name[13])
        {
            case '-':
                switch (name[6])
                {
                    case '-':
                        if (name is ['s', 'c', 'r', 'o', 'l', 'l', _, 'm', 'a', 'r', 'g', 'i', 'n', _, 'l', 'e', 'f', 't'])
                        {
                            return CssPropertyId.ScrollMarginLeft;
                        }

                        return null;
                    case 'c':
                        if (name is ['-', 'e', 'p', 'u', 'b', '-', _, 'a', 'p', 't', 'i', 'o', 'n', _, 's', 'i', 'd', 'e'])
                        {
                            return CssPropertyId.CaptionSide;
                        }

                        return null;
                    case 'e':
                        if (name is ['g', 'r', 'i', 'd', '-', 't', _, 'm', 'p', 'l', 'a', 't', 'e', _, 'r', 'o', 'w', 's'])
                        {
                            return CssPropertyId.GridTemplateRows;
                        }

                        return null;
                    case 'i':
                        switch (name[14])
                        {
                            case 'a':
                                if (name is ['v', 'i', 'e', 'w', '-', 't', _, 'm', 'e', 'l', 'i', 'n', 'e', _, _, 'x', 'i', 's'])
                                {
                                    return CssPropertyId.ViewTimelineAxis;
                                }

                                return null;
                            case 'n':
                                if (name is ['v', 'i', 'e', 'w', '-', 't', _, 'm', 'e', 'l', 'i', 'n', 'e', _, _, 'a', 'm', 'e'])
                                {
                                    return CssPropertyId.ViewTimelineName;
                                }

                                return null;
                            default:
                                return null;
                        }
                    case 't':
                        if (name is ['-', 'w', 'e', 'b', 'k', 'i', _, '-', 'a', 'l', 'i', 'g', 'n', _, 's', 'e', 'l', 'f'])
                        {
                            return CssPropertyId.AlignSelf;
                        }

                        return null;
                    case 'w':
                        if (name is ['-', 'e', 'p', 'u', 'b', '-', _, 'r', 'i', 't', 'i', 'n', 'g', _, 'm', 'o', 'd', 'e'])
                        {
                            return CssPropertyId.WebkitWritingMode;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'a':
                switch (name[0])
                {
                    case 'a':
                        if (name is [_, 'n', 'i', 'm', 'a', 't', 'i', 'o', 'n', '-', 'd', 'u', 'r', _, 't', 'i', 'o', 'n'])
                        {
                            return CssPropertyId.AnimationDuration;
                        }

                        return null;
                    case 'p':
                        if (name is [_, 'a', 'g', 'e', '-', 'm', 'a', 'r', 'g', 'i', 'n', '-', 's', _, 'f', 'e', 't', 'y'])
                        {
                            return CssPropertyId.PageMarginSafety;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'b':
                switch (name[8])
                {
                    case 'f':
                        if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', _, 'l', 'e', 'x', '-', _, 'a', 's', 'i', 's'])
                        {
                            return CssPropertyId.FlexBasis;
                        }

                        return null;
                    case 'l':
                        if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', _, 'i', 'n', 'e', '-', _, 'r', 'e', 'a', 'k'])
                        {
                            return CssPropertyId.WebkitLineBreak;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'c':
                switch (name[7])
                {
                    case '-':
                        if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', _, 'l', 'i', 'n', 'e', '-', _, 'l', 'a', 'm', 'p'])
                        {
                            return CssPropertyId.WebkitLineClamp;
                        }

                        return null;
                    case 'b':
                        if (name is ['b', 'o', 'r', 'd', 'e', 'r', '-', _, 'l', 'o', 'c', 'k', '-', _, 'o', 'l', 'o', 'r'])
                        {
                            return CssPropertyId.BorderBlockColor;
                        }

                        return null;
                    case 'r':
                        if (name is ['b', 'o', 'r', 'd', 'e', 'r', '-', _, 'i', 'g', 'h', 't', '-', _, 'o', 'l', 'o', 'r'])
                        {
                            return CssPropertyId.BorderRightColor;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'd':
                if (name is ['p', 'r', 'i', 'n', 't', '-', 'c', 'o', 'l', 'o', 'r', '-', 'a', _, 'j', 'u', 's', 't'])
                {
                    return CssPropertyId.PrintColorAdjust;
                }

                return null;
            case 'e':
                switch (name[1])
                {
                    case 'a':
                        if (name is ['p', _, 'd', 'd', 'i', 'n', 'g', '-', 'i', 'n', 'l', 'i', 'n', _, '-', 'e', 'n', 'd'])
                        {
                            return CssPropertyId.PaddingInlineEnd;
                        }

                        return null;
                    case 'l':
                        if (name is ['a', _, 'i', 'g', 'n', 'm', 'e', 'n', 't', '-', 'b', 'a', 's', _, 'l', 'i', 'n', 'e'])
                        {
                            return CssPropertyId.AlignmentBaseline;
                        }

                        return null;
                    case 'n':
                        if (name is ['a', _, 'i', 'm', 'a', 't', 'i', 'o', 'n', '-', 't', 'i', 'm', _, 'l', 'i', 'n', 'e'])
                        {
                            return CssPropertyId.AnimationTimeline;
                        }

                        return null;
                    case 'o':
                        if (name is ['f', _, 'n', 't', '-', 'v', 'a', 'r', 'i', 'a', 'n', 't', '-', _, 'm', 'o', 'j', 'i'])
                        {
                            return CssPropertyId.FontVariantEmoji;
                        }

                        return null;
                    case 'u':
                        if (name is ['b', _, 'f', 'f', 'e', 'r', 'e', 'd', '-', 'r', 'e', 'n', 'd', _, 'r', 'i', 'n', 'g'])
                        {
                            return CssPropertyId.BufferedRendering;
                        }

                        return null;
                    case 'w':
                        if (name is ['-', _, 'e', 'b', 'k', 'i', 't', '-', 'a', 'p', 'p', '-', 'r', _, 'g', 'i', 'o', 'n'])
                        {
                            return CssPropertyId.AppRegion;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'g':
                if (name is ['s', 'c', 'r', 'o', 'l', 'l', '-', 'p', 'a', 'd', 'd', 'i', 'n', _, '-', 't', 'o', 'p'])
                {
                    return CssPropertyId.ScrollPaddingTop;
                }

                return null;
            case 'h':
                if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', 'b', 'o', 'x', '-', 's', _, 'a', 'd', 'o', 'w'])
                {
                    return CssPropertyId.BoxShadow;
                }

                return null;
            case 'i':
                switch (name[8])
                {
                    case 'b':
                        if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', _, 'o', 'x', '-', 's', _, 'z', 'i', 'n', 'g'])
                        {
                            return CssPropertyId.BoxSizing;
                        }

                        return null;
                    case 'm':
                        if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', _, 'a', 's', 'k', '-', _, 'm', 'a', 'g', 'e'])
                        {
                            return CssPropertyId.MaskImage;
                        }

                        return null;
                    case 't':
                        if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', _, 'r', 'a', 'n', 's', _, 't', 'i', 'o', 'n'])
                        {
                            return CssPropertyId.Transition;
                        }

                        return null;
                    case 'v':
                        if (name is ['c', 'o', 'n', 't', 'e', 'n', 't', '-', _, 'i', 's', 'i', 'b', _, 'l', 'i', 't', 'y'])
                        {
                            return CssPropertyId.ContentVisibility;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'm':
                if (name is ['-', 'e', 'p', 'u', 'b', '-', 't', 'e', 'x', 't', '-', 'c', 'o', _, 'b', 'i', 'n', 'e'])
                {
                    return CssPropertyId.WebkitTextCombine;
                }

                return null;
            case 'n':
                switch (name[8])
                {
                    case 'c':
                        if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', _, 'o', 'l', 'u', 'm', _, '-', 'g', 'a', 'p'])
                        {
                            return CssPropertyId.ColumnGap;
                        }

                        return null;
                    case 'm':
                        if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', _, 'a', 'r', 'g', 'i', _, '-', 'e', 'n', 'd'])
                        {
                            return CssPropertyId.MarginInlineEnd;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'o':
                if (name is ['p', 'o', 's', 'i', 't', 'i', 'o', 'n', '-', 't', 'r', 'y', '-', _, 'r', 'd', 'e', 'r'])
                {
                    return CssPropertyId.PositionTryOrder;
                }

                return null;
            case 'r':
                switch (name[10])
                {
                    case 'e':
                        if (name is ['p', 'e', 'r', 's', 'p', 'e', 'c', 't', 'i', 'v', _, '-', 'o', _, 'i', 'g', 'i', 'n'])
                        {
                            return CssPropertyId.PerspectiveOrigin;
                        }

                        return null;
                    case 'p':
                        if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', 'a', 'p', _, 'e', 'a', _, 'a', 'n', 'c', 'e'])
                        {
                            return CssPropertyId.Appearance;
                        }

                        return null;
                    case 'r':
                        if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', 'b', 'o', _, 'd', 'e', _, '-', 'e', 'n', 'd'])
                        {
                            return CssPropertyId.BorderInlineEnd;
                        }

                        return null;
                    case 'x':
                        if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', 'b', 'o', _, '-', 'o', _, 'i', 'e', 'n', 't'])
                        {
                            return CssPropertyId.WebkitBoxOrient;
                        }

                        return null;
                    default:
                        return null;
                }
            case 's':
                switch (name[0])
                {
                    case 'b':
                        switch (name[7])
                        {
                            case 'b':
                                switch (name[15])
                                {
                                    case 'a':
                                        if (name is [_, 'o', 'r', 'd', 'e', 'r', '-', _, 'l', 'o', 'c', 'k', '-', _, 't', _, 'r', 't'])
                                        {
                                            return CssPropertyId.BorderBlockStart;
                                        }

                                        return null;
                                    case 'y':
                                        if (name is [_, 'o', 'r', 'd', 'e', 'r', '-', _, 'l', 'o', 'c', 'k', '-', _, 't', _, 'l', 'e'])
                                        {
                                            return CssPropertyId.BorderBlockStyle;
                                        }

                                        return null;
                                    default:
                                        return null;
                                }
                            case 'i':
                                if (name is [_, 'o', 'r', 'd', 'e', 'r', '-', _, 'm', 'a', 'g', 'e', '-', _, 'l', 'i', 'c', 'e'])
                                {
                                    return CssPropertyId.BorderImageSlice;
                                }

                                return null;
                            case 'r':
                                if (name is [_, 'o', 'r', 'd', 'e', 'r', '-', _, 'i', 'g', 'h', 't', '-', _, 't', 'y', 'l', 'e'])
                                {
                                    return CssPropertyId.BorderRightStyle;
                                }

                                return null;
                            default:
                                return null;
                        }
                    case 'c':
                        if (name is [_, 'o', 'r', 'n', 'e', 'r', '-', 'r', 'i', 'g', 'h', 't', '-', _, 'h', 'a', 'p', 'e'])
                        {
                            return CssPropertyId.CornerRightShape;
                        }

                        return null;
                    case 'i':
                        if (name is [_, 'n', 's', 'e', 't', '-', 'i', 'n', 'l', 'i', 'n', 'e', '-', _, 't', 'a', 'r', 't'])
                        {
                            return CssPropertyId.InsetInlineStart;
                        }

                        return null;
                    case 'm':
                        if (name is [_, 'a', 'r', 'g', 'i', 'n', '-', 'b', 'l', 'o', 'c', 'k', '-', _, 't', 'a', 'r', 't'])
                        {
                            return CssPropertyId.MarginBlockStart;
                        }

                        return null;
                    default:
                        return null;
                }
            case 't':
                switch (name[15])
                {
                    case 'c':
                        if (name is ['r', 'o', 'w', '-', 'r', 'u', 'l', 'e', '-', 'i', 'n', 's', 'e', _, '-', _, 'a', 'p'])
                        {
                            return CssPropertyId.RowRuleInsetCap;
                        }

                        return null;
                    case 'e':
                        if (name is ['r', 'o', 'w', '-', 'r', 'u', 'l', 'e', '-', 'i', 'n', 's', 'e', _, '-', _, 'n', 'd'])
                        {
                            return CssPropertyId.RowRuleInsetEnd;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'w':
                switch (name[7])
                {
                    case 'b':
                        if (name is ['b', 'o', 'r', 'd', 'e', 'r', '-', _, 'l', 'o', 'c', 'k', '-', _, 'i', 'd', 't', 'h'])
                        {
                            return CssPropertyId.BorderBlockWidth;
                        }

                        return null;
                    case 'i':
                        if (name is ['b', 'o', 'r', 'd', 'e', 'r', '-', _, 'm', 'a', 'g', 'e', '-', _, 'i', 'd', 't', 'h'])
                        {
                            return CssPropertyId.BorderImageWidth;
                        }

                        return null;
                    case 'r':
                        if (name is ['b', 'o', 'r', 'd', 'e', 'r', '-', _, 'i', 'g', 'h', 't', '-', _, 'i', 'd', 't', 'h'])
                        {
                            return CssPropertyId.BorderRightWidth;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'y':
                if (name is ['i', 'n', 't', 'e', 'r', 'e', 's', 't', '-', 'd', 'e', 'l', 'a', _, '-', 'e', 'n', 'd'])
                {
                    return CssPropertyId.InterestDelayEnd;
                }

                return null;
            default:
                return null;
        }
    }

    private static CssPropertyId? FindWithLength19(ReadOnlySpan<char> name)
    {
        switch (name[11])
        {
            case '-':
                if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', 'b', 'o', 'x', _, 'r', 'e', 'f', 'l', 'e', 'c', 't'])
                {
                    return CssPropertyId.WebkitBoxReflect;
                }

                return null;
            case 'a':
                if (name is ['a', 'n', 'i', 'm', 'a', 't', 'i', 'o', 'n', '-', 'r', _, 'n', 'g', 'e', '-', 'e', 'n', 'd'])
                {
                    return CssPropertyId.AnimationRangeEnd;
                }

                return null;
            case 'b':
                switch (name[0])
                {
                    case 'o':
                        if (name is [_, 'v', 'e', 'r', 's', 'c', 'r', 'o', 'l', 'l', '-', _, 'e', 'h', 'a', 'v', 'i', 'o', 'r'])
                        {
                            return CssPropertyId.OverscrollBehavior;
                        }

                        return null;
                    case 't':
                        if (name is [_, 'r', 'a', 'n', 's', 'i', 't', 'i', 'o', 'n', '-', _, 'e', 'h', 'a', 'v', 'i', 'o', 'r'])
                        {
                            return CssPropertyId.TransitionBehavior;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'c':
                if (name is ['p', 'a', 'd', 'd', 'i', 'n', 'g', '-', 'b', 'l', 'o', _, 'k', '-', 's', 't', 'a', 'r', 't'])
                {
                    return CssPropertyId.PaddingBlockStart;
                }

                return null;
            case 'd':
                switch (name[0])
                {
                    case '-':
                        if (name is [_, 'w', 'e', 'b', 'k', 'i', 't', '-', 'p', 'a', 'd', _, 'i', 'n', 'g', '-', 'e', 'n', 'd'])
                        {
                            return CssPropertyId.PaddingInlineEnd;
                        }

                        return null;
                    case 't':
                        if (name is [_, 'r', 'a', 'n', 's', 'i', 't', 'i', 'o', 'n', '-', _, 'u', 'r', 'a', 't', 'i', 'o', 'n'])
                        {
                            return CssPropertyId.TransitionDuration;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'e':
                switch (name[13])
                {
                    case '-':
                        switch (name[7])
                        {
                            case 'm':
                                if (name is ['s', 'c', 'r', 'o', 'l', 'l', '-', _, 'a', 'r', 'k', _, 'r', _, 'g', 'r', 'o', 'u', 'p'])
                                {
                                    return CssPropertyId.ScrollMarkerGroup;
                                }

                                return null;
                            case 't':
                                if (name is ['s', 'c', 'r', 'o', 'l', 'l', '-', _, 'a', 'r', 'g', _, 't', _, 'g', 'r', 'o', 'u', 'p'])
                                {
                                    return CssPropertyId.ScrollTargetGroup;
                                }

                                return null;
                            default:
                                return null;
                        }
                    case 'o':
                        if (name is ['b', 'o', 'r', 'd', 'e', 'r', '-', 'i', 'm', 'a', 'g', _, '-', _, 'u', 't', 's', 'e', 't'])
                        {
                            return CssPropertyId.BorderImageOutset;
                        }

                        return null;
                    case 'p':
                        if (name is ['-', 'e', 'p', 'u', 'b', '-', 't', 'e', 'x', 't', '-', _, 'm', _, 'h', 'a', 's', 'i', 's'])
                        {
                            return CssPropertyId.TextEmphasis;
                        }

                        return null;
                    case 'r':
                        if (name is ['b', 'o', 'r', 'd', 'e', 'r', '-', 'i', 'm', 'a', 'g', _, '-', _, 'e', 'p', 'e', 'a', 't'])
                        {
                            return CssPropertyId.BorderImageRepeat;
                        }

                        return null;
                    case 's':
                        if (name is ['b', 'o', 'r', 'd', 'e', 'r', '-', 'i', 'm', 'a', 'g', _, '-', _, 'o', 'u', 'r', 'c', 'e'])
                        {
                            return CssPropertyId.BorderImageSource;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'g':
                switch (name[0])
                {
                    case '-':
                        if (name is [_, 'w', 'e', 'b', 'k', 'i', 't', '-', 'a', 'l', 'i', _, 'n', '-', 'i', 't', 'e', 'm', 's'])
                        {
                            return CssPropertyId.AlignItems;
                        }

                        return null;
                    case 'd':
                        if (name is [_, 'y', 'n', 'a', 'm', 'i', 'c', '-', 'r', 'a', 'n', _, 'e', '-', 'l', 'i', 'm', 'i', 't'])
                        {
                            return CssPropertyId.DynamicRangeLimit;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'h':
                if (name is ['h', 'y', 'p', 'h', 'e', 'n', 'a', 't', 'e', '-', 'c', _, 'a', 'r', 'a', 'c', 't', 'e', 'r'])
                {
                    return CssPropertyId.HyphenateCharacter;
                }

                return null;
            case 'i':
                switch (name[16])
                {
                    case 'e':
                        if (name is ['s', 'c', 'r', 'o', 'l', 'l', '-', 'p', 'a', 'd', 'd', _, 'n', 'g', '-', 'l', _, 'f', 't'])
                        {
                            return CssPropertyId.ScrollPaddingLeft;
                        }

                        return null;
                    case 'g':
                        if (name is ['s', 'c', 'r', 'o', 'l', 'l', '-', 'm', 'a', 'r', 'g', _, 'n', '-', 'r', 'i', _, 'h', 't'])
                        {
                            return CssPropertyId.ScrollMarginRight;
                        }

                        return null;
                    case 'i':
                        if (name is ['a', 'n', 'i', 'm', 'a', 't', 'i', 'o', 'n', '-', 'd', _, 'r', 'e', 'c', 't', _, 'o', 'n'])
                        {
                            return CssPropertyId.AnimationDirection;
                        }

                        return null;
                    case 'l':
                        if (name is ['t', 'e', 'x', 't', '-', 'e', 'm', 'p', 'h', 'a', 's', _, 's', '-', 'c', 'o', _, 'o', 'r'])
                        {
                            return CssPropertyId.TextEmphasisColor;
                        }

                        return null;
                    case 'o':
                        switch (name[0])
                        {
                            case 'a':
                                if (name is [_, 'n', 'i', 'm', 'a', 't', 'i', 'o', 'n', '-', 'f', _, 'l', 'l', '-', 'm', _, 'd', 'e'])
                                {
                                    return CssPropertyId.AnimationFillMode;
                                }

                                return null;
                            case 's':
                                if (name is [_, 'c', 'r', 'o', 'l', 'l', '-', 'm', 'a', 'r', 'g', _, 'n', '-', 'b', 'l', _, 'c', 'k'])
                                {
                                    return CssPropertyId.ScrollMarginBlock;
                                }

                                return null;
                            default:
                                return null;
                        }
                    case 'y':
                        if (name is ['t', 'e', 'x', 't', '-', 'e', 'm', 'p', 'h', 'a', 's', _, 's', '-', 's', 't', _, 'l', 'e'])
                        {
                            return CssPropertyId.TextEmphasisStyle;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'j':
                if (name is ['r', 'u', 'l', 'e', '-', 'i', 'n', 's', 'e', 't', '-', _, 'u', 'n', 'c', 't', 'i', 'o', 'n'])
                {
                    return CssPropertyId.RuleInsetJunction;
                }

                return null;
            case 'k':
                switch (name[13])
                {
                    case 'o':
                        if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', 'm', 'a', 's', _, '-', _, 'r', 'i', 'g', 'i', 'n'])
                        {
                            return CssPropertyId.MaskOrigin;
                        }

                        return null;
                    case 'r':
                        if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', 'm', 'a', 's', _, '-', _, 'e', 'p', 'e', 'a', 't'])
                        {
                            return CssPropertyId.MaskRepeat;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'l':
                if (name is ['f', 'o', 'n', 't', '-', 'o', 'p', 't', 'i', 'c', 'a', _, '-', 's', 'i', 'z', 'i', 'n', 'g'])
                {
                    return CssPropertyId.FontOpticalSizing;
                }

                return null;
            case 'n':
                switch (name[16])
                {
                    case 'a':
                        switch (name[0])
                        {
                            case 'b':
                                if (name is [_, 'o', 'r', 'd', 'e', 'r', '-', 'i', 'n', 'l', 'i', _, 'e', '-', 's', 't', _, 'r', 't'])
                                {
                                    return CssPropertyId.BorderInlineStart;
                                }

                                return null;
                            case 'm':
                                if (name is [_, 'a', 'r', 'g', 'i', 'n', '-', 'i', 'n', 'l', 'i', _, 'e', '-', 's', 't', _, 'r', 't'])
                                {
                                    return CssPropertyId.MarginInlineStart;
                                }

                                return null;
                            default:
                                return null;
                        }
                    case 'd':
                        if (name is ['b', 'o', 'r', 'd', 'e', 'r', '-', 'i', 'n', 'l', 'i', _, 'e', '-', 'w', 'i', _, 't', 'h'])
                        {
                            return CssPropertyId.BorderInlineWidth;
                        }

                        return null;
                    case 'l':
                        if (name is ['b', 'o', 'r', 'd', 'e', 'r', '-', 'i', 'n', 'l', 'i', _, 'e', '-', 'c', 'o', _, 'o', 'r'])
                        {
                            return CssPropertyId.BorderInlineColor;
                        }

                        return null;
                    case 's':
                        if (name is ['v', 'i', 'e', 'w', '-', 't', 'i', 'm', 'e', 'l', 'i', _, 'e', '-', 'i', 'n', _, 'e', 't'])
                        {
                            return CssPropertyId.ViewTimelineInset;
                        }

                        return null;
                    case 'y':
                        if (name is ['b', 'o', 'r', 'd', 'e', 'r', '-', 'i', 'n', 'l', 'i', _, 'e', '-', 's', 't', _, 'l', 'e'])
                        {
                            return CssPropertyId.BorderInlineStyle;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'o':
                switch (name[15])
                {
                    case 'h':
                        if (name is ['c', 'o', 'r', 'n', 'e', 'r', '-', 'b', 'o', 't', 't', _, 'm', '-', 's', _, 'a', 'p', 'e'])
                        {
                            return CssPropertyId.CornerBottomShape;
                        }

                        return null;
                    case 'i':
                        if (name is ['b', 'o', 'r', 'd', 'e', 'r', '-', 'b', 'o', 't', 't', _, 'm', '-', 'w', _, 'd', 't', 'h'])
                        {
                            return CssPropertyId.BorderBottomWidth;
                        }

                        return null;
                    case 'o':
                        if (name is ['b', 'o', 'r', 'd', 'e', 'r', '-', 'b', 'o', 't', 't', _, 'm', '-', 'c', _, 'l', 'o', 'r'])
                        {
                            return CssPropertyId.BorderBottomColor;
                        }

                        return null;
                    case 't':
                        if (name is ['b', 'o', 'r', 'd', 'e', 'r', '-', 'b', 'o', 't', 't', _, 'm', '-', 's', _, 'y', 'l', 'e'])
                        {
                            return CssPropertyId.BorderBottomStyle;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'p':
                switch (name[0])
                {
                    case 'b':
                        if (name is [_, 'a', 'c', 'k', 'g', 'r', 'o', 'u', 'n', 'd', '-', _, 'o', 's', 'i', 't', 'i', 'o', 'n'])
                        {
                            return CssPropertyId.BackgroundPosition;
                        }

                        return null;
                    case 'c':
                        if (name is [_, 'o', 'l', 'o', 'r', '-', 'i', 'n', 't', 'e', 'r', _, 'o', 'l', 'a', 't', 'i', 'o', 'n'])
                        {
                            return CssPropertyId.ColorInterpolation;
                        }

                        return null;
                    case 'l':
                        if (name is [_, 'i', 's', 't', '-', 's', 't', 'y', 'l', 'e', '-', _, 'o', 's', 'i', 't', 'i', 'o', 'n'])
                        {
                            return CssPropertyId.ListStylePosition;
                        }

                        return null;
                    case 't':
                        if (name is [_, 'r', 'a', 'n', 's', 'i', 't', 'i', 'o', 'n', '-', _, 'r', 'o', 'p', 'e', 'r', 't', 'y'])
                        {
                            return CssPropertyId.TransitionProperty;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'r':
                switch (name[13])
                {
                    case 'a':
                        if (name is ['f', 'o', 'r', 'c', 'e', 'd', '-', 'c', 'o', 'l', 'o', _, '-', _, 'd', 'j', 'u', 's', 't'])
                        {
                            return CssPropertyId.ForcedColorAdjust;
                        }

                        return null;
                    case 'm':
                        if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', 'u', 's', 'e', _, '-', _, 'o', 'd', 'i', 'f', 'y'])
                        {
                            return CssPropertyId.WebkitUserModify;
                        }

                        return null;
                    case 's':
                        if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', 'u', 's', 'e', _, '-', _, 'e', 'l', 'e', 'c', 't'])
                        {
                            return CssPropertyId.UserSelect;
                        }

                        return null;
                    default:
                        return null;
                }
            case 's':
                switch (name[0])
                {
                    case '-':
                        if (name is [_, 'w', 'e', 'b', 'k', 'i', 't', '-', 'p', 'e', 'r', _, 'p', 'e', 'c', 't', 'i', 'v', 'e'])
                        {
                            return CssPropertyId.Perspective;
                        }

                        return null;
                    case 'b':
                        if (name is [_, 'a', 'c', 'k', 'f', 'a', 'c', 'e', '-', 'v', 'i', _, 'i', 'b', 'i', 'l', 'i', 't', 'y'])
                        {
                            return CssPropertyId.BackfaceVisibility;
                        }

                        return null;
                    case 'p':
                        if (name is [_, 'o', 's', 'i', 't', 'i', 'o', 'n', '-', 'v', 'i', _, 'i', 'b', 'i', 'l', 'i', 't', 'y'])
                        {
                            return CssPropertyId.PositionVisibility;
                        }

                        return null;
                    default:
                        return null;
                }
            case 't':
                switch (name[0])
                {
                    case '-':
                        if (name is [_, 'w', 'e', 'b', 'k', 'i', 't', '-', 't', 'e', 'x', _, '-', 's', 't', 'r', 'o', 'k', 'e'])
                        {
                            return CssPropertyId.WebkitTextStroke;
                        }

                        return null;
                    case 'g':
                        if (name is [_, 'r', 'i', 'd', '-', 't', 'e', 'm', 'p', 'l', 'a', _, 'e', '-', 'a', 'r', 'e', 'a', 's'])
                        {
                            return CssPropertyId.GridTemplateAreas;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'u':
                switch (name[15])
                {
                    case 'r':
                        if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', 'c', 'o', 'l', _, 'm', 'n', '-', _, 'u', 'l', 'e'])
                        {
                            return CssPropertyId.ColumnRule;
                        }

                        return null;
                    case 's':
                        if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', 'c', 'o', 'l', _, 'm', 'n', '-', _, 'p', 'a', 'n'])
                        {
                            return CssPropertyId.ColumnSpan;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'x':
                if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', 'f', 'l', 'e', _, '-', 's', 'h', 'r', 'i', 'n', 'k'])
                {
                    return CssPropertyId.FlexShrink;
                }

                return null;
            default:
                return null;
        }
    }

    private static CssPropertyId? FindWithLength20(ReadOnlySpan<char> name)
    {
        switch (name[18])
        {
            case 'a':
                if (name is ['b', 'o', 'x', '-', 'd', 'e', 'c', 'o', 'r', 'a', 't', 'i', 'o', 'n', '-', 'b', 'r', 'e', _, 'k'])
                {
                    return CssPropertyId.BoxDecorationBreak;
                }

                return null;
            case 'c':
                if (name is ['s', 'c', 'r', 'o', 'l', 'l', '-', 'p', 'a', 'd', 'd', 'i', 'n', 'g', '-', 'b', 'l', 'o', _, 'k'])
                {
                    return CssPropertyId.ScrollPaddingBlock;
                }

                return null;
            case 'd':
                if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', 'w', 'r', 'i', 't', 'i', 'n', 'g', '-', 'm', 'o', _, 'e'])
                {
                    return CssPropertyId.WebkitWritingMode;
                }

                return null;
            case 'e':
                switch (name[8])
                {
                    case 'b':
                        if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', _, 'o', 'r', 'd', 'e', 'r', '-', 'a', 'f', 't', _, 'r'])
                        {
                            return CssPropertyId.BorderBlockEnd;
                        }

                        return null;
                    case 'm':
                        if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', _, 'a', 'r', 'g', 'i', 'n', '-', 'a', 'f', 't', _, 'r'])
                        {
                            return CssPropertyId.MarginBlockEnd;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'g':
                if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', 'b', 'o', 'r', 'd', 'e', 'r', '-', 'i', 'm', 'a', _, 'e'])
                {
                    return CssPropertyId.WebkitBorderImage;
                }

                return null;
            case 'h':
                switch (name[0])
                {
                    case 's':
                        if (name is [_, 'c', 'r', 'o', 'l', 'l', '-', 'p', 'a', 'd', 'd', 'i', 'n', 'g', '-', 'r', 'i', 'g', _, 't'])
                        {
                            return CssPropertyId.ScrollPaddingRight;
                        }

                        return null;
                    case 't':
                        if (name is [_, 'e', 'x', 't', '-', 'c', 'o', 'm', 'b', 'i', 'n', 'e', '-', 'u', 'p', 'r', 'i', 'g', _, 't'])
                        {
                            return CssPropertyId.TextCombineUpright;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'i':
                switch (name[0])
                {
                    case '-':
                        if (name is [_, 'w', 'e', 'b', 'k', 'i', 't', '-', 's', 'h', 'a', 'p', 'e', '-', 'm', 'a', 'r', 'g', _, 'n'])
                        {
                            return CssPropertyId.ShapeMargin;
                        }

                        return null;
                    case 'f':
                        if (name is [_, 'o', 'n', 't', '-', 'v', 'a', 'r', 'i', 'a', 'n', 't', '-', 'n', 'u', 'm', 'e', 'r', _, 'c'])
                        {
                            return CssPropertyId.FontVariantNumeric;
                        }

                        return null;
                    case 'o':
                        if (name is [_, 'v', 'e', 'r', 'f', 'l', 'o', 'w', '-', 'c', 'l', 'i', 'p', '-', 'm', 'a', 'r', 'g', _, 'n'])
                        {
                            return CssPropertyId.OverflowClipMargin;
                        }

                        return null;
                    case 's':
                        if (name is [_, 'c', 'r', 'o', 'l', 'l', '-', 't', 'i', 'm', 'e', 'l', 'i', 'n', 'e', '-', 'a', 'x', _, 's'])
                        {
                            return CssPropertyId.ScrollTimelineAxis;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'l':
                if (name is ['f', 'o', 'n', 't', '-', 's', 'y', 'n', 't', 'h', 'e', 's', 'i', 's', '-', 's', 't', 'y', _, 'e'])
                {
                    return CssPropertyId.FontSynthesisStyle;
                }

                return null;
            case 'm':
                switch (name[0])
                {
                    case 's':
                        if (name is [_, 'c', 'r', 'o', 'l', 'l', '-', 't', 'i', 'm', 'e', 'l', 'i', 'n', 'e', '-', 'n', 'a', _, 'e'])
                        {
                            return CssPropertyId.ScrollTimelineName;
                        }

                        return null;
                    case 'v':
                        if (name is [_, 'i', 'e', 'w', '-', 't', 'r', 'a', 'n', 's', 'i', 't', 'i', 'o', 'n', '-', 'n', 'a', _, 'e'])
                        {
                            return CssPropertyId.ViewTransitionName;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'n':
                switch (name[8])
                {
                    case 'a':
                        if (name is ['s', 'c', 'r', 'o', 'l', 'l', '-', 'm', _, 'r', 'g', 'i', 'n', '-', 'i', 'n', 'l', 'i', _, 'e'])
                        {
                            return CssPropertyId.ScrollMarginInline;
                        }

                        return null;
                    case 'c':
                        if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', _, 'o', 'l', 'u', 'm', 'n', '-', 'c', 'o', 'u', _, 't'])
                        {
                            return CssPropertyId.ColumnCount;
                        }

                        return null;
                    case 'o':
                        if (name is ['t', 'e', 'x', 't', '-', 'd', 'e', 'c', _, 'r', 'a', 't', 'i', 'o', 'n', '-', 'l', 'i', _, 'e'])
                        {
                            return CssPropertyId.TextDecorationLine;
                        }

                        return null;
                    case 'r':
                        if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', _, 't', 'l', '-', 'o', 'r', 'd', 'e', 'r', 'i', _, 'g'])
                        {
                            return CssPropertyId.WebkitRtlOrdering;
                        }

                        return null;
                    case 't':
                        if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', _, 'e', 'x', 't', '-', 'c', 'o', 'm', 'b', 'i', _, 'e'])
                        {
                            return CssPropertyId.WebkitTextCombine;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'o':
                if (name is ['s', 'c', 'r', 'o', 'l', 'l', '-', 'm', 'a', 'r', 'g', 'i', 'n', '-', 'b', 'o', 't', 't', _, 'm'])
                {
                    return CssPropertyId.ScrollMarginBottom;
                }

                return null;
            case 'p':
                if (name is ['c', 'o', 'r', 'n', 'e', 'r', '-', 'e', 'n', 'd', '-', 'e', 'n', 'd', '-', 's', 'h', 'a', _, 'e'])
                {
                    return CssPropertyId.CornerEndEndShape;
                }

                return null;
            case 'r':
                switch (name[9])
                {
                    case 'a':
                        if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', 'm', _, 'r', 'g', 'i', 'n', '-', 's', 't', 'a', _, 't'])
                        {
                            return CssPropertyId.MarginInlineStart;
                        }

                        return null;
                    case 'd':
                        if (name is ['i', 'n', 't', 'e', 'r', 'e', 's', 't', '-', _, 'e', 'l', 'a', 'y', '-', 's', 't', 'a', _, 't'])
                        {
                            return CssPropertyId.InterestDelayStart;
                        }

                        return null;
                    case 'i':
                        if (name is ['r', 'o', 'w', '-', 'r', 'u', 'l', 'e', '-', _, 'n', 's', 'e', 't', '-', 's', 't', 'a', _, 't'])
                        {
                            return CssPropertyId.RowRuleInsetStart;
                        }

                        return null;
                    case 'n':
                        if (name is ['p', 'a', 'd', 'd', 'i', 'n', 'g', '-', 'i', _, 'l', 'i', 'n', 'e', '-', 's', 't', 'a', _, 't'])
                        {
                            return CssPropertyId.PaddingInlineStart;
                        }

                        return null;
                    case 'o':
                        if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', 'b', _, 'r', 'd', 'e', 'r', '-', 's', 't', 'a', _, 't'])
                        {
                            return CssPropertyId.BorderInlineStart;
                        }

                        return null;
                    case 't':
                        if (name is ['-', 'e', 'p', 'u', 'b', '-', 't', 'e', 'x', _, '-', 't', 'r', 'a', 'n', 's', 'f', 'o', _, 'm'])
                        {
                            return CssPropertyId.TextTransform;
                        }

                        return null;
                    default:
                        return null;
                }
            case 's':
                if (name is ['w', 'h', 'i', 't', 'e', '-', 's', 'p', 'a', 'c', 'e', '-', 'c', 'o', 'l', 'l', 'a', 'p', _, 'e'])
                {
                    return CssPropertyId.WhiteSpaceCollapse;
                }

                return null;
            case 't':
                switch (name[0])
                {
                    case '-':
                        if (name is [_, 'w', 'e', 'b', 'k', 'i', 't', '-', 'c', 'o', 'l', 'u', 'm', 'n', '-', 'w', 'i', 'd', _, 'h'])
                        {
                            return CssPropertyId.ColumnWidth;
                        }

                        return null;
                    case 'a':
                        if (name is [_, 'n', 'i', 'm', 'a', 't', 'i', 'o', 'n', '-', 'p', 'l', 'a', 'y', '-', 's', 't', 'a', _, 'e'])
                        {
                            return CssPropertyId.AnimationPlayState;
                        }

                        return null;
                    default:
                        return null;
                }
            default:
                return null;
        }
    }

    private static CssPropertyId? FindWithLength21(ReadOnlySpan<char> name)
    {
        switch (name[19])
        {
            case '-':
                switch (name[0])
                {
                    case 'b':
                        switch (name[20])
                        {
                            case 'x':
                                if (name is [_, 'a', 'c', 'k', 'g', 'r', 'o', 'u', 'n', 'd', '-', 'p', 'o', 's', 'i', 't', 'i', 'o', 'n', _, _])
                                {
                                    return CssPropertyId.BackgroundPositionX;
                                }

                                return null;
                            case 'y':
                                if (name is [_, 'a', 'c', 'k', 'g', 'r', 'o', 'u', 'n', 'd', '-', 'p', 'o', 's', 'i', 't', 'i', 'o', 'n', _, _])
                                {
                                    return CssPropertyId.BackgroundPositionY;
                                }

                                return null;
                            default:
                                return null;
                        }
                    case 'o':
                        switch (name[20])
                        {
                            case 'x':
                                if (name is [_, 'v', 'e', 'r', 's', 'c', 'r', 'o', 'l', 'l', '-', 'b', 'e', 'h', 'a', 'v', 'i', 'o', 'r', _, _])
                                {
                                    return CssPropertyId.OverscrollBehaviorX;
                                }

                                return null;
                            case 'y':
                                if (name is [_, 'v', 'e', 'r', 's', 'c', 'r', 'o', 'l', 'l', '-', 'b', 'e', 'h', 'a', 'v', 'i', 'o', 'r', _, _])
                                {
                                    return CssPropertyId.OverscrollBehaviorY;
                                }

                                return null;
                            default:
                                return null;
                        }
                    default:
                        return null;
                }
            case 'a':
                if (name is ['c', 'o', 'l', 'u', 'm', 'n', '-', 'r', 'u', 'l', 'e', '-', 'i', 'n', 's', 'e', 't', '-', 'c', _, 'p'])
                {
                    return CssPropertyId.ColumnRuleInsetCap;
                }

                return null;
            case 'd':
                switch (name[0])
                {
                    case '-':
                        if (name is [_, 'w', 'e', 'b', 'k', 'i', 't', '-', 's', 'h', 'a', 'p', 'e', '-', 'o', 'u', 't', 's', 'i', _, 'e'])
                        {
                            return CssPropertyId.ShapeOutside;
                        }

                        return null;
                    case 'b':
                        if (name is [_, 'a', 'c', 'k', 'g', 'r', 'o', 'u', 'n', 'd', '-', 'b', 'l', 'e', 'n', 'd', '-', 'm', 'o', _, 'e'])
                        {
                            return CssPropertyId.BackgroundBlendMode;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'e':
                switch (name[5])
                {
                    case 'd':
                        if (name is ['t', 'e', 'x', 't', '-', _, 'e', 'c', 'o', 'r', 'a', 't', 'i', 'o', 'n', '-', 'i', 'n', 's', _, 't'])
                        {
                            return CssPropertyId.TextDecorationInset;
                        }

                        return null;
                    case 'i':
                        if (name is ['-', 'w', 'e', 'b', 'k', _, 't', '-', 'p', 'a', 'd', 'd', 'i', 'n', 'g', '-', 'a', 'f', 't', _, 'r'])
                        {
                            return CssPropertyId.PaddingBlockEnd;
                        }

                        return null;
                    case 'l':
                        if (name is ['s', 'c', 'r', 'o', 'l', _, '-', 'i', 'n', 'i', 't', 'i', 'a', 'l', '-', 't', 'a', 'r', 'g', _, 't'])
                        {
                            return CssPropertyId.ScrollInitialTarget;
                        }

                        return null;
                    case 'u':
                        if (name is ['t', 'e', 'x', 't', '-', _, 'n', 'd', 'e', 'r', 'l', 'i', 'n', 'e', '-', 'o', 'f', 'f', 's', _, 't'])
                        {
                            return CssPropertyId.TextUnderlineOffset;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'g':
                if (name is ['f', 'o', 'n', 't', '-', 'f', 'e', 'a', 't', 'u', 'r', 'e', '-', 's', 'e', 't', 't', 'i', 'n', _, 's'])
                {
                    return CssPropertyId.FontFeatureSettings;
                }

                return null;
            case 'h':
                if (name is ['f', 'o', 'n', 't', '-', 's', 'y', 'n', 't', 'h', 'e', 's', 'i', 's', '-', 'w', 'e', 'i', 'g', _, 't'])
                {
                    return CssPropertyId.FontSynthesisWeight;
                }

                return null;
            case 'i':
                if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', 't', 'e', 'x', 't', '-', 'e', 'm', 'p', 'h', 'a', 's', _, 's'])
                {
                    return CssPropertyId.TextEmphasis;
                }

                return null;
            case 'l':
                switch (name[0])
                {
                    case 's':
                        if (name is [_, 'h', 'a', 'p', 'e', '-', 'i', 'm', 'a', 'g', 'e', '-', 't', 'h', 'r', 'e', 's', 'h', 'o', _, 'd'])
                        {
                            return CssPropertyId.ShapeImageThreshold;
                        }

                        return null;
                    case 't':
                        if (name is [_, 'e', 'x', 't', '-', 'd', 'e', 'c', 'o', 'r', 'a', 't', 'i', 'o', 'n', '-', 's', 't', 'y', _, 'e'])
                        {
                            return CssPropertyId.TextDecorationStyle;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'm':
                switch (name[0])
                {
                    case 'r':
                        if (name is [_, 'u', 'l', 'e', '-', 'v', 'i', 's', 'i', 'b', 'i', 'l', 'i', 't', 'y', '-', 'i', 't', 'e', _, 's'])
                        {
                            return CssPropertyId.RuleVisibilityItems;
                        }

                        return null;
                    case 't':
                        if (name is [_, 'i', 'm', 'e', 'l', 'i', 'n', 'e', '-', 't', 'r', 'i', 'g', 'g', 'e', 'r', '-', 'n', 'a', _, 'e'])
                        {
                            return CssPropertyId.TimelineTriggerName;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'n':
                switch (name[0])
                {
                    case '-':
                        if (name is [_, 'w', 'e', 'b', 'k', 'i', 't', '-', 'a', 'l', 'i', 'g', 'n', '-', 'c', 'o', 'n', 't', 'e', _, 't'])
                        {
                            return CssPropertyId.AlignContent;
                        }

                        return null;
                    case 'b':
                        if (name is [_, 'a', 'c', 'k', 'g', 'r', 'o', 'u', 'n', 'd', '-', 'a', 't', 't', 'a', 'c', 'h', 'm', 'e', _, 't'])
                        {
                            return CssPropertyId.BackgroundAttachment;
                        }

                        return null;
                    case 'c':
                        if (name is [_, 'o', 'l', 'u', 'm', 'n', '-', 'r', 'u', 'l', 'e', '-', 'i', 'n', 's', 'e', 't', '-', 'e', _, 'd'])
                        {
                            return CssPropertyId.ColumnRuleInsetEnd;
                        }

                        return null;
                    case 'g':
                        if (name is [_, 'r', 'i', 'd', '-', 't', 'e', 'm', 'p', 'l', 'a', 't', 'e', '-', 'c', 'o', 'l', 'u', 'm', _, 's'])
                        {
                            return CssPropertyId.GridTemplateColumns;
                        }

                        return null;
                    case 's':
                        if (name is [_, 'c', 'r', 'o', 'l', 'l', '-', 'p', 'a', 'd', 'd', 'i', 'n', 'g', '-', 'i', 'n', 'l', 'i', _, 'e'])
                        {
                            return CssPropertyId.ScrollPaddingInline;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'o':
                switch (name[8])
                {
                    case 'a':
                        if (name is ['s', 'c', 'r', 'o', 'l', 'l', '-', 'p', _, 'd', 'd', 'i', 'n', 'g', '-', 'b', 'o', 't', 't', _, 'm'])
                        {
                            return CssPropertyId.ScrollPaddingBottom;
                        }

                        return null;
                    case 'b':
                        if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', _, 'o', 'x', '-', 'd', 'i', 'r', 'e', 'c', 't', 'i', _, 'n'])
                        {
                            return CssPropertyId.WebkitBoxDirection;
                        }

                        return null;
                    case 'i':
                        if (name is ['f', 'o', 'n', 't', '-', 'v', 'a', 'r', _, 'a', 'n', 't', '-', 'p', 'o', 's', 'i', 't', 'i', _, 'n'])
                        {
                            return CssPropertyId.FontVariantPosition;
                        }

                        return null;
                    case 'm':
                        if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', _, 'a', 's', 'k', '-', 'p', 'o', 's', 'i', 't', 'i', _, 'n'])
                        {
                            return CssPropertyId.MaskPosition;
                        }

                        return null;
                    case 'n':
                        if (name is ['a', 'n', 'i', 'm', 'a', 't', 'i', 'o', _, '-', 'c', 'o', 'm', 'p', 'o', 's', 'i', 't', 'i', _, 'n'])
                        {
                            return CssPropertyId.AnimationComposition;
                        }

                        return null;
                    case 'o':
                        if (name is ['t', 'e', 'x', 't', '-', 'd', 'e', 'c', _, 'r', 'a', 't', 'i', 'o', 'n', '-', 'c', 'o', 'l', _, 'r'])
                        {
                            return CssPropertyId.TextDecorationColor;
                        }

                        return null;
                    case 'r':
                        if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', _, 'u', 'b', 'y', '-', 'p', 'o', 's', 'i', 't', 'i', _, 'n'])
                        {
                            return CssPropertyId.WebkitRubyPosition;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'p':
                switch (name[0])
                {
                    case 'c':
                        if (name is [_, 'o', 'r', 'n', 'e', 'r', '-', 't', 'o', 'p', '-', 'l', 'e', 'f', 't', '-', 's', 'h', 'a', _, 'e'])
                        {
                            return CssPropertyId.CornerTopLeftShape;
                        }

                        return null;
                    case 'v':
                        if (name is [_, 'i', 'e', 'w', '-', 't', 'r', 'a', 'n', 's', 'i', 't', 'i', 'o', 'n', '-', 's', 'c', 'o', _, 'e'])
                        {
                            return CssPropertyId.ViewTransitionScope;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'r':
                switch (name[8])
                {
                    case 'b':
                        if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', _, 'o', 'r', 'd', 'e', 'r', '-', 'b', 'e', 'f', 'o', _, 'e'])
                        {
                            return CssPropertyId.BorderBlockStart;
                        }

                        return null;
                    case 'e':
                        if (name is ['h', 'y', 'p', 'h', 'e', 'n', 'a', 't', _, '-', 'l', 'i', 'm', 'i', 't', '-', 'c', 'h', 'a', _, 's'])
                        {
                            return CssPropertyId.HyphenateLimitChars;
                        }

                        return null;
                    case 'm':
                        if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', _, 'a', 'r', 'g', 'i', 'n', '-', 'b', 'e', 'f', 'o', _, 'e'])
                        {
                            return CssPropertyId.MarginBlockStart;
                        }

                        return null;
                    case 'n':
                        if (name is ['a', 'n', 'i', 'm', 'a', 't', 'i', 'o', _, '-', 'r', 'a', 'n', 'g', 'e', '-', 's', 't', 'a', _, 't'])
                        {
                            return CssPropertyId.AnimationRangeStart;
                        }

                        return null;
                    case 'p':
                        if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', _, 'a', 'd', 'd', 'i', 'n', 'g', '-', 's', 't', 'a', _, 't'])
                        {
                            return CssPropertyId.PaddingInlineStart;
                        }

                        return null;
                    default:
                        return null;
                }
            case 's':
                if (name is ['v', 'i', 'e', 'w', '-', 't', 'r', 'a', 'n', 's', 'i', 't', 'i', 'o', 'n', '-', 'c', 'l', 'a', _, 's'])
                {
                    return CssPropertyId.ViewTransitionClass;
                }

                return null;
            case 't':
                switch (name[8])
                {
                    case 'l':
                        if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', _, 'o', 'g', 'i', 'c', 'a', 'l', '-', 'w', 'i', 'd', _, 'h'])
                        {
                            return CssPropertyId.InlineSize;
                        }

                        return null;
                    case 't':
                        if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', _, 'e', 'x', 't', '-', 's', 'e', 'c', 'u', 'r', 'i', _, 'y'])
                        {
                            return CssPropertyId.WebkitTextSecurity;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'u':
                switch (name[0])
                {
                    case '-':
                        if (name is [_, 'w', 'e', 'b', 'k', 'i', 't', '-', 'b', 'o', 'r', 'd', 'e', 'r', '-', 'r', 'a', 'd', 'i', _, 's'])
                        {
                            return CssPropertyId.BorderRadius;
                        }

                        return null;
                    case 'b':
                        if (name is [_, 'o', 'r', 'd', 'e', 'r', '-', 'e', 'n', 'd', '-', 'e', 'n', 'd', '-', 'r', 'a', 'd', 'i', _, 's'])
                        {
                            return CssPropertyId.BorderEndEndRadius;
                        }

                        return null;
                    case 'v':
                        if (name is [_, 'i', 'e', 'w', '-', 't', 'r', 'a', 'n', 's', 'i', 't', 'i', 'o', 'n', '-', 'g', 'r', 'o', _, 'p'])
                        {
                            return CssPropertyId.ViewTransitionGroup;
                        }

                        return null;
                    default:
                        return null;
                }
            default:
                return null;
        }
    }

    private static CssPropertyId? FindWithLength22(ReadOnlySpan<char> name)
    {
        switch (name[14])
        {
            case '-':
                if (name is ['r', 'o', 'w', '-', 'r', 'u', 'l', 'e', '-', 'i', 'n', 's', 'e', 't', _, 'c', 'a', 'p', '-', 'e', 'n', 'd'])
                {
                    return CssPropertyId.RowRuleInsetCapEnd;
                }

                return null;
            case 'a':
                if (name is ['p', 'o', 's', 'i', 't', 'i', 'o', 'n', '-', 't', 'r', 'y', '-', 'f', _, 'l', 'l', 'b', 'a', 'c', 'k', 's'])
                {
                    return CssPropertyId.PositionTryFallbacks;
                }

                return null;
            case 'e':
                if (name is ['-', 'e', 'p', 'u', 'b', '-', 't', 'e', 'x', 't', '-', 'o', 'r', 'i', _, 'n', 't', 'a', 't', 'i', 'o', 'n'])
                {
                    return CssPropertyId.WebkitTextOrientation;
                }

                return null;
            case 'g':
                if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', 'p', 'a', 'd', 'd', 'i', 'n', _, '-', 'b', 'e', 'f', 'o', 'r', 'e'])
                {
                    return CssPropertyId.PaddingBlockStart;
                }

                return null;
            case 'h':
                if (name is ['c', 'o', 'r', 'n', 'e', 'r', '-', 't', 'o', 'p', '-', 'r', 'i', 'g', _, 't', '-', 's', 'h', 'a', 'p', 'e'])
                {
                    return CssPropertyId.CornerTopRightShape;
                }

                return null;
            case 'i':
                switch (name[8])
                {
                    case 'a':
                        if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', _, 'n', 'i', 'm', 'a', 't', _, 'o', 'n', '-', 'n', 'a', 'm', 'e'])
                        {
                            return CssPropertyId.AnimationName;
                        }

                        return null;
                    case 'f':
                        if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', _, 'l', 'e', 'x', '-', 'd', _, 'r', 'e', 'c', 't', 'i', 'o', 'n'])
                        {
                            return CssPropertyId.FlexDirection;
                        }

                        return null;
                    case 'i':
                        if (name is ['f', 'o', 'n', 't', '-', 'v', 'a', 'r', _, 'a', 'n', 't', '-', 'l', _, 'g', 'a', 't', 'u', 'r', 'e', 's'])
                        {
                            return CssPropertyId.FontVariantLigatures;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'l':
                if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', 'l', 'o', 'g', 'i', 'c', 'a', _, '-', 'h', 'e', 'i', 'g', 'h', 't'])
                {
                    return CssPropertyId.BlockSize;
                }

                return null;
            case 'm':
                if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', 'f', 'o', 'n', 't', '-', 's', _, 'o', 'o', 't', 'h', 'i', 'n', 'g'])
                {
                    return CssPropertyId.WebkitFontSmoothing;
                }

                return null;
            case 'n':
                switch (name[18])
                {
                    case 'h':
                        switch (name[7])
                        {
                            case 'b':
                                if (name is ['c', 'o', 'r', 'n', 'e', 'r', '-', _, 'l', 'o', 'c', 'k', '-', 'e', _, 'd', '-', 's', _, 'a', 'p', 'e'])
                                {
                                    return CssPropertyId.CornerBlockEndShape;
                                }

                                return null;
                            case 's':
                                if (name is ['c', 'o', 'r', 'n', 'e', 'r', '-', _, 't', 'a', 'r', 't', '-', 'e', _, 'd', '-', 's', _, 'a', 'p', 'e'])
                                {
                                    return CssPropertyId.CornerStartEndShape;
                                }

                                return null;
                            default:
                                return null;
                        }
                    case 'i':
                        if (name is ['b', 'o', 'r', 'd', 'e', 'r', '-', 'b', 'l', 'o', 'c', 'k', '-', 'e', _, 'd', '-', 'w', _, 'd', 't', 'h'])
                        {
                            return CssPropertyId.BorderBlockEndWidth;
                        }

                        return null;
                    case 'o':
                        if (name is ['b', 'o', 'r', 'd', 'e', 'r', '-', 'b', 'l', 'o', 'c', 'k', '-', 'e', _, 'd', '-', 'c', _, 'l', 'o', 'r'])
                        {
                            return CssPropertyId.BorderBlockEndColor;
                        }

                        return null;
                    case 't':
                        if (name is ['b', 'o', 'r', 'd', 'e', 'r', '-', 'b', 'l', 'o', 'c', 'k', '-', 'e', _, 'd', '-', 's', _, 'y', 'l', 'e'])
                        {
                            return CssPropertyId.BorderBlockEndStyle;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'o':
                switch (name[13])
                {
                    case '-':
                        if (name is ['f', 'o', 'n', 't', '-', 'l', 'a', 'n', 'g', 'u', 'a', 'g', 'e', _, _, 'v', 'e', 'r', 'r', 'i', 'd', 'e'])
                        {
                            return CssPropertyId.FontLanguageOverride;
                        }

                        return null;
                    case 'b':
                        if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', 'm', 'a', 's', 'k', '-', _, _, 'x', '-', 'i', 'm', 'a', 'g', 'e'])
                        {
                            return CssPropertyId.WebkitMaskBoxImage;
                        }

                        return null;
                    case 'c':
                        if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', 'm', 'a', 's', 'k', '-', _, _, 'm', 'p', 'o', 's', 'i', 't', 'e'])
                        {
                            return CssPropertyId.MaskComposite;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'p':
                if (name is ['t', 'e', 'x', 't', '-', 'e', 'm', 'p', 'h', 'a', 's', 'i', 's', '-', _, 'o', 's', 'i', 't', 'i', 'o', 'n'])
                {
                    return CssPropertyId.TextEmphasisPosition;
                }

                return null;
            case 'r':
                if (name is ['c', 'o', 'r', 'n', 'e', 'r', '-', 'e', 'n', 'd', '-', 's', 't', 'a', _, 't', '-', 's', 'h', 'a', 'p', 'e'])
                {
                    return CssPropertyId.CornerEndStartShape;
                }

                return null;
            case 's':
                if (name is ['c', 'o', 'n', 't', 'a', 'i', 'n', '-', 'i', 'n', 't', 'r', 'i', 'n', _, 'i', 'c', '-', 's', 'i', 'z', 'e'])
                {
                    return CssPropertyId.ContainIntrinsicSize;
                }

                return null;
            case 't':
                if (name is ['b', 'o', 'r', 'd', 'e', 'r', '-', 't', 'o', 'p', '-', 'l', 'e', 'f', _, '-', 'r', 'a', 'd', 'i', 'u', 's'])
                {
                    return CssPropertyId.BorderTopLeftRadius;
                }

                return null;
            default:
                return null;
        }
    }

    private static CssPropertyId? FindWithLength23(ReadOnlySpan<char> name)
    {
        switch (name[21])
        {
            case '-':
                switch (name[22])
                {
                    case 'x':
                        if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', 'm', 'a', 's', 'k', '-', 'p', 'o', 's', 'i', 't', 'i', 'o', 'n', _, _])
                        {
                            return CssPropertyId.WebkitMaskPositionX;
                        }

                        return null;
                    case 'y':
                        if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', 'm', 'a', 's', 'k', '-', 'p', 'o', 's', 'i', 't', 'i', 'o', 'n', _, _])
                        {
                            return CssPropertyId.WebkitMaskPositionY;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'a':
                switch (name[0])
                {
                    case '-':
                        if (name is [_, 'w', 'e', 'b', 'k', 'i', 't', '-', 'a', 'n', 'i', 'm', 'a', 't', 'i', 'o', 'n', '-', 'd', 'e', 'l', _, 'y'])
                        {
                            return CssPropertyId.AnimationDelay;
                        }

                        return null;
                    case 'f':
                        if (name is [_, 'o', 'n', 't', '-', 'v', 'a', 'r', 'i', 'a', 'n', 't', '-', 'e', 'a', 's', 't', '-', 'a', 's', 'i', _, 'n'])
                        {
                            return CssPropertyId.FontVariantEastAsian;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'c':
                if (name is ['t', 'i', 'm', 'e', 'l', 'i', 'n', 'e', '-', 't', 'r', 'i', 'g', 'g', 'e', 'r', '-', 's', 'o', 'u', 'r', _, 'e'])
                {
                    return CssPropertyId.TimelineTriggerSource;
                }

                return null;
            case 'e':
                if (name is ['f', 'o', 'n', 't', '-', 'v', 'a', 'r', 'i', 'a', 'n', 't', '-', 'a', 'l', 't', 'e', 'r', 'n', 'a', 't', _, 's'])
                {
                    return CssPropertyId.FontVariantAlternates;
                }

                return null;
            case 'g':
                if (name is ['f', 'o', 'n', 't', '-', 'v', 'a', 'r', 'i', 'a', 't', 'i', 'o', 'n', '-', 's', 'e', 't', 't', 'i', 'n', _, 's'])
                {
                    return CssPropertyId.FontVariationSettings;
                }

                return null;
            case 'i':
                if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', 'b', 'a', 'c', 'k', 'g', 'r', 'o', 'u', 'n', 'd', '-', 'c', 'l', _, 'p'])
                {
                    return CssPropertyId.BackgroundClip;
                }

                return null;
            case 'l':
                switch (name[0])
                {
                    case '-':
                        if (name is [_, 'w', 'e', 'b', 'k', 'i', 't', '-', 't', 'r', 'a', 'n', 's', 'f', 'o', 'r', 'm', '-', 's', 't', 'y', _, 'e'])
                        {
                            return CssPropertyId.TransformStyle;
                        }

                        return null;
                    case 'b':
                        if (name is [_, 'o', 'r', 'd', 'e', 'r', '-', 'i', 'n', 'l', 'i', 'n', 'e', '-', 'e', 'n', 'd', '-', 's', 't', 'y', _, 'e'])
                        {
                            return CssPropertyId.BorderInlineEndStyle;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'n':
                switch (name[0])
                {
                    case '-':
                        if (name is [_, 'w', 'e', 'b', 'k', 'i', 't', '-', 'j', 'u', 's', 't', 'i', 'f', 'y', '-', 'c', 'o', 'n', 't', 'e', _, 't'])
                        {
                            return CssPropertyId.JustifyContent;
                        }

                        return null;
                    case 's':
                        if (name is [_, 'c', 'r', 'o', 'l', 'l', '-', 'm', 'a', 'r', 'g', 'i', 'n', '-', 'b', 'l', 'o', 'c', 'k', '-', 'e', _, 'd'])
                        {
                            return CssPropertyId.ScrollMarginBlockEnd;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'o':
                switch (name[0])
                {
                    case '-':
                        if (name is [_, 'w', 'e', 'b', 'k', 'i', 't', '-', 't', 'e', 'x', 't', '-', 'f', 'i', 'l', 'l', '-', 'c', 'o', 'l', _, 'r'])
                        {
                            return CssPropertyId.WebkitTextFillColor;
                        }

                        return null;
                    case 'b':
                        if (name is [_, 'o', 'r', 'd', 'e', 'r', '-', 'i', 'n', 'l', 'i', 'n', 'e', '-', 'e', 'n', 'd', '-', 'c', 'o', 'l', _, 'r'])
                        {
                            return CssPropertyId.BorderInlineEndColor;
                        }

                        return null;
                    case 'r':
                        if (name is [_, 'o', 'w', '-', 'r', 'u', 'l', 'e', '-', 'i', 'n', 's', 'e', 't', '-', 'j', 'u', 'n', 'c', 't', 'i', _, 'n'])
                        {
                            return CssPropertyId.RowRuleInsetJunction;
                        }

                        return null;
                    case 't':
                        if (name is [_, 'e', 'x', 't', '-', 'u', 'n', 'd', 'e', 'r', 'l', 'i', 'n', 'e', '-', 'p', 'o', 's', 'i', 't', 'i', _, 'n'])
                        {
                            return CssPropertyId.TextUnderlinePosition;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'p':
                if (name is ['c', 'o', 'r', 'n', 'e', 'r', '-', 'i', 'n', 'l', 'i', 'n', 'e', '-', 'e', 'n', 'd', '-', 's', 'h', 'a', _, 'e'])
                {
                    return CssPropertyId.CornerInlineEndShape;
                }

                return null;
            case 'r':
                if (name is ['c', 'o', 'l', 'u', 'm', 'n', '-', 'r', 'u', 'l', 'e', '-', 'i', 'n', 's', 'e', 't', '-', 's', 't', 'a', _, 't'])
                {
                    return CssPropertyId.ColumnRuleInsetStart;
                }

                return null;
            case 't':
                switch (name[0])
                {
                    case 'b':
                        if (name is [_, 'o', 'r', 'd', 'e', 'r', '-', 'i', 'n', 'l', 'i', 'n', 'e', '-', 'e', 'n', 'd', '-', 'w', 'i', 'd', _, 'h'])
                        {
                            return CssPropertyId.BorderInlineEndWidth;
                        }

                        return null;
                    case 'c':
                        if (name is [_, 'o', 'n', 't', 'a', 'i', 'n', '-', 'i', 'n', 't', 'r', 'i', 'n', 's', 'i', 'c', '-', 'w', 'i', 'd', _, 'h'])
                        {
                            return CssPropertyId.ContainIntrinsicWidth;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'u':
                switch (name[7])
                {
                    case 'e':
                        if (name is ['b', 'o', 'r', 'd', 'e', 'r', '-', _, 'n', 'd', '-', 's', 't', 'a', 'r', 't', '-', 'r', 'a', 'd', 'i', _, 's'])
                        {
                            return CssPropertyId.BorderEndStartRadius;
                        }

                        return null;
                    case 's':
                        if (name is ['b', 'o', 'r', 'd', 'e', 'r', '-', _, 't', 'a', 'r', 't', '-', 'e', 'n', 'd', '-', 'r', 'a', 'd', 'i', _, 's'])
                        {
                            return CssPropertyId.BorderStartEndRadius;
                        }

                        return null;
                    case 't':
                        if (name is ['b', 'o', 'r', 'd', 'e', 'r', '-', _, 'o', 'p', '-', 'r', 'i', 'g', 'h', 't', '-', 'r', 'a', 'd', 'i', _, 's'])
                        {
                            return CssPropertyId.BorderTopRightRadius;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'z':
                if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', 'b', 'a', 'c', 'k', 'g', 'r', 'o', 'u', 'n', 'd', '-', 's', 'i', _, 'e'])
                {
                    return CssPropertyId.BackgroundSize;
                }

                return null;
            default:
                return null;
        }
    }

    private static CssPropertyId? FindWithLength24(ReadOnlySpan<char> name)
    {
        switch (name[16])
        {
            case 'a':
                if (name is ['r', 'o', 'w', '-', 'r', 'u', 'l', 'e', '-', 'i', 'n', 's', 'e', 't', '-', 'c', _, 'p', '-', 's', 't', 'a', 'r', 't'])
                {
                    return CssPropertyId.RowRuleInsetCapStart;
                }

                return null;
            case 'c':
                if (name is ['c', 'o', 'n', 't', 'a', 'i', 'n', '-', 'i', 'n', 't', 'r', 'i', 'n', 's', 'i', _, '-', 'h', 'e', 'i', 'g', 'h', 't'])
                {
                    return CssPropertyId.ContainIntrinsicHeight;
                }

                return null;
            case 'e':
                switch (name[13])
                {
                    case 'o':
                        if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', 't', 'e', 'x', 't', '-', _, 'r', 'i', _, 'n', 't', 'a', 't', 'i', 'o', 'n'])
                        {
                            return CssPropertyId.WebkitTextOrientation;
                        }

                        return null;
                    case 's':
                        if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', 't', 'e', 'x', 't', '-', _, 'i', 'z', _, '-', 'a', 'd', 'j', 'u', 's', 't'])
                        {
                            return CssPropertyId.TextSizeAdjust;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'f':
                if (name is ['c', 'o', 'r', 'n', 'e', 'r', '-', 'b', 'o', 't', 't', 'o', 'm', '-', 'l', 'e', _, 't', '-', 's', 'h', 'a', 'p', 'e'])
                {
                    return CssPropertyId.CornerBottomLeftShape;
                }

                return null;
            case 'l':
                switch (name[7])
                {
                    case 'm':
                        if (name is ['s', 'c', 'r', 'o', 'l', 'l', '-', _, 'a', 'r', 'g', 'i', 'n', '-', 'i', 'n', _, 'i', 'n', 'e', '-', 'e', 'n', 'd'])
                        {
                            return CssPropertyId.ScrollMarginInlineEnd;
                        }

                        return null;
                    case 'p':
                        if (name is ['s', 'c', 'r', 'o', 'l', 'l', '-', _, 'a', 'd', 'd', 'i', 'n', 'g', '-', 'b', _, 'o', 'c', 'k', '-', 'e', 'n', 'd'])
                        {
                            return CssPropertyId.ScrollPaddingBlockEnd;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'm':
                if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', 't', 'r', 'a', 'n', 's', 'f', 'o', 'r', _, '-', 'o', 'r', 'i', 'g', 'i', 'n'])
                {
                    return CssPropertyId.TransformOrigin;
                }

                return null;
            case 'n':
                switch (name[19])
                {
                    case 'c':
                        if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', 'b', 'o', 'r', 'd', 'e', 'r', '-', 'e', _, 'd', '-', _, 'o', 'l', 'o', 'r'])
                        {
                            return CssPropertyId.BorderInlineEndColor;
                        }

                        return null;
                    case 's':
                        if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', 'b', 'o', 'r', 'd', 'e', 'r', '-', 'e', _, 'd', '-', _, 't', 'y', 'l', 'e'])
                        {
                            return CssPropertyId.BorderInlineEndStyle;
                        }

                        return null;
                    case 'w':
                        if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', 'b', 'o', 'r', 'd', 'e', 'r', '-', 'e', _, 'd', '-', _, 'i', 'd', 't', 'h'])
                        {
                            return CssPropertyId.BorderInlineEndWidth;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'o':
                if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', 't', 'r', 'a', 'n', 's', 'i', 't', 'i', _, 'n', '-', 'd', 'e', 'l', 'a', 'y'])
                {
                    return CssPropertyId.TransitionDelay;
                }

                return null;
            case 'r':
                switch (name[20])
                {
                    case 'h':
                        switch (name[7])
                        {
                            case 'b':
                                if (name is ['c', 'o', 'r', 'n', 'e', 'r', '-', _, 'l', 'o', 'c', 'k', '-', 's', 't', 'a', _, 't', '-', 's', _, 'a', 'p', 'e'])
                                {
                                    return CssPropertyId.CornerBlockStartShape;
                                }

                                return null;
                            case 's':
                                if (name is ['c', 'o', 'r', 'n', 'e', 'r', '-', _, 't', 'a', 'r', 't', '-', 's', 't', 'a', _, 't', '-', 's', _, 'a', 'p', 'e'])
                                {
                                    return CssPropertyId.CornerStartStartShape;
                                }

                                return null;
                            default:
                                return null;
                        }
                    case 'i':
                        if (name is ['b', 'o', 'r', 'd', 'e', 'r', '-', 'b', 'l', 'o', 'c', 'k', '-', 's', 't', 'a', _, 't', '-', 'w', _, 'd', 't', 'h'])
                        {
                            return CssPropertyId.BorderBlockStartWidth;
                        }

                        return null;
                    case 'o':
                        if (name is ['b', 'o', 'r', 'd', 'e', 'r', '-', 'b', 'l', 'o', 'c', 'k', '-', 's', 't', 'a', _, 't', '-', 'c', _, 'l', 'o', 'r'])
                        {
                            return CssPropertyId.BorderBlockStartColor;
                        }

                        return null;
                    case 't':
                        if (name is ['b', 'o', 'r', 'd', 'e', 'r', '-', 'b', 'l', 'o', 'c', 'k', '-', 's', 't', 'a', _, 't', '-', 's', _, 'y', 'l', 'e'])
                        {
                            return CssPropertyId.BorderBlockStartStyle;
                        }

                        return null;
                    default:
                        return null;
                }
            case 's':
                if (name is ['t', 'e', 'x', 't', '-', 'd', 'e', 'c', 'o', 'r', 'a', 't', 'i', 'o', 'n', '-', _, 'k', 'i', 'p', '-', 'i', 'n', 'k'])
                {
                    return CssPropertyId.TextDecorationSkipInk;
                }

                return null;
            default:
                return null;
        }
    }

    private static CssPropertyId? FindWithLength25(ReadOnlySpan<char> name)
    {
        switch (name[14])
        {
            case '-':
                switch (name[20])
                {
                    case '-':
                        if (name is ['f', 'o', 'n', 't', '-', 's', 'y', 'n', 't', 'h', 'e', 's', 'i', 's', _, 's', 'm', 'a', 'l', 'l', _, 'c', 'a', 'p', 's'])
                        {
                            return CssPropertyId.FontSynthesisSmallCaps;
                        }

                        return null;
                    case 'c':
                        if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', 'c', 'o', 'l', 'u', 'm', 'n', _, 'r', 'u', 'l', 'e', '-', _, 'o', 'l', 'o', 'r'])
                        {
                            return CssPropertyId.ColumnRuleColor;
                        }

                        return null;
                    case 'e':
                        if (name is ['s', 'c', 'r', 'o', 'l', 'l', '-', 'p', 'a', 'd', 'd', 'i', 'n', 'g', _, 'i', 'n', 'l', 'i', 'n', _, '-', 'e', 'n', 'd'])
                        {
                            return CssPropertyId.ScrollPaddingInlineEnd;
                        }

                        return null;
                    case 's':
                        if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', 'c', 'o', 'l', 'u', 'm', 'n', _, 'r', 'u', 'l', 'e', '-', _, 't', 'y', 'l', 'e'])
                        {
                            return CssPropertyId.ColumnRuleStyle;
                        }

                        return null;
                    case 'w':
                        if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', 'c', 'o', 'l', 'u', 'm', 'n', _, 'r', 'u', 'l', 'e', '-', _, 'i', 'd', 't', 'h'])
                        {
                            return CssPropertyId.ColumnRuleWidth;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'a':
                switch (name[0])
                {
                    case 'a':
                        if (name is [_, 'n', 'i', 'm', 'a', 't', 'i', 'o', 'n', '-', 'i', 't', 'e', 'r', _, 't', 'i', 'o', 'n', '-', 'c', 'o', 'u', 'n', 't'])
                        {
                            return CssPropertyId.AnimationIterationCount;
                        }

                        return null;
                    case 'o':
                        if (name is [_, 'v', 'e', 'r', 's', 'c', 'r', 'o', 'l', 'l', '-', 'b', 'e', 'h', _, 'v', 'i', 'o', 'r', '-', 'b', 'l', 'o', 'c', 'k'])
                        {
                            return CssPropertyId.OverscrollBehaviorBlock;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'b':
                if (name is ['s', 'c', 'r', 'o', 'l', 'l', '-', 'm', 'a', 'r', 'g', 'i', 'n', '-', _, 'l', 'o', 'c', 'k', '-', 's', 't', 'a', 'r', 't'])
                {
                    return CssPropertyId.ScrollMarginBlockStart;
                }

                return null;
            case 'd':
                if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', 'b', 'o', 'x', '-', 'o', 'r', _, 'i', 'n', 'a', 'l', '-', 'g', 'r', 'o', 'u', 'p'])
                {
                    return CssPropertyId.WebkitBoxOrdinalGroup;
                }

                return null;
            case 'g':
                switch (name[9])
                {
                    case 'a':
                        if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', 'm', _, 'x', '-', 'l', 'o', _, 'i', 'c', 'a', 'l', '-', 'w', 'i', 'd', 't', 'h'])
                        {
                            return CssPropertyId.MaxInlineSize;
                        }

                        return null;
                    case 'i':
                        if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', 'm', _, 'n', '-', 'l', 'o', _, 'i', 'c', 'a', 'l', '-', 'w', 'i', 'd', 't', 'h'])
                        {
                            return CssPropertyId.MinInlineSize;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'h':
                switch (name[20])
                {
                    case 'c':
                        if (name is ['-', 'e', 'p', 'u', 'b', '-', 't', 'e', 'x', 't', '-', 'e', 'm', 'p', _, 'a', 's', 'i', 's', '-', _, 'o', 'l', 'o', 'r'])
                        {
                            return CssPropertyId.TextEmphasisColor;
                        }

                        return null;
                    case 's':
                        if (name is ['-', 'e', 'p', 'u', 'b', '-', 't', 'e', 'x', 't', '-', 'e', 'm', 'p', _, 'a', 's', 'i', 's', '-', _, 't', 'y', 'l', 'e'])
                        {
                            return CssPropertyId.TextEmphasisStyle;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'i':
                if (name is ['r', 'o', 'w', '-', 'r', 'u', 'l', 'e', '-', 'v', 'i', 's', 'i', 'b', _, 'l', 'i', 't', 'y', '-', 'i', 't', 'e', 'm', 's'])
                {
                    return CssPropertyId.RowRuleVisibilityItems;
                }

                return null;
            case 'l':
                if (name is ['b', 'o', 'r', 'd', 'e', 'r', '-', 'b', 'o', 't', 't', 'o', 'm', '-', _, 'e', 'f', 't', '-', 'r', 'a', 'd', 'i', 'u', 's'])
                {
                    return CssPropertyId.BorderBottomLeftRadius;
                }

                return null;
            case 'n':
                switch (name[0])
                {
                    case 'a':
                        if (name is [_, 'n', 'i', 'm', 'a', 't', 'i', 'o', 'n', '-', 't', 'i', 'm', 'i', _, 'g', '-', 'f', 'u', 'n', 'c', 't', 'i', 'o', 'n'])
                        {
                            return CssPropertyId.AnimationTimingFunction;
                        }

                        return null;
                    case 't':
                        if (name is [_, 'e', 'x', 't', '-', 'd', 'e', 'c', 'o', 'r', 'a', 't', 'i', 'o', _, '-', 't', 'h', 'i', 'c', 'k', 'n', 'e', 's', 's'])
                        {
                            return CssPropertyId.TextDecorationThickness;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'o':
                if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', 'b', 'a', 'c', 'k', 'g', 'r', _, 'u', 'n', 'd', '-', 'o', 'r', 'i', 'g', 'i', 'n'])
                {
                    return CssPropertyId.BackgroundOrigin;
                }

                return null;
            case 'r':
                if (name is ['c', 'o', 'r', 'n', 'e', 'r', '-', 'b', 'o', 't', 't', 'o', 'm', '-', _, 'i', 'g', 'h', 't', '-', 's', 'h', 'a', 'p', 'e'])
                {
                    return CssPropertyId.CornerBottomRightShape;
                }

                return null;
            case 's':
                switch (name[21])
                {
                    case '-':
                        if (name is ['c', 'o', 'l', 'u', 'm', 'n', '-', 'r', 'u', 'l', 'e', '-', 'i', 'n', _, 'e', 't', '-', 'c', 'a', 'p', _, 'e', 'n', 'd'])
                        {
                            return CssPropertyId.ColumnRuleInsetCapEnd;
                        }

                        return null;
                    case 'h':
                        if (name is ['c', 'o', 'r', 'n', 'e', 'r', '-', 'i', 'n', 'l', 'i', 'n', 'e', '-', _, 't', 'a', 'r', 't', '-', 's', _, 'a', 'p', 'e'])
                        {
                            return CssPropertyId.CornerInlineStartShape;
                        }

                        return null;
                    case 'i':
                        if (name is ['b', 'o', 'r', 'd', 'e', 'r', '-', 'i', 'n', 'l', 'i', 'n', 'e', '-', _, 't', 'a', 'r', 't', '-', 'w', _, 'd', 't', 'h'])
                        {
                            return CssPropertyId.BorderInlineStartWidth;
                        }

                        return null;
                    case 'o':
                        if (name is ['b', 'o', 'r', 'd', 'e', 'r', '-', 'i', 'n', 'l', 'i', 'n', 'e', '-', _, 't', 'a', 'r', 't', '-', 'c', _, 'l', 'o', 'r'])
                        {
                            return CssPropertyId.BorderInlineStartColor;
                        }

                        return null;
                    case 't':
                        if (name is ['b', 'o', 'r', 'd', 'e', 'r', '-', 'i', 'n', 'l', 'i', 'n', 'e', '-', _, 't', 'a', 'r', 't', '-', 's', _, 'y', 'l', 'e'])
                        {
                            return CssPropertyId.BorderInlineStartStyle;
                        }

                        return null;
                    default:
                        return null;
                }
            case 't':
                switch (name[20])
                {
                    case 'a':
                        if (name is ['b', 'o', 'r', 'd', 'e', 'r', '-', 's', 't', 'a', 'r', 't', '-', 's', _, 'a', 'r', 't', '-', 'r', _, 'd', 'i', 'u', 's'])
                        {
                            return CssPropertyId.BorderStartStartRadius;
                        }

                        return null;
                    case 'c':
                        if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', 't', 'e', 'x', 't', '-', 's', _, 'r', 'o', 'k', 'e', '-', _, 'o', 'l', 'o', 'r'])
                        {
                            return CssPropertyId.WebkitTextStrokeColor;
                        }

                        return null;
                    case 'w':
                        if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', 't', 'e', 'x', 't', '-', 's', _, 'r', 'o', 'k', 'e', '-', _, 'i', 'd', 't', 'h'])
                        {
                            return CssPropertyId.WebkitTextStrokeWidth;
                        }

                        return null;
                    default:
                        return null;
                }
            default:
                return null;
        }
    }

    private static CssPropertyId? FindWithLength26(ReadOnlySpan<char> name)
    {
        switch (name[10])
        {
            case '-':
                switch (name[0])
                {
                    case 'o':
                        if (name is [_, 'v', 'e', 'r', 's', 'c', 'r', 'o', 'l', 'l', _, 'b', 'e', 'h', 'a', 'v', 'i', 'o', 'r', '-', 'i', 'n', 'l', 'i', 'n', 'e'])
                        {
                            return CssPropertyId.OverscrollBehaviorInline;
                        }

                        return null;
                    case 't':
                        if (name is [_, 'r', 'a', 'n', 's', 'i', 't', 'i', 'o', 'n', _, 't', 'i', 'm', 'i', 'n', 'g', '-', 'f', 'u', 'n', 'c', 't', 'i', 'o', 'n'])
                        {
                            return CssPropertyId.TransitionTimingFunction;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'a':
                switch (name[25])
                {
                    case 'x':
                        if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', 't', 'r', _, 'n', 's', 'f', 'o', 'r', 'm', '-', 'o', 'r', 'i', 'g', 'i', 'n', '-', _])
                        {
                            return CssPropertyId.WebkitTransformOriginX;
                        }

                        return null;
                    case 'y':
                        if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', 't', 'r', _, 'n', 's', 'f', 'o', 'r', 'm', '-', 'o', 'r', 'i', 'g', 'i', 'n', '-', _])
                        {
                            return CssPropertyId.WebkitTransformOriginY;
                        }

                        return null;
                    case 'z':
                        if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', 't', 'r', _, 'n', 's', 'f', 'o', 'r', 'm', '-', 'o', 'r', 'i', 'g', 'i', 'n', '-', _])
                        {
                            return CssPropertyId.WebkitTransformOriginZ;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'd':
                if (name is ['s', 'c', 'r', 'o', 'l', 'l', '-', 'p', 'a', 'd', _, 'i', 'n', 'g', '-', 'b', 'l', 'o', 'c', 'k', '-', 's', 't', 'a', 'r', 't'])
                {
                    return CssPropertyId.ScrollPaddingBlockStart;
                }

                return null;
            case 'e':
                if (name is ['c', 'o', 'l', 'u', 'm', 'n', '-', 'r', 'u', 'l', _, '-', 'i', 'n', 's', 'e', 't', '-', 'j', 'u', 'n', 'c', 't', 'i', 'o', 'n'])
                {
                    return CssPropertyId.ColumnRuleInsetJunction;
                }

                return null;
            case 'g':
                if (name is ['s', 'c', 'r', 'o', 'l', 'l', '-', 'm', 'a', 'r', _, 'i', 'n', '-', 'i', 'n', 'l', 'i', 'n', 'e', '-', 's', 't', 'a', 'r', 't'])
                {
                    return CssPropertyId.ScrollMarginInlineStart;
                }

                return null;
            case 'i':
                switch (name[8])
                {
                    case 'a':
                        if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', _, 'n', _, 'm', 'a', 't', 'i', 'o', 'n', '-', 'd', 'u', 'r', 'a', 't', 'i', 'o', 'n'])
                        {
                            return CssPropertyId.AnimationDuration;
                        }

                        return null;
                    case 'p':
                        if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', _, 'r', _, 'n', 't', '-', 'c', 'o', 'l', 'o', 'r', '-', 'a', 'd', 'j', 'u', 's', 't'])
                        {
                            return CssPropertyId.PrintColorAdjust;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'l':
                if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', 'c', 'o', _, 'u', 'm', 'n', '-', 'b', 'r', 'e', 'a', 'k', '-', 'a', 'f', 't', 'e', 'r'])
                {
                    return CssPropertyId.WebkitColumnBreakAfter;
                }

                return null;
            case 'n':
                if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', 'm', 'i', _, '-', 'l', 'o', 'g', 'i', 'c', 'a', 'l', '-', 'h', 'e', 'i', 'g', 'h', 't'])
                {
                    return CssPropertyId.MinBlockSize;
                }

                return null;
            case 'r':
                switch (name[21])
                {
                    case 'c':
                        switch (name[15])
                        {
                            case 'a':
                                if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', 'b', 'o', _, 'd', 'e', 'r', '-', _, 'f', 't', 'e', 'r', '-', _, 'o', 'l', 'o', 'r'])
                                {
                                    return CssPropertyId.BorderBlockEndColor;
                                }

                                return null;
                            case 's':
                                if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', 'b', 'o', _, 'd', 'e', 'r', '-', _, 't', 'a', 'r', 't', '-', _, 'o', 'l', 'o', 'r'])
                                {
                                    return CssPropertyId.BorderInlineStartColor;
                                }

                                return null;
                            default:
                                return null;
                        }
                    case 'r':
                        if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', 'p', 'e', _, 's', 'p', 'e', 'c', 't', 'i', 'v', 'e', '-', 'o', _, 'i', 'g', 'i', 'n'])
                        {
                            return CssPropertyId.PerspectiveOrigin;
                        }

                        return null;
                    case 's':
                        switch (name[15])
                        {
                            case 'a':
                                if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', 'b', 'o', _, 'd', 'e', 'r', '-', _, 'f', 't', 'e', 'r', '-', _, 't', 'y', 'l', 'e'])
                                {
                                    return CssPropertyId.BorderBlockEndStyle;
                                }

                                return null;
                            case 's':
                                if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', 'b', 'o', _, 'd', 'e', 'r', '-', _, 't', 'a', 'r', 't', '-', _, 't', 'y', 'l', 'e'])
                                {
                                    return CssPropertyId.BorderInlineStartStyle;
                                }

                                return null;
                            default:
                                return null;
                        }
                    case 'w':
                        switch (name[15])
                        {
                            case 'a':
                                if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', 'b', 'o', _, 'd', 'e', 'r', '-', _, 'f', 't', 'e', 'r', '-', _, 'i', 'd', 't', 'h'])
                                {
                                    return CssPropertyId.BorderBlockEndWidth;
                                }

                                return null;
                            case 's':
                                if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', 'b', 'o', _, 'd', 'e', 'r', '-', _, 't', 'a', 'r', 't', '-', _, 'i', 'd', 't', 'h'])
                                {
                                    return CssPropertyId.BorderInlineStartWidth;
                                }

                                return null;
                            default:
                                return null;
                        }
                    default:
                        return null;
                }
            case 't':
                if (name is ['b', 'o', 'r', 'd', 'e', 'r', '-', 'b', 'o', 't', _, 'o', 'm', '-', 'r', 'i', 'g', 'h', 't', '-', 'r', 'a', 'd', 'i', 'u', 's'])
                {
                    return CssPropertyId.BorderBottomRightRadius;
                }

                return null;
            case 'x':
                if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', 'm', 'a', _, '-', 'l', 'o', 'g', 'i', 'c', 'a', 'l', '-', 'h', 'e', 'i', 'g', 'h', 't'])
                {
                    return CssPropertyId.MaxBlockSize;
                }

                return null;
            default:
                return null;
        }
    }

    private static CssPropertyId? FindWithLength27(ReadOnlySpan<char> name)
    {
        switch (name[11])
        {
            case '-':
                switch (name[0])
                {
                    case '-':
                        if (name is [_, 'w', 'e', 'b', 'k', 'i', 't', '-', 't', 'a', 'p', _, 'h', 'i', 'g', 'h', 'l', 'i', 'g', 'h', 't', '-', 'c', 'o', 'l', 'o', 'r'])
                        {
                            return CssPropertyId.WebkitTapHighlightColor;
                        }

                        return null;
                    case 'c':
                        if (name is [_, 'o', 'l', 'u', 'm', 'n', '-', 'r', 'u', 'l', 'e', _, 'i', 'n', 's', 'e', 't', '-', 'c', 'a', 'p', '-', 's', 't', 'a', 'r', 't'])
                        {
                            return CssPropertyId.ColumnRuleInsetCapStart;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'd':
                switch (name[22])
                {
                    case 'c':
                        if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', 'b', 'o', 'r', _, 'e', 'r', '-', 'b', 'e', 'f', 'o', 'r', 'e', '-', _, 'o', 'l', 'o', 'r'])
                        {
                            return CssPropertyId.BorderBlockStartColor;
                        }

                        return null;
                    case 's':
                        if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', 'b', 'o', 'r', _, 'e', 'r', '-', 'b', 'e', 'f', 'o', 'r', 'e', '-', _, 't', 'y', 'l', 'e'])
                        {
                            return CssPropertyId.BorderBlockStartStyle;
                        }

                        return null;
                    case 'w':
                        if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', 'b', 'o', 'r', _, 'e', 'r', '-', 'b', 'e', 'f', 'o', 'r', 'e', '-', _, 'i', 'd', 't', 'h'])
                        {
                            return CssPropertyId.BorderBlockStartWidth;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'h':
                if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', 'h', 'y', 'p', _, 'e', 'n', 'a', 't', 'e', '-', 'c', 'h', 'a', 'r', 'a', 'c', 't', 'e', 'r'])
                {
                    return CssPropertyId.HyphenateCharacter;
                }

                return null;
            case 'i':
                if (name is ['s', 'c', 'r', 'o', 'l', 'l', '-', 'p', 'a', 'd', 'd', _, 'n', 'g', '-', 'i', 'n', 'l', 'i', 'n', 'e', '-', 's', 't', 'a', 'r', 't'])
                {
                    return CssPropertyId.ScrollPaddingInlineStart;
                }

                return null;
            case 'k':
                if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', 'b', 'a', 'c', _, 'f', 'a', 'c', 'e', '-', 'v', 'i', 's', 'i', 'b', 'i', 'l', 'i', 't', 'y'])
                {
                    return CssPropertyId.BackfaceVisibility;
                }

                return null;
            case 'm':
                switch (name[18])
                {
                    case 'd':
                        if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', 'a', 'n', 'i', _, 'a', 't', 'i', 'o', 'n', '-', _, 'i', 'r', 'e', 'c', 't', 'i', 'o', 'n'])
                        {
                            return CssPropertyId.AnimationDirection;
                        }

                        return null;
                    case 'f':
                        if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', 'a', 'n', 'i', _, 'a', 't', 'i', 'o', 'n', '-', _, 'i', 'l', 'l', '-', 'm', 'o', 'd', 'e'])
                        {
                            return CssPropertyId.AnimationFillMode;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'n':
                switch (name[19])
                {
                    case 'd':
                        if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', 't', 'r', 'a', _, 's', 'i', 't', 'i', 'o', 'n', '-', _, 'u', 'r', 'a', 't', 'i', 'o', 'n'])
                        {
                            return CssPropertyId.TransitionDuration;
                        }

                        return null;
                    case 'p':
                        if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', 't', 'r', 'a', _, 's', 'i', 't', 'i', 'o', 'n', '-', _, 'r', 'o', 'p', 'e', 'r', 't', 'y'])
                        {
                            return CssPropertyId.TransitionProperty;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'p':
                if (name is ['c', 'o', 'l', 'o', 'r', '-', 'i', 'n', 't', 'e', 'r', _, 'o', 'l', 'a', 't', 'i', 'o', 'n', '-', 'f', 'i', 'l', 't', 'e', 'r', 's'])
                {
                    return CssPropertyId.ColorInterpolationFilters;
                }

                return null;
            case 's':
                if (name is ['r', 'o', 'w', '-', 'r', 'u', 'l', 'e', '-', 'i', 'n', _, 'e', 't', '-', 'j', 'u', 'n', 'c', 't', 'i', 'o', 'n', '-', 'e', 'n', 'd'])
                {
                    return CssPropertyId.RowRuleInsetJunctionEnd;
                }

                return null;
            case 't':
                switch (name[22])
                {
                    case 'c':
                        if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', 't', 'e', 'x', _, '-', 'e', 'm', 'p', 'h', 'a', 's', 'i', 's', '-', _, 'o', 'l', 'o', 'r'])
                        {
                            return CssPropertyId.TextEmphasisColor;
                        }

                        return null;
                    case 's':
                        if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', 't', 'e', 'x', _, '-', 'e', 'm', 'p', 'h', 'a', 's', 'i', 's', '-', _, 't', 'y', 'l', 'e'])
                        {
                            return CssPropertyId.TextEmphasisStyle;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'u':
                switch (name[21])
                {
                    case 'b':
                        if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', 'c', 'o', 'l', _, 'm', 'n', '-', 'b', 'r', 'e', 'a', 'k', '-', _, 'e', 'f', 'o', 'r', 'e'])
                        {
                            return CssPropertyId.WebkitColumnBreakBefore;
                        }

                        return null;
                    case 'i':
                        if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', 'c', 'o', 'l', _, 'm', 'n', '-', 'b', 'r', 'e', 'a', 'k', '-', _, 'n', 's', 'i', 'd', 'e'])
                        {
                            return CssPropertyId.WebkitColumnBreakInside;
                        }

                        return null;
                    default:
                        return null;
                }
            default:
                return null;
        }
    }

    private static CssPropertyId? FindWithLength28(ReadOnlySpan<char> name)
    {
        switch (name[8])
        {
            case 'a':
                if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', _, 'n', 'i', 'm', 'a', 't', 'i', 'o', 'n', '-', 'p', 'l', 'a', 'y', '-', 's', 't', 'a', 't', 'e'])
                {
                    return CssPropertyId.AnimationPlayState;
                }

                return null;
            case 'b':
                if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', _, 'o', 'x', '-', 'd', 'e', 'c', 'o', 'r', 'a', 't', 'i', 'o', 'n', '-', 'b', 'r', 'e', 'a', 'k'])
                {
                    return CssPropertyId.WebkitBoxDecorationBreak;
                }

                return null;
            case 'i':
                if (name is ['c', 'o', 'n', 't', 'a', 'i', 'n', '-', _, 'n', 't', 'r', 'i', 'n', 's', 'i', 'c', '-', 'b', 'l', 'o', 'c', 'k', '-', 's', 'i', 'z', 'e'])
                {
                    return CssPropertyId.ContainIntrinsicBlockSize;
                }

                return null;
            case 'm':
                switch (name[23])
                {
                    case 's':
                        if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', _, 'a', 's', 'k', '-', 'b', 'o', 'x', '-', 'i', 'm', 'a', 'g', 'e', '-', _, 'l', 'i', 'c', 'e'])
                        {
                            return CssPropertyId.WebkitMaskBoxImageSlice;
                        }

                        return null;
                    case 'w':
                        if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', _, 'a', 's', 'k', '-', 'b', 'o', 'x', '-', 'i', 'm', 'a', 'g', 'e', '-', _, 'i', 'd', 't', 'h'])
                        {
                            return CssPropertyId.WebkitMaskBoxImageWidth;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'p':
                switch (name[27])
                {
                    case 'x':
                        if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', _, 'e', 'r', 's', 'p', 'e', 'c', 't', 'i', 'v', 'e', '-', 'o', 'r', 'i', 'g', 'i', 'n', '-', _])
                        {
                            return CssPropertyId.WebkitPerspectiveOriginX;
                        }

                        return null;
                    case 'y':
                        if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', _, 'e', 'r', 's', 'p', 'e', 'c', 't', 'i', 'v', 'e', '-', 'o', 'r', 'i', 'g', 'i', 'n', '-', _])
                        {
                            return CssPropertyId.WebkitPerspectiveOriginY;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'u':
                if (name is ['c', 'o', 'l', 'u', 'm', 'n', '-', 'r', _, 'l', 'e', '-', 'v', 'i', 's', 'i', 'b', 'i', 'l', 'i', 't', 'y', '-', 'i', 't', 'e', 'm', 's'])
                {
                    return CssPropertyId.ColumnRuleVisibilityItems;
                }

                return null;
            default:
                return null;
        }
    }

    private static CssPropertyId? FindWithLength29(ReadOnlySpan<char> name)
    {
        switch (name[24])
        {
            case '-':
                if (name is ['c', 'o', 'n', 't', 'a', 'i', 'n', '-', 'i', 'n', 't', 'r', 'i', 'n', 's', 'i', 'c', '-', 'i', 'n', 'l', 'i', 'n', 'e', _, 's', 'i', 'z', 'e'])
                {
                    return CssPropertyId.ContainIntrinsicInlineSize;
                }

                return null;
            case 'e':
                if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', 'm', 'a', 's', 'k', '-', 'b', 'o', 'x', '-', 'i', 'm', 'a', 'g', 'e', '-', 'r', _, 'p', 'e', 'a', 't'])
                {
                    return CssPropertyId.WebkitMaskBoxImageRepeat;
                }

                return null;
            case 'o':
                if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', 'm', 'a', 's', 'k', '-', 'b', 'o', 'x', '-', 'i', 'm', 'a', 'g', 'e', '-', 's', _, 'u', 'r', 'c', 'e'])
                {
                    return CssPropertyId.WebkitMaskBoxImageSource;
                }

                return null;
            case 'r':
                if (name is ['t', 'i', 'm', 'e', 'l', 'i', 'n', 'e', '-', 't', 'r', 'i', 'g', 'g', 'e', 'r', '-', 'a', 'c', 't', 'i', 'v', 'e', '-', _, 'a', 'n', 'g', 'e'])
                {
                    return CssPropertyId.TimelineTriggerActiveRange;
                }

                return null;
            case 's':
                switch (name[0])
                {
                    case '-':
                        if (name is [_, 'w', 'e', 'b', 'k', 'i', 't', '-', 's', 'h', 'a', 'p', 'e', '-', 'i', 'm', 'a', 'g', 'e', '-', 't', 'h', 'r', 'e', _, 'h', 'o', 'l', 'd'])
                        {
                            return CssPropertyId.ShapeImageThreshold;
                        }

                        return null;
                    case 'r':
                        if (name is [_, 'o', 'w', '-', 'r', 'u', 'l', 'e', '-', 'i', 'n', 's', 'e', 't', '-', 'j', 'u', 'n', 'c', 't', 'i', 'o', 'n', '-', _, 't', 'a', 'r', 't'])
                        {
                            return CssPropertyId.RowRuleInsetJunctionStart;
                        }

                        return null;
                    default:
                        return null;
                }
            case 't':
                if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', 'f', 'o', 'n', 't', '-', 'f', 'e', 'a', 't', 'u', 'r', 'e', '-', 's', 'e', 't', _, 'i', 'n', 'g', 's'])
                {
                    return CssPropertyId.FontFeatureSettings;
                }

                return null;
            case 'u':
                if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', 'm', 'a', 's', 'k', '-', 'b', 'o', 'x', '-', 'i', 'm', 'a', 'g', 'e', '-', 'o', _, 't', 's', 'e', 't'])
                {
                    return CssPropertyId.WebkitMaskBoxImageOutset;
                }

                return null;
            default:
                return null;
        }
    }

    private static CssPropertyId? FindWithLength30(ReadOnlySpan<char> name)
    {
        switch (name[8])
        {
            case 'b':
                if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', _, 'o', 'r', 'd', 'e', 'r', '-', 't', 'o', 'p', '-', 'l', 'e', 'f', 't', '-', 'r', 'a', 'd', 'i', 'u', 's'])
                {
                    return CssPropertyId.BorderTopLeftRadius;
                }

                return null;
            case 't':
                if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', _, 'e', 'x', 't', '-', 'e', 'm', 'p', 'h', 'a', 's', 'i', 's', '-', 'p', 'o', 's', 'i', 't', 'i', 'o', 'n'])
                {
                    return CssPropertyId.TextEmphasisPosition;
                }

                return null;
            case 'u':
                if (name is ['c', 'o', 'l', 'u', 'm', 'n', '-', 'r', _, 'l', 'e', '-', 'i', 'n', 's', 'e', 't', '-', 'j', 'u', 'n', 'c', 't', 'i', 'o', 'n', '-', 'e', 'n', 'd'])
                {
                    return CssPropertyId.ColumnRuleInsetJunctionEnd;
                }

                return null;
            default:
                return null;
        }
    }

    private static CssPropertyId? FindWithLength31(ReadOnlySpan<char> name)
    {
        switch (name[15])
        {
            case 't':
                if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', 'b', 'o', 'r', 'd', 'e', 'r', '-', _, 'o', 'p', '-', 'r', 'i', 'g', 'h', 't', '-', 'r', 'a', 'd', 'i', 'u', 's'])
                {
                    return CssPropertyId.BorderTopRightRadius;
                }

                return null;
            case 'v':
                if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', 'b', 'o', 'r', 'd', 'e', 'r', '-', _, 'e', 'r', 't', 'i', 'c', 'a', 'l', '-', 's', 'p', 'a', 'c', 'i', 'n', 'g'])
                {
                    return CssPropertyId.WebkitBorderVerticalSpacing;
                }

                return null;
            default:
                return null;
        }
    }

    private static CssPropertyId? FindWithLength32(ReadOnlySpan<char> name)
    {
        if (name is ['c', 'o', 'l', 'u', 'm', 'n', '-', 'r', 'u', 'l', 'e', '-', 'i', 'n', 's', 'e', 't', '-', 'j', 'u', 'n', 'c', 't', 'i', 'o', 'n', '-', 's', 't', 'a', 'r', 't'])
        {
            return CssPropertyId.ColumnRuleInsetJunctionStart;
        }

        return null;
    }

    private static CssPropertyId? FindWithLength33(ReadOnlySpan<char> name)
    {
        switch (name[29])
        {
            case '-':
                if (name is ['t', 'i', 'm', 'e', 'l', 'i', 'n', 'e', '-', 't', 'r', 'i', 'g', 'g', 'e', 'r', '-', 'a', 'c', 't', 'i', 'v', 'e', '-', 'r', 'a', 'n', 'g', 'e', _, 'e', 'n', 'd'])
                {
                    return CssPropertyId.TimelineTriggerActiveRangeEnd;
                }

                return null;
            case 'a':
                if (name is ['t', 'i', 'm', 'e', 'l', 'i', 'n', 'e', '-', 't', 'r', 'i', 'g', 'g', 'e', 'r', '-', 'a', 'c', 't', 'i', 'v', 'a', 't', 'i', 'o', 'n', '-', 'r', _, 'n', 'g', 'e'])
                {
                    return CssPropertyId.TimelineTriggerActivationRange;
                }

                return null;
            case 'c':
                if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', 'b', 'o', 'r', 'd', 'e', 'r', '-', 'h', 'o', 'r', 'i', 'z', 'o', 'n', 't', 'a', 'l', '-', 's', 'p', 'a', _, 'i', 'n', 'g'])
                {
                    return CssPropertyId.WebkitBorderHorizontalSpacing;
                }

                return null;
            case 'd':
                if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', 'b', 'o', 'r', 'd', 'e', 'r', '-', 'b', 'o', 't', 't', 'o', 'm', '-', 'l', 'e', 'f', 't', '-', 'r', 'a', _, 'i', 'u', 's'])
                {
                    return CssPropertyId.BorderBottomLeftRadius;
                }

                return null;
            case 'o':
                if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', 'a', 'n', 'i', 'm', 'a', 't', 'i', 'o', 'n', '-', 'i', 't', 'e', 'r', 'a', 't', 'i', 'o', 'n', '-', 'c', _, 'u', 'n', 't'])
                {
                    return CssPropertyId.AnimationIterationCount;
                }

                return null;
            case 't':
                if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', 'a', 'n', 'i', 'm', 'a', 't', 'i', 'o', 'n', '-', 't', 'i', 'm', 'i', 'n', 'g', '-', 'f', 'u', 'n', 'c', _, 'i', 'o', 'n'])
                {
                    return CssPropertyId.AnimationTimingFunction;
                }

                return null;
            default:
                return null;
        }
    }

    private static CssPropertyId? FindWithLength34(ReadOnlySpan<char> name)
    {
        switch (name[9])
        {
            case 'e':
                if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', 't', _, 'x', 't', '-', 'd', 'e', 'c', 'o', 'r', 'a', 't', 'i', 'o', 'n', 's', '-', 'i', 'n', '-', 'e', 'f', 'f', 'e', 'c', 't'])
                {
                    return CssPropertyId.WebkitTextDecorationsInEffect;
                }

                return null;
            case 'o':
                if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', 'b', _, 'r', 'd', 'e', 'r', '-', 'b', 'o', 't', 't', 'o', 'm', '-', 'r', 'i', 'g', 'h', 't', '-', 'r', 'a', 'd', 'i', 'u', 's'])
                {
                    return CssPropertyId.BorderBottomRightRadius;
                }

                return null;
            case 'r':
                if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', 't', _, 'a', 'n', 's', 'i', 't', 'i', 'o', 'n', '-', 't', 'i', 'm', 'i', 'n', 'g', '-', 'f', 'u', 'n', 'c', 't', 'i', 'o', 'n'])
                {
                    return CssPropertyId.TransitionTimingFunction;
                }

                return null;
            default:
                return null;
        }
    }

    private static CssPropertyId? FindWithLength35(ReadOnlySpan<char> name)
    {
        if (name is ['t', 'i', 'm', 'e', 'l', 'i', 'n', 'e', '-', 't', 'r', 'i', 'g', 'g', 'e', 'r', '-', 'a', 'c', 't', 'i', 'v', 'e', '-', 'r', 'a', 'n', 'g', 'e', '-', 's', 't', 'a', 'r', 't'])
        {
            return CssPropertyId.TimelineTriggerActiveRangeStart;
        }

        return null;
    }

    private static CssPropertyId? FindWithLength37(ReadOnlySpan<char> name)
    {
        if (name is ['t', 'i', 'm', 'e', 'l', 'i', 'n', 'e', '-', 't', 'r', 'i', 'g', 'g', 'e', 'r', '-', 'a', 'c', 't', 'i', 'v', 'a', 't', 'i', 'o', 'n', '-', 'r', 'a', 'n', 'g', 'e', '-', 'e', 'n', 'd'])
        {
            return CssPropertyId.TimelineTriggerActivationRangeEnd;
        }

        return null;
    }

    private static CssPropertyId? FindWithLength39(ReadOnlySpan<char> name)
    {
        if (name is ['t', 'i', 'm', 'e', 'l', 'i', 'n', 'e', '-', 't', 'r', 'i', 'g', 'g', 'e', 'r', '-', 'a', 'c', 't', 'i', 'v', 'a', 't', 'i', 'o', 'n', '-', 'r', 'a', 'n', 'g', 'e', '-', 's', 't', 'a', 'r', 't'])
        {
            return CssPropertyId.TimelineTriggerActivationRangeStart;
        }

        return null;
    }
}
