// CodeGenerator produced this file from CssKeywords.txt. Change that file and run the tool again.

using System;
using System.Collections.Immutable;

namespace HyperText.Css;

internal static class CssValueKeywords
{
    public const int Count = 1145;
    public const int MaximumLength = 34;

    // In the order of the enum.
    private static readonly ImmutableArray<string> Texts =
    [
        "-infinity", "-webkit-activelink", "-webkit-auto", "-webkit-baseline-middle", "-webkit-body", "-webkit-box",
        "-webkit-calc", "-webkit-center", "-webkit-control", "-webkit-cross-fade", "-webkit-fill-available",
        "-webkit-fit-content", "-webkit-flex", "-webkit-focus-ring-color", "-webkit-grab", "-webkit-grabbing",
        "-webkit-gradient", "-webkit-image-set", "-webkit-inline-box", "-webkit-inline-flex", "-webkit-isolate",
        "-webkit-isolate-override", "-webkit-left", "-webkit-legacy", "-webkit-linear-gradient", "-webkit-link",
        "-webkit-match-parent", "-webkit-max-content", "-webkit-min-content", "-webkit-mini-control",
        "-webkit-optimize-contrast", "-webkit-plaintext", "-webkit-radial-gradient",
        "-webkit-repeating-linear-gradient", "-webkit-repeating-radial-gradient", "-webkit-right",
        "-webkit-small-control", "-webkit-xxx-large", "-webkit-zoom-in", "-webkit-zoom-out", "a", "a3", "a4", "a5",
        "a98-rgb", "above", "abrupt", "abs", "absolute", "accentcolor", "accentcolortext", "accumulate", "acos",
        "active", "activeborder", "activecaption", "activetext", "add", "additive", "after", "after-edge",
        "after-white-space", "alias", "aliceblue", "all", "all-petite-caps", "all-scroll", "all-small-caps",
        "allow-discrete", "allow-end", "allow-keywords", "alpha", "alphabetic", "alternate", "alternate-reverse",
        "always", "anchor", "anchor-center", "anchor-position-follows-transforms", "anchor-size", "anchor-valid",
        "anchor-visible", "anchored", "anchors-visible", "annotation", "anonymous", "antialiased", "antiquewhite",
        "any", "anywhere", "appworkspace", "aqua", "aquamarine", "arc", "arg", "around", "asin", "at", "at-rule",
        "atan", "atan2", "attr", "auto", "auto-add", "auto-fill", "auto-fit", "auto-flow", "auto-phrase", "avar2",
        "avoid", "avoid-column", "avoid-page", "azure", "b", "b4", "b5", "back-button", "background", "backwards",
        "balance", "bar", "base", "base-select", "baseline", "before", "before-edge", "beige", "below", "between",
        "bevel", "bidi-override", "bisque", "black", "blanchedalmond", "blink", "blink-feature", "block", "block-axis",
        "block-end", "block-size", "block-start", "blue", "blueviolet", "blur", "bold", "bolder", "border",
        "border-area", "border-box", "both", "both-edges", "bottom", "bounding-box", "break-all", "break-spaces",
        "break-word", "brightness", "brown", "browser", "bullets", "burlywood", "butt", "button", "buttonborder",
        "buttonface", "buttonhighlight", "buttonshadow", "buttontext", "by", "c", "cadetblue", "calc", "calc-size",
        "canvas", "canvastext", "cap", "cap-height", "capitalize", "caption", "captiontext", "ccw", "cell", "center",
        "central", "ch-width", "chain", "character-variant", "chartreuse", "checkbox", "chocolate", "circle", "clamp",
        "clear", "clip", "clone", "close", "close-quote", "closest-corner", "closest-side", "coarse", "col-resize",
        "collapse", "collection", "color", "color-burn", "color-CBDT", "color-COLRv0", "color-COLRv1", "color-dodge",
        "color-mix", "color-sbix", "color-stop", "color-SVG", "column", "column-over-row", "column-reverse",
        "common-ligatures", "compact", "condensed", "conic-gradient", "consistent", "constrained", "contain",
        "container-progress", "content", "content-block-size", "content-box", "content-height", "content-inline-size",
        "content-width", "contents", "context-fill", "context-menu", "context-stroke", "contextual", "continuous",
        "contrast", "contrast-color", "copy", "coral", "cornflowerblue", "cornsilk", "cos", "counter", "counters",
        "cover", "crimson", "crisp-edges", "crispedges", "cross-fade", "cross-origin", "crosshair", "cubic-bezier",
        "currentcolor", "cursive", "curve", "custom", "cw", "cyan", "cyclic", "dark", "darkblue", "darkcyan", "darken",
        "darkgoldenrod", "darkgray", "darkgreen", "darkgrey", "darkkhaki", "darkmagenta", "darkolivegreen",
        "darkorange", "darkorchid", "darkred", "darksalmon", "darkseagreen", "darkslateblue", "darkslategray",
        "darkslategrey", "darkturquoise", "darkviolet", "dashed", "decimal", "decreasing", "deeppink", "deepskyblue",
        "default", "dense", "destination-atop", "destination-in", "destination-out", "destination-over",
        "diagonal-fractions", "difference", "digits", "dimgray", "dimgrey", "disc", "disclosure-closed",
        "disclosure-open", "discretionary-ligatures", "display-p3", "display-p3-linear", "distribute", "document",
        "dodgerblue", "dot", "dotted", "double", "double-circle", "down", "drag", "drop", "drop-shadow", "dynamic",
        "dynamic-range-limit-mix", "e", "e-resize", "each-line", "ease", "ease-in", "ease-in-out", "ease-out",
        "economy", "element", "ellipse", "ellipsis", "else", "embed", "embedded-opentype", "emoji", "enabled", "end",
        "entry", "entry-crossing", "env", "evenodd", "ew-resize", "ex", "ex-height", "exact", "exclude", "exclusion",
        "exit", "exit-crossing", "exp", "expanded", "extends", "extra-condensed", "extra-expanded", "fabricated",
        "fallback", "false", "fantasy", "farthest-corner", "farthest-side", "fast", "features-aat", "features-graphite",
        "features-opentype", "field", "fieldtext", "fill", "fill-box", "fill-reverse", "filled", "fine", "firebrick",
        "first", "first-baseline", "fit-content", "fixed", "flat", "flex", "flex-end", "flex-flow", "flex-start",
        "flex-visual", "flip-block", "flip-inline", "flip-start", "flip-x", "flip-y", "floralwhite", "flow", "flow-end",
        "flow-root", "flow-start", "folded", "font-format", "font-tech", "forestgreen", "format", "forwards", "frames",
        "from", "from-font", "from-image", "fuchsia", "full-size-kana", "full-width", "fullscreen", "g", "gainsboro",
        "geometricprecision", "ghostwhite", "gold", "goldenrod", "grab", "grabbing", "grammar-error", "gray",
        "grayscale", "graytext", "green", "greenyellow", "grey", "grid", "grid-columns", "grid-lanes",
        "grid-lanes-flow", "grid-lanes-order", "grid-lanes-track", "grid-order", "grid-rows", "groove", "grow", "h",
        "half-border-box", "hand", "hanging", "hard-light", "height", "help", "hidden", "hide", "high", "highlight",
        "highlighttext", "historical-forms", "historical-ligatures", "hline", "honeydew", "horizontal", "horizontal-tb",
        "hotpink", "hover", "hsl", "hsla", "hue", "hue-rotate", "hwb", "hypot", "ic-height", "ic-width", "icon",
        "ident", "ideographic", "if", "image", "image-set", "in", "inactiveborder", "inactivecaption",
        "inactivecaptiontext", "increasing", "incremental", "indianred", "indigo", "inert", "infinite", "infinity",
        "infobackground", "infotext", "inherit", "initial", "initial-only", "inline", "inline-axis", "inline-block",
        "inline-end", "inline-flex", "inline-grid", "inline-grid-lanes", "inline-layout", "inline-size", "inline-start",
        "inline-table", "inset", "inside", "integrity", "inter-character", "inter-word", "interlace", "intersect",
        "intersection", "invert", "inverted", "isolate", "isolate-override", "italic", "ivory", "jis-b4", "jis-b5",
        "jis04", "jis78", "jis83", "jis90", "jump-both", "jump-end", "jump-none", "jump-start", "justify", "keep-all",
        "khaki", "l", "lab", "landscape", "large", "larger", "last", "last-baseline", "lavender", "lavenderblush",
        "lawngreen", "layer", "layered", "layout", "lch", "ledger", "left", "legacy", "legal", "lemonchiffon", "less",
        "letter", "light", "light-dark", "lightblue", "lightcoral", "lightcyan", "lighten", "lighter",
        "lightgoldenrodyellow", "lightgray", "lightgreen", "lightgrey", "lightpink", "lightsalmon", "lightseagreen",
        "lightskyblue", "lightslategray", "lightslategrey", "lightsteelblue", "lightyellow", "lime", "limegreen",
        "line", "line-through", "linear", "linear-gradient", "linearrgb", "linen", "lining-nums", "links", "linktext",
        "list-item", "listbox", "literal-punctuation", "local", "log", "logical", "longer", "loose", "lowercase", "lr",
        "lr-tb", "ltr", "luminance", "luminosity", "magenta", "mandatory", "manipulation", "manual", "margin-box",
        "mark", "markers", "marktext", "maroon", "match-element", "match-parent", "match-source", "math", "math-auto",
        "mathematical", "matrix", "matrix3d", "max", "max-content", "maximized", "media", "media-progress", "medium",
        "mediumaquamarine", "mediumblue", "mediumorchid", "mediumpurple", "mediumseagreen", "mediumslateblue",
        "mediumspringgreen", "mediumturquoise", "mediumvioletred", "menu", "menulist", "menulist-button", "menutext",
        "message-box", "meter", "middle", "midnightblue", "min", "min-content", "minimal-ui", "minimized", "minmax",
        "mintcream", "mistyrose", "miter", "mixed", "moccasin", "mod", "monospace", "more", "most-block-size",
        "most-height", "most-inline-size", "most-width", "move", "multiply", "n-resize", "named-feature", "nan",
        "navajowhite", "navigation", "navy", "ne-resize", "nearest", "nesw-resize", "no-autospace", "no-change",
        "no-clamp", "no-clip", "no-close-quote", "no-common-ligatures", "no-contextual", "no-discretionary-ligatures",
        "no-drag", "no-drop", "no-ellipsis", "no-historical-ligatures", "no-limit", "no-open-quote", "no-overflow",
        "no-preference", "no-punctuation", "no-referrer", "no-referrer-when-downgrade", "no-repeat",
        "non-scaling-stroke", "none", "nonzero", "normal", "not-allowed", "notch", "nowrap", "ns-resize", "numbers",
        "numeric", "numeric-only", "nw-resize", "nwse-resize", "oblique", "of", "off", "oklab", "oklch", "oldlace",
        "oldstyle-nums", "olive", "olivedrab", "on", "on-demand", "once", "only", "opacity", "open", "open-quote",
        "opentype", "optimizelegibility", "optimizequality", "optimizespeed", "optional", "orange", "orangered",
        "orchid", "ordinal", "origin", "origin-when-cross-origin", "ornaments", "outset", "outside", "over",
        "overlap-join", "overlay", "overline", "p3", "padding", "padding-box", "page", "paged", "paint", "painted",
        "pair", "palegoldenrod", "palegreen", "palette-mix", "palettes", "paleturquoise", "palevioletred", "pan-down",
        "pan-left", "pan-right", "pan-up", "pan-x", "pan-y", "papayawhip", "param", "path", "pause", "paused",
        "peachpuff", "per-line", "per-line-all", "perspective", "peru", "petite-caps", "pi", "picture-in-picture",
        "pinch-zoom", "pink", "pixelated", "plaintext", "play", "play-alternate", "play-backwards", "play-forwards",
        "play-once", "play-pause", "plum", "plus-lighter", "pointer", "polygon", "portrait", "position-area", "pow",
        "powderblue", "pre", "pre-line", "pre-wrap", "preserve", "preserve-3d", "preserve-breaks",
        "preserve-parent-color", "pretty", "preview", "progress", "progress-bar", "progressive", "prophoto-rgb",
        "proportional-nums", "proportional-width", "proximity", "purple", "push", "r", "radial", "radial-gradient",
        "radio", "raise", "random", "ray", "read-only", "read-write", "read-write-plaintext-only", "rebeccapurple",
        "rec2020", "rec2100-linear", "rect", "recto", "red", "reduce", "referrer-policy", "relative", "rem", "repeat",
        "repeat-x", "repeat-y", "repeating-conic-gradient", "repeating-linear-gradient", "repeating-radial-gradient",
        "replace", "replay", "reset", "reset-size", "returns", "reverse", "reversed", "revert", "revert-layer",
        "revert-rule", "rgb", "rgba", "ridge", "right", "rl", "rl-tb", "root", "rosybrown", "rotate", "rotate-left",
        "rotate-right", "rotate3d", "rotateX", "rotateY", "rotateZ", "round", "row", "row-over-column", "row-resize",
        "row-reverse", "royalblue", "rtl", "ruby", "ruby-text", "running", "s", "s-resize", "saddlebrown", "safe",
        "salmon", "same-origin", "sandybrown", "sans-serif", "saturate", "saturation", "scale", "scale-down", "scale3d",
        "scaleX", "scaleY", "scaleZ", "scoop", "scope", "screen", "scroll", "scroll-position", "scroll-state",
        "scrollbar", "se-resize", "seagreen", "searchfield", "seashell", "selecteditem", "selecteditemtext", "selector",
        "self", "self-block", "self-block-end", "self-block-start", "self-end", "self-inline", "self-inline-end",
        "self-inline-start", "self-start", "self-x-end", "self-x-start", "self-y-end", "self-y-start", "semi-condensed",
        "semi-expanded", "separate", "sepia", "serif", "sesame", "shape", "shorter", "show", "shrink", "shrink-to-fit",
        "sibling-count", "sibling-index", "sides", "sideways", "sideways-lr", "sideways-right", "sideways-rl", "sienna",
        "sign", "silver", "simplified", "sin", "single-axis-scroll-container", "size", "skew", "skewX", "skewY",
        "skyblue", "slashed-zero", "slateblue", "slategray", "slategrey", "slice", "slider-vertical", "slow", "small",
        "small-caps", "small-caption", "smaller", "smooth", "snow", "soft-light", "solid", "source-atop", "source-in",
        "source-order", "source-out", "source-over", "space", "space-all", "space-around", "space-between",
        "space-evenly", "space-first", "spaces", "span", "span-all", "span-block-end", "span-block-start",
        "span-bottom", "span-end", "span-inline-end", "span-inline-start", "span-left", "span-right",
        "span-self-block-end", "span-self-block-start", "span-self-end", "span-self-inline-end",
        "span-self-inline-start", "span-self-start", "span-self-x-end", "span-self-x-start", "span-self-y-end",
        "span-self-y-start", "span-start", "span-top", "span-x-end", "span-x-start", "span-y-end", "span-y-start",
        "spell-out", "spelling-error", "springgreen", "sqrt", "square", "squircle", "srgb", "srgb-linear", "stable",
        "stacked-fractions", "standalone", "standard", "start", "state", "static", "status-bar", "steelblue",
        "step-end", "step-start", "steps", "sticky", "stopped", "stretch", "strict", "strict-origin",
        "strict-origin-when-cross-origin", "stroke", "stroke-box", "style", "styleset", "stylistic", "sub", "subgrid",
        "subpixel-antialiased", "subtract", "super", "superellipse", "supports", "svg", "sw-resize", "swap", "swash",
        "symbolic", "symbols", "system-ui", "tabbed", "table", "table-caption", "table-cell", "table-column",
        "table-column-group", "table-footer-group", "table-header-group", "table-row", "table-row-group", "tabs",
        "tabular-nums", "tan", "tb", "tb-rl", "teal", "tech", "text", "text-after-edge", "text-before-edge",
        "text-bottom", "text-top", "textarea", "textfield", "thick", "thin", "thistle", "threeddarkshadow",
        "threedface", "threedhighlight", "threedlightshadow", "threedshadow", "titling-caps", "to", "to-zero", "tomato",
        "top", "track-reverse", "traditional", "translate", "translate3d", "translateX", "translateY", "translateZ",
        "transparent", "triangle", "trim-both", "trim-end", "trim-start", "true", "truetype", "turquoise", "type",
        "ultra-condensed", "ultra-expanded", "under", "underline", "underscore", "unframed", "unicase", "unicode",
        "unsafe", "unsafe-url", "unset", "up", "uppercase", "upright", "url", "url-pattern", "use-credentials",
        "use-script", "var", "variations", "verso", "vertical", "vertical-lr", "vertical-right", "vertical-rl",
        "vertical-text", "view", "view-box", "violet", "visible", "visiblefill", "visiblepainted", "visiblestroke",
        "visitedtext", "visual", "vline", "w", "w-resize", "wait", "wavy", "weight", "wheat", "white", "whitesmoke",
        "width", "window", "window-controls-overlay", "windowframe", "windowtext", "with", "woff", "woff2", "words",
        "wrap", "wrap-reverse", "x", "x-end", "x-large", "x-small", "x-start", "xor", "xx-large", "xx-small",
        "xxx-large", "xywh", "xyz", "xyz-d50", "xyz-d65", "y", "y-end", "y-start", "yellow", "yellowgreen", "z", "zoom",
        "zoom-in", "zoom-out",
    ];

    public static string GetText(CssValueKeyword keyword)
    {
        return Texts[(int)keyword];
    }

    // The comparison is exact, so HTML text has to be in lower case already.
    public static CssValueKeyword? Find(ReadOnlySpan<char> name)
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
            case 28:
                return FindWithLength28(name);
            case 31:
                return FindWithLength31(name);
            case 33:
                return FindWithLength33(name);
            case 34:
                return FindWithLength34(name);
            default:
                return null;
        }
    }

    private static CssValueKeyword? FindWithLength1(ReadOnlySpan<char> name)
    {
        switch (name[0])
        {
            case 'a':
                return CssValueKeyword.A;
            case 'b':
                return CssValueKeyword.B;
            case 'c':
                return CssValueKeyword.C;
            case 'e':
                return CssValueKeyword.E;
            case 'g':
                return CssValueKeyword.G;
            case 'h':
                return CssValueKeyword.H;
            case 'l':
                return CssValueKeyword.L;
            case 'r':
                return CssValueKeyword.R;
            case 's':
                return CssValueKeyword.S;
            case 'w':
                return CssValueKeyword.W;
            case 'x':
                return CssValueKeyword.X;
            case 'y':
                return CssValueKeyword.Y;
            case 'z':
                return CssValueKeyword.Z;
            default:
                return null;
        }
    }

    private static CssValueKeyword? FindWithLength2(ReadOnlySpan<char> name)
    {
        switch (name[1])
        {
            case '3':
                switch (name[0])
                {
                    case 'a':
                        return CssValueKeyword.A3;
                    case 'p':
                        return CssValueKeyword.P3;
                    default:
                        return null;
                }
            case '4':
                switch (name[0])
                {
                    case 'a':
                        return CssValueKeyword.A4;
                    case 'b':
                        return CssValueKeyword.B4;
                    default:
                        return null;
                }
            case '5':
                switch (name[0])
                {
                    case 'a':
                        return CssValueKeyword.A5;
                    case 'b':
                        return CssValueKeyword.B5;
                    default:
                        return null;
                }
            case 'b':
                if (name is ['t', _])
                {
                    return CssValueKeyword.Tb;
                }

                return null;
            case 'f':
                switch (name[0])
                {
                    case 'i':
                        return CssValueKeyword.If;
                    case 'o':
                        return CssValueKeyword.Of;
                    default:
                        return null;
                }
            case 'i':
                if (name is ['p', _])
                {
                    return CssValueKeyword.Pi;
                }

                return null;
            case 'l':
                if (name is ['r', _])
                {
                    return CssValueKeyword.Rl;
                }

                return null;
            case 'n':
                switch (name[0])
                {
                    case 'i':
                        return CssValueKeyword.In;
                    case 'o':
                        return CssValueKeyword.On;
                    default:
                        return null;
                }
            case 'o':
                if (name is ['t', _])
                {
                    return CssValueKeyword.To;
                }

                return null;
            case 'p':
                if (name is ['u', _])
                {
                    return CssValueKeyword.Up;
                }

                return null;
            case 'r':
                if (name is ['l', _])
                {
                    return CssValueKeyword.Lr;
                }

                return null;
            case 't':
                if (name is ['a', _])
                {
                    return CssValueKeyword.At;
                }

                return null;
            case 'w':
                if (name is ['c', _])
                {
                    return CssValueKeyword.Cw;
                }

                return null;
            case 'x':
                if (name is ['e', _])
                {
                    return CssValueKeyword.Ex;
                }

                return null;
            case 'y':
                if (name is ['b', _])
                {
                    return CssValueKeyword.By;
                }

                return null;
            default:
                return null;
        }
    }

    private static CssValueKeyword? FindWithLength3(ReadOnlySpan<char> name)
    {
        switch (name[1])
        {
            case 'a':
                switch (name[0])
                {
                    case 'b':
                        if (name is [_, _, 'r'])
                        {
                            return CssValueKeyword.Bar;
                        }

                        return null;
                    case 'c':
                        if (name is [_, _, 'p'])
                        {
                            return CssValueKeyword.Cap;
                        }

                        return null;
                    case 'l':
                        if (name is [_, _, 'b'])
                        {
                            return CssValueKeyword.Lab;
                        }

                        return null;
                    case 'm':
                        if (name is [_, _, 'x'])
                        {
                            return CssValueKeyword.Max;
                        }

                        return null;
                    case 'n':
                        if (name is [_, _, 'n'])
                        {
                            return CssValueKeyword.Nan;
                        }

                        return null;
                    case 'r':
                        if (name is [_, _, 'y'])
                        {
                            return CssValueKeyword.Ray;
                        }

                        return null;
                    case 't':
                        if (name is [_, _, 'n'])
                        {
                            return CssValueKeyword.Tan;
                        }

                        return null;
                    case 'v':
                        if (name is [_, _, 'r'])
                        {
                            return CssValueKeyword.Var;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'b':
                if (name is ['a', _, 's'])
                {
                    return CssValueKeyword.Abs;
                }

                return null;
            case 'c':
                switch (name[0])
                {
                    case 'c':
                        if (name is [_, _, 'w'])
                        {
                            return CssValueKeyword.Ccw;
                        }

                        return null;
                    case 'l':
                        if (name is [_, _, 'h'])
                        {
                            return CssValueKeyword.Lch;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'd':
                if (name is ['a', _, 'd'])
                {
                    return CssValueKeyword.Add;
                }

                return null;
            case 'e':
                switch (name[2])
                {
                    case 'd':
                        if (name is ['r', _, _])
                        {
                            return CssValueKeyword.Red;
                        }

                        return null;
                    case 'm':
                        if (name is ['r', _, _])
                        {
                            return CssValueKeyword.Rem;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'f':
                if (name is ['o', _, 'f'])
                {
                    return CssValueKeyword.Off;
                }

                return null;
            case 'g':
                if (name is ['r', _, 'b'])
                {
                    return CssValueKeyword.Rgb;
                }

                return null;
            case 'i':
                switch (name[0])
                {
                    case 'm':
                        if (name is [_, _, 'n'])
                        {
                            return CssValueKeyword.Min;
                        }

                        return null;
                    case 's':
                        if (name is [_, _, 'n'])
                        {
                            return CssValueKeyword.Sin;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'l':
                if (name is ['a', _, 'l'])
                {
                    return CssValueKeyword.All;
                }

                return null;
            case 'n':
                switch (name[2])
                {
                    case 'd':
                        if (name is ['e', _, _])
                        {
                            return CssValueKeyword.End;
                        }

                        return null;
                    case 'v':
                        if (name is ['e', _, _])
                        {
                            return CssValueKeyword.Env;
                        }

                        return null;
                    case 'y':
                        if (name is ['a', _, _])
                        {
                            return CssValueKeyword.Any;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'o':
                switch (name[0])
                {
                    case 'c':
                        if (name is [_, _, 's'])
                        {
                            return CssValueKeyword.Cos;
                        }

                        return null;
                    case 'd':
                        if (name is [_, _, 't'])
                        {
                            return CssValueKeyword.Dot;
                        }

                        return null;
                    case 'l':
                        if (name is [_, _, 'g'])
                        {
                            return CssValueKeyword.Log;
                        }

                        return null;
                    case 'm':
                        if (name is [_, _, 'd'])
                        {
                            return CssValueKeyword.Mod;
                        }

                        return null;
                    case 'p':
                        if (name is [_, _, 'w'])
                        {
                            return CssValueKeyword.Pow;
                        }

                        return null;
                    case 'r':
                        if (name is [_, _, 'w'])
                        {
                            return CssValueKeyword.Row;
                        }

                        return null;
                    case 't':
                        if (name is [_, _, 'p'])
                        {
                            return CssValueKeyword.Top;
                        }

                        return null;
                    case 'x':
                        if (name is [_, _, 'r'])
                        {
                            return CssValueKeyword.Xor;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'r':
                switch (name[2])
                {
                    case 'c':
                        if (name is ['a', _, _])
                        {
                            return CssValueKeyword.Arc;
                        }

                        return null;
                    case 'e':
                        if (name is ['p', _, _])
                        {
                            return CssValueKeyword.Pre;
                        }

                        return null;
                    case 'g':
                        if (name is ['a', _, _])
                        {
                            return CssValueKeyword.Arg;
                        }

                        return null;
                    case 'l':
                        if (name is ['u', _, _])
                        {
                            return CssValueKeyword.Url;
                        }

                        return null;
                    default:
                        return null;
                }
            case 's':
                if (name is ['h', _, 'l'])
                {
                    return CssValueKeyword.Hsl;
                }

                return null;
            case 't':
                switch (name[0])
                {
                    case 'l':
                        if (name is [_, _, 'r'])
                        {
                            return CssValueKeyword.Ltr;
                        }

                        return null;
                    case 'r':
                        if (name is [_, _, 'l'])
                        {
                            return CssValueKeyword.Rtl;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'u':
                switch (name[0])
                {
                    case 'h':
                        if (name is [_, _, 'e'])
                        {
                            return CssValueKeyword.Hue;
                        }

                        return null;
                    case 's':
                        if (name is [_, _, 'b'])
                        {
                            return CssValueKeyword.Sub;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'v':
                if (name is ['s', _, 'g'])
                {
                    return CssValueKeyword.Svg;
                }

                return null;
            case 'w':
                if (name is ['h', _, 'b'])
                {
                    return CssValueKeyword.Hwb;
                }

                return null;
            case 'x':
                if (name is ['e', _, 'p'])
                {
                    return CssValueKeyword.Exp;
                }

                return null;
            case 'y':
                if (name is ['x', _, 'z'])
                {
                    return CssValueKeyword.Xyz;
                }

                return null;
            default:
                return null;
        }
    }

    private static CssValueKeyword? FindWithLength4(ReadOnlySpan<char> name)
    {
        switch (name[0])
        {
            case 'a':
                switch (name[1])
                {
                    case 'c':
                        if (name is [_, _, 'o', 's'])
                        {
                            return CssValueKeyword.Acos;
                        }

                        return null;
                    case 'q':
                        if (name is [_, _, 'u', 'a'])
                        {
                            return CssValueKeyword.Aqua;
                        }

                        return null;
                    case 's':
                        if (name is [_, _, 'i', 'n'])
                        {
                            return CssValueKeyword.Asin;
                        }

                        return null;
                    case 't':
                        switch (name[2])
                        {
                            case 'a':
                                if (name is [_, _, _, 'n'])
                                {
                                    return CssValueKeyword.Atan;
                                }

                                return null;
                            case 't':
                                if (name is [_, _, _, 'r'])
                                {
                                    return CssValueKeyword.Attr;
                                }

                                return null;
                            default:
                                return null;
                        }
                    case 'u':
                        if (name is [_, _, 't', 'o'])
                        {
                            return CssValueKeyword.Auto;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'b':
                switch (name[3])
                {
                    case 'd':
                        if (name is [_, 'o', 'l', _])
                        {
                            return CssValueKeyword.Bold;
                        }

                        return null;
                    case 'e':
                        switch (name[1])
                        {
                            case 'a':
                                if (name is [_, _, 's', _])
                                {
                                    return CssValueKeyword.Base;
                                }

                                return null;
                            case 'l':
                                if (name is [_, _, 'u', _])
                                {
                                    return CssValueKeyword.Blue;
                                }

                                return null;
                            default:
                                return null;
                        }
                    case 'h':
                        if (name is [_, 'o', 't', _])
                        {
                            return CssValueKeyword.Both;
                        }

                        return null;
                    case 'r':
                        if (name is [_, 'l', 'u', _])
                        {
                            return CssValueKeyword.Blur;
                        }

                        return null;
                    case 't':
                        if (name is [_, 'u', 't', _])
                        {
                            return CssValueKeyword.Butt;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'c':
                switch (name[1])
                {
                    case 'a':
                        if (name is [_, _, 'l', 'c'])
                        {
                            return CssValueKeyword.Calc;
                        }

                        return null;
                    case 'e':
                        if (name is [_, _, 'l', 'l'])
                        {
                            return CssValueKeyword.Cell;
                        }

                        return null;
                    case 'l':
                        if (name is [_, _, 'i', 'p'])
                        {
                            return CssValueKeyword.Clip;
                        }

                        return null;
                    case 'o':
                        if (name is [_, _, 'p', 'y'])
                        {
                            return CssValueKeyword.Copy;
                        }

                        return null;
                    case 'y':
                        if (name is [_, _, 'a', 'n'])
                        {
                            return CssValueKeyword.Cyan;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'd':
                switch (name[2])
                {
                    case 'a':
                        if (name is [_, 'r', _, 'g'])
                        {
                            return CssValueKeyword.Drag;
                        }

                        return null;
                    case 'o':
                        if (name is [_, 'r', _, 'p'])
                        {
                            return CssValueKeyword.Drop;
                        }

                        return null;
                    case 'r':
                        if (name is [_, 'a', _, 'k'])
                        {
                            return CssValueKeyword.Dark;
                        }

                        return null;
                    case 's':
                        if (name is [_, 'i', _, 'c'])
                        {
                            return CssValueKeyword.Disc;
                        }

                        return null;
                    case 'w':
                        if (name is [_, 'o', _, 'n'])
                        {
                            return CssValueKeyword.Down;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'e':
                switch (name[1])
                {
                    case 'a':
                        if (name is [_, _, 's', 'e'])
                        {
                            return CssValueKeyword.Ease;
                        }

                        return null;
                    case 'l':
                        if (name is [_, _, 's', 'e'])
                        {
                            return CssValueKeyword.Else;
                        }

                        return null;
                    case 'x':
                        if (name is [_, _, 'i', 't'])
                        {
                            return CssValueKeyword.Exit;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'f':
                switch (name[2])
                {
                    case 'a':
                        if (name is [_, 'l', _, 't'])
                        {
                            return CssValueKeyword.Flat;
                        }

                        return null;
                    case 'e':
                        if (name is [_, 'l', _, 'x'])
                        {
                            return CssValueKeyword.Flex;
                        }

                        return null;
                    case 'l':
                        if (name is [_, 'i', _, 'l'])
                        {
                            return CssValueKeyword.Fill;
                        }

                        return null;
                    case 'n':
                        if (name is [_, 'i', _, 'e'])
                        {
                            return CssValueKeyword.Fine;
                        }

                        return null;
                    case 'o':
                        switch (name[1])
                        {
                            case 'l':
                                if (name is [_, _, _, 'w'])
                                {
                                    return CssValueKeyword.Flow;
                                }

                                return null;
                            case 'r':
                                if (name is [_, _, _, 'm'])
                                {
                                    return CssValueKeyword.From;
                                }

                                return null;
                            default:
                                return null;
                        }
                    case 's':
                        if (name is [_, 'a', _, 't'])
                        {
                            return CssValueKeyword.Fast;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'g':
                switch (name[2])
                {
                    case 'a':
                        switch (name[3])
                        {
                            case 'b':
                                if (name is [_, 'r', _, _])
                                {
                                    return CssValueKeyword.Grab;
                                }

                                return null;
                            case 'y':
                                if (name is [_, 'r', _, _])
                                {
                                    return CssValueKeyword.Gray;
                                }

                                return null;
                            default:
                                return null;
                        }
                    case 'e':
                        if (name is [_, 'r', _, 'y'])
                        {
                            return CssValueKeyword.Grey;
                        }

                        return null;
                    case 'i':
                        if (name is [_, 'r', _, 'd'])
                        {
                            return CssValueKeyword.Grid;
                        }

                        return null;
                    case 'l':
                        if (name is [_, 'o', _, 'd'])
                        {
                            return CssValueKeyword.Gold;
                        }

                        return null;
                    case 'o':
                        if (name is [_, 'r', _, 'w'])
                        {
                            return CssValueKeyword.Grow;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'h':
                switch (name[3])
                {
                    case 'a':
                        if (name is [_, 's', 'l', _])
                        {
                            return CssValueKeyword.Hsla;
                        }

                        return null;
                    case 'd':
                        if (name is [_, 'a', 'n', _])
                        {
                            return CssValueKeyword.Hand;
                        }

                        return null;
                    case 'e':
                        if (name is [_, 'i', 'd', _])
                        {
                            return CssValueKeyword.Hide;
                        }

                        return null;
                    case 'h':
                        if (name is [_, 'i', 'g', _])
                        {
                            return CssValueKeyword.High;
                        }

                        return null;
                    case 'p':
                        if (name is [_, 'e', 'l', _])
                        {
                            return CssValueKeyword.Help;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'i':
                if (name is [_, 'c', 'o', 'n'])
                {
                    return CssValueKeyword.Icon;
                }

                return null;
            case 'l':
                switch (name[2])
                {
                    case 'f':
                        if (name is [_, 'e', _, 't'])
                        {
                            return CssValueKeyword.Left;
                        }

                        return null;
                    case 'm':
                        if (name is [_, 'i', _, 'e'])
                        {
                            return CssValueKeyword.Lime;
                        }

                        return null;
                    case 'n':
                        if (name is [_, 'i', _, 'e'])
                        {
                            return CssValueKeyword.Line;
                        }

                        return null;
                    case 's':
                        switch (name[1])
                        {
                            case 'a':
                                if (name is [_, _, _, 't'])
                                {
                                    return CssValueKeyword.Last;
                                }

                                return null;
                            case 'e':
                                if (name is [_, _, _, 's'])
                                {
                                    return CssValueKeyword.Less;
                                }

                                return null;
                            default:
                                return null;
                        }
                    default:
                        return null;
                }
            case 'm':
                switch (name[2])
                {
                    case 'n':
                        if (name is [_, 'e', _, 'u'])
                        {
                            return CssValueKeyword.Menu;
                        }

                        return null;
                    case 'r':
                        switch (name[1])
                        {
                            case 'a':
                                if (name is [_, _, _, 'k'])
                                {
                                    return CssValueKeyword.Mark;
                                }

                                return null;
                            case 'o':
                                if (name is [_, _, _, 'e'])
                                {
                                    return CssValueKeyword.More;
                                }

                                return null;
                            default:
                                return null;
                        }
                    case 't':
                        if (name is [_, 'a', _, 'h'])
                        {
                            return CssValueKeyword.Math;
                        }

                        return null;
                    case 'v':
                        if (name is [_, 'o', _, 'e'])
                        {
                            return CssValueKeyword.Move;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'n':
                switch (name[1])
                {
                    case 'a':
                        if (name is [_, _, 'v', 'y'])
                        {
                            return CssValueKeyword.Navy;
                        }

                        return null;
                    case 'o':
                        if (name is [_, _, 'n', 'e'])
                        {
                            return CssValueKeyword.None;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'o':
                switch (name[3])
                {
                    case 'e':
                        if (name is [_, 'n', 'c', _])
                        {
                            return CssValueKeyword.Once;
                        }

                        return null;
                    case 'n':
                        if (name is [_, 'p', 'e', _])
                        {
                            return CssValueKeyword.Open;
                        }

                        return null;
                    case 'r':
                        if (name is [_, 'v', 'e', _])
                        {
                            return CssValueKeyword.Over;
                        }

                        return null;
                    case 'y':
                        if (name is [_, 'n', 'l', _])
                        {
                            return CssValueKeyword.Only;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'p':
                switch (name[2])
                {
                    case 'a':
                        if (name is [_, 'l', _, 'y'])
                        {
                            return CssValueKeyword.Play;
                        }

                        return null;
                    case 'g':
                        if (name is [_, 'a', _, 'e'])
                        {
                            return CssValueKeyword.Page;
                        }

                        return null;
                    case 'i':
                        if (name is [_, 'a', _, 'r'])
                        {
                            return CssValueKeyword.Pair;
                        }

                        return null;
                    case 'n':
                        if (name is [_, 'i', _, 'k'])
                        {
                            return CssValueKeyword.Pink;
                        }

                        return null;
                    case 'r':
                        if (name is [_, 'e', _, 'u'])
                        {
                            return CssValueKeyword.Peru;
                        }

                        return null;
                    case 's':
                        if (name is [_, 'u', _, 'h'])
                        {
                            return CssValueKeyword.Push;
                        }

                        return null;
                    case 't':
                        if (name is [_, 'a', _, 'h'])
                        {
                            return CssValueKeyword.Path;
                        }

                        return null;
                    case 'u':
                        if (name is [_, 'l', _, 'm'])
                        {
                            return CssValueKeyword.Plum;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'r':
                switch (name[1])
                {
                    case 'e':
                        if (name is [_, _, 'c', 't'])
                        {
                            return CssValueKeyword.Rect;
                        }

                        return null;
                    case 'g':
                        if (name is [_, _, 'b', 'a'])
                        {
                            return CssValueKeyword.Rgba;
                        }

                        return null;
                    case 'o':
                        if (name is [_, _, 'o', 't'])
                        {
                            return CssValueKeyword.Root;
                        }

                        return null;
                    case 'u':
                        if (name is [_, _, 'b', 'y'])
                        {
                            return CssValueKeyword.Ruby;
                        }

                        return null;
                    default:
                        return null;
                }
            case 's':
                switch (name[1])
                {
                    case 'a':
                        if (name is [_, _, 'f', 'e'])
                        {
                            return CssValueKeyword.Safe;
                        }

                        return null;
                    case 'e':
                        if (name is [_, _, 'l', 'f'])
                        {
                            return CssValueKeyword.Self;
                        }

                        return null;
                    case 'h':
                        if (name is [_, _, 'o', 'w'])
                        {
                            return CssValueKeyword.Show;
                        }

                        return null;
                    case 'i':
                        switch (name[2])
                        {
                            case 'g':
                                if (name is [_, _, _, 'n'])
                                {
                                    return CssValueKeyword.Sign;
                                }

                                return null;
                            case 'z':
                                if (name is [_, _, _, 'e'])
                                {
                                    return CssValueKeyword.Size;
                                }

                                return null;
                            default:
                                return null;
                        }
                    case 'k':
                        if (name is [_, _, 'e', 'w'])
                        {
                            return CssValueKeyword.Skew;
                        }

                        return null;
                    case 'l':
                        if (name is [_, _, 'o', 'w'])
                        {
                            return CssValueKeyword.Slow;
                        }

                        return null;
                    case 'n':
                        if (name is [_, _, 'o', 'w'])
                        {
                            return CssValueKeyword.Snow;
                        }

                        return null;
                    case 'p':
                        if (name is [_, _, 'a', 'n'])
                        {
                            return CssValueKeyword.Span;
                        }

                        return null;
                    case 'q':
                        if (name is [_, _, 'r', 't'])
                        {
                            return CssValueKeyword.Sqrt;
                        }

                        return null;
                    case 'r':
                        if (name is [_, _, 'g', 'b'])
                        {
                            return CssValueKeyword.Srgb;
                        }

                        return null;
                    case 'w':
                        if (name is [_, _, 'a', 'p'])
                        {
                            return CssValueKeyword.Swap;
                        }

                        return null;
                    default:
                        return null;
                }
            case 't':
                switch (name[2])
                {
                    case 'a':
                        if (name is [_, 'e', _, 'l'])
                        {
                            return CssValueKeyword.Teal;
                        }

                        return null;
                    case 'b':
                        if (name is [_, 'a', _, 's'])
                        {
                            return CssValueKeyword.Tabs;
                        }

                        return null;
                    case 'c':
                        if (name is [_, 'e', _, 'h'])
                        {
                            return CssValueKeyword.Tech;
                        }

                        return null;
                    case 'i':
                        if (name is [_, 'h', _, 'n'])
                        {
                            return CssValueKeyword.Thin;
                        }

                        return null;
                    case 'p':
                        if (name is [_, 'y', _, 'e'])
                        {
                            return CssValueKeyword.Type;
                        }

                        return null;
                    case 'u':
                        if (name is [_, 'r', _, 'e'])
                        {
                            return CssValueKeyword.True;
                        }

                        return null;
                    case 'x':
                        if (name is [_, 'e', _, 't'])
                        {
                            return CssValueKeyword.Text;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'v':
                if (name is [_, 'i', 'e', 'w'])
                {
                    return CssValueKeyword.View;
                }

                return null;
            case 'w':
                switch (name[2])
                {
                    case 'a':
                        if (name is [_, 'r', _, 'p'])
                        {
                            return CssValueKeyword.Wrap;
                        }

                        return null;
                    case 'f':
                        if (name is [_, 'o', _, 'f'])
                        {
                            return CssValueKeyword.Woff;
                        }

                        return null;
                    case 'i':
                        if (name is [_, 'a', _, 't'])
                        {
                            return CssValueKeyword.Wait;
                        }

                        return null;
                    case 't':
                        if (name is [_, 'i', _, 'h'])
                        {
                            return CssValueKeyword.With;
                        }

                        return null;
                    case 'v':
                        if (name is [_, 'a', _, 'y'])
                        {
                            return CssValueKeyword.Wavy;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'x':
                if (name is [_, 'y', 'w', 'h'])
                {
                    return CssValueKeyword.Xywh;
                }

                return null;
            case 'z':
                if (name is [_, 'o', 'o', 'm'])
                {
                    return CssValueKeyword.Zoom;
                }

                return null;
            default:
                return null;
        }
    }

    private static CssValueKeyword? FindWithLength5(ReadOnlySpan<char> name)
    {
        switch (name[3])
        {
            case '-':
                switch (name[4])
                {
                    case 'x':
                        if (name is ['p', 'a', 'n', _, _])
                        {
                            return CssValueKeyword.PanX;
                        }

                        return null;
                    case 'y':
                        if (name is ['p', 'a', 'n', _, _])
                        {
                            return CssValueKeyword.PanY;
                        }

                        return null;
                    default:
                        return null;
                }
            case '0':
                if (name is ['j', 'i', 's', _, '4'])
                {
                    return CssValueKeyword.Jis04;
                }

                return null;
            case '7':
                if (name is ['j', 'i', 's', _, '8'])
                {
                    return CssValueKeyword.Jis78;
                }

                return null;
            case '8':
                if (name is ['j', 'i', 's', _, '3'])
                {
                    return CssValueKeyword.Jis83;
                }

                return null;
            case '9':
                if (name is ['j', 'i', 's', _, '0'])
                {
                    return CssValueKeyword.Jis90;
                }

                return null;
            case 'a':
                switch (name[0])
                {
                    case 'a':
                        if (name is [_, 'l', 'i', _, 's'])
                        {
                            return CssValueKeyword.Alias;
                        }

                        return null;
                    case 'c':
                        switch (name[1])
                        {
                            case 'l':
                                if (name is [_, _, 'e', _, 'r'])
                                {
                                    return CssValueKeyword.Clear;
                                }

                                return null;
                            case 'o':
                                if (name is [_, _, 'r', _, 'l'])
                                {
                                    return CssValueKeyword.Coral;
                                }

                                return null;
                            default:
                                return null;
                        }
                    case 'l':
                        switch (name[1])
                        {
                            case 'e':
                                if (name is [_, _, 'g', _, 'l'])
                                {
                                    return CssValueKeyword.Legal;
                                }

                                return null;
                            case 'o':
                                if (name is [_, _, 'c', _, 'l'])
                                {
                                    return CssValueKeyword.Local;
                                }

                                return null;
                            default:
                                return null;
                        }
                    case 'o':
                        if (name is [_, 'k', 'l', _, 'b'])
                        {
                            return CssValueKeyword.Oklab;
                        }

                        return null;
                    case 'p':
                        if (name is [_, 'a', 'r', _, 'm'])
                        {
                            return CssValueKeyword.Param;
                        }

                        return null;
                    case 'w':
                        if (name is [_, 'h', 'e', _, 't'])
                        {
                            return CssValueKeyword.Wheat;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'c':
                switch (name[0])
                {
                    case 'b':
                        switch (name[2])
                        {
                            case 'a':
                                if (name is [_, 'l', _, _, 'k'])
                                {
                                    return CssValueKeyword.Black;
                                }

                                return null;
                            case 'o':
                                if (name is [_, 'l', _, _, 'k'])
                                {
                                    return CssValueKeyword.Block;
                                }

                                return null;
                            default:
                                return null;
                        }
                    case 'e':
                        if (name is [_, 'x', 'a', _, 't'])
                        {
                            return CssValueKeyword.Exact;
                        }

                        return null;
                    case 'n':
                        if (name is [_, 'o', 't', _, 'h'])
                        {
                            return CssValueKeyword.Notch;
                        }

                        return null;
                    case 'o':
                        if (name is [_, 'k', 'l', _, 'h'])
                        {
                            return CssValueKeyword.Oklch;
                        }

                        return null;
                    case 's':
                        switch (name[1])
                        {
                            case 'l':
                                if (name is [_, _, 'i', _, 'e'])
                                {
                                    return CssValueKeyword.Slice;
                                }

                                return null;
                            case 'p':
                                if (name is [_, _, 'a', _, 'e'])
                                {
                                    return CssValueKeyword.Space;
                                }

                                return null;
                            default:
                                return null;
                        }
                    case 't':
                        if (name is [_, 'h', 'i', _, 'k'])
                        {
                            return CssValueKeyword.Thick;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'd':
                if (name is ['w', 'o', 'r', _, 's'])
                {
                    return CssValueKeyword.Words;
                }

                return null;
            case 'e':
                switch (name[0])
                {
                    case 'a':
                        if (name is [_, 'f', 't', _, 'r'])
                        {
                            return CssValueKeyword.After;
                        }

                        return null;
                    case 'b':
                        if (name is [_, 'e', 'v', _, 'l'])
                        {
                            return CssValueKeyword.Bevel;
                        }

                        return null;
                    case 'c':
                        if (name is [_, 'o', 'v', _, 'r'])
                        {
                            return CssValueKeyword.Cover;
                        }

                        return null;
                    case 'e':
                        if (name is [_, 'm', 'b', _, 'd'])
                        {
                            return CssValueKeyword.Embed;
                        }

                        return null;
                    case 'f':
                        if (name is [_, 'i', 'x', _, 'd'])
                        {
                            return CssValueKeyword.Fixed;
                        }

                        return null;
                    case 'g':
                        if (name is [_, 'r', 'e', _, 'n'])
                        {
                            return CssValueKeyword.Green;
                        }

                        return null;
                    case 'h':
                        if (name is [_, 'o', 'v', _, 'r'])
                        {
                            return CssValueKeyword.Hover;
                        }

                        return null;
                    case 'i':
                        if (name is [_, 'n', 's', _, 't'])
                        {
                            return CssValueKeyword.Inset;
                        }

                        return null;
                    case 'l':
                        switch (name[1])
                        {
                            case 'a':
                                if (name is [_, _, 'y', _, 'r'])
                                {
                                    return CssValueKeyword.Layer;
                                }

                                return null;
                            case 'i':
                                if (name is [_, _, 'n', _, 'n'])
                                {
                                    return CssValueKeyword.Linen;
                                }

                                return null;
                            default:
                                return null;
                        }
                    case 'm':
                        switch (name[1])
                        {
                            case 'e':
                                if (name is [_, _, 't', _, 'r'])
                                {
                                    return CssValueKeyword.Meter;
                                }

                                return null;
                            case 'i':
                                switch (name[2])
                                {
                                    case 't':
                                        if (name is [_, _, _, _, 'r'])
                                        {
                                            return CssValueKeyword.Miter;
                                        }

                                        return null;
                                    case 'x':
                                        if (name is [_, _, _, _, 'd'])
                                        {
                                            return CssValueKeyword.Mixed;
                                        }

                                        return null;
                                    default:
                                        return null;
                                }
                            default:
                                return null;
                        }
                    case 'p':
                        if (name is [_, 'a', 'g', _, 'd'])
                        {
                            return CssValueKeyword.Paged;
                        }

                        return null;
                    case 'r':
                        if (name is [_, 'e', 's', _, 't'])
                        {
                            return CssValueKeyword.Reset;
                        }

                        return null;
                    case 's':
                        switch (name[1])
                        {
                            case 'i':
                                if (name is [_, _, 'd', _, 's'])
                                {
                                    return CssValueKeyword.Sides;
                                }

                                return null;
                            case 'u':
                                if (name is [_, _, 'p', _, 'r'])
                                {
                                    return CssValueKeyword.Super;
                                }

                                return null;
                            default:
                                return null;
                        }
                    case 'u':
                        switch (name[2])
                        {
                            case 'd':
                                if (name is [_, 'n', _, _, 'r'])
                                {
                                    return CssValueKeyword.Under;
                                }

                                return null;
                            case 's':
                                if (name is [_, 'n', _, _, 't'])
                                {
                                    return CssValueKeyword.Unset;
                                }

                                return null;
                            default:
                                return null;
                        }
                    default:
                        return null;
                }
            case 'f':
                if (name is ['w', 'o', 'f', _, '2'])
                {
                    return CssValueKeyword.Woff2;
                }

                return null;
            case 'g':
                switch (name[0])
                {
                    case 'b':
                        if (name is [_, 'e', 'i', _, 'e'])
                        {
                            return CssValueKeyword.Beige;
                        }

                        return null;
                    case 'i':
                        if (name is [_, 'm', 'a', _, 'e'])
                        {
                            return CssValueKeyword.Image;
                        }

                        return null;
                    case 'l':
                        if (name is [_, 'a', 'r', _, 'e'])
                        {
                            return CssValueKeyword.Large;
                        }

                        return null;
                    case 'r':
                        if (name is [_, 'i', 'd', _, 'e'])
                        {
                            return CssValueKeyword.Ridge;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'h':
                switch (name[0])
                {
                    case 'a':
                        if (name is [_, 'l', 'p', _, 'a'])
                        {
                            return CssValueKeyword.Alpha;
                        }

                        return null;
                    case 'l':
                        if (name is [_, 'i', 'g', _, 't'])
                        {
                            return CssValueKeyword.Light;
                        }

                        return null;
                    case 'r':
                        if (name is [_, 'i', 'g', _, 't'])
                        {
                            return CssValueKeyword.Right;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'i':
                switch (name[2])
                {
                    case 'a':
                        if (name is ['c', 'h', _, _, 'n'])
                        {
                            return CssValueKeyword.Chain;
                        }

                        return null;
                    case 'd':
                        switch (name[0])
                        {
                            case 'm':
                                if (name is [_, 'e', _, _, 'a'])
                                {
                                    return CssValueKeyword.Media;
                                }

                                return null;
                            case 'r':
                                if (name is [_, 'a', _, _, 'o'])
                                {
                                    return CssValueKeyword.Radio;
                                }

                                return null;
                            default:
                                return null;
                        }
                    case 'l':
                        if (name is ['s', 'o', _, _, 'd'])
                        {
                            return CssValueKeyword.Solid;
                        }

                        return null;
                    case 'o':
                        if (name is ['a', 'v', _, _, 'd'])
                        {
                            return CssValueKeyword.Avoid;
                        }

                        return null;
                    case 'p':
                        if (name is ['s', 'e', _, _, 'a'])
                        {
                            return CssValueKeyword.Sepia;
                        }

                        return null;
                    case 'r':
                        if (name is ['s', 'e', _, _, 'f'])
                        {
                            return CssValueKeyword.Serif;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'j':
                if (name is ['e', 'm', 'o', _, 'i'])
                {
                    return CssValueKeyword.Emoji;
                }

                return null;
            case 'k':
                switch (name[0])
                {
                    case 'k':
                        if (name is [_, 'h', 'a', _, 'i'])
                        {
                            return CssValueKeyword.Khaki;
                        }

                        return null;
                    case 'l':
                        if (name is [_, 'i', 'n', _, 's'])
                        {
                            return CssValueKeyword.Links;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'l':
                switch (name[1])
                {
                    case 'a':
                        if (name is ['t', _, 'b', _, 'e'])
                        {
                            return CssValueKeyword.Table;
                        }

                        return null;
                    case 'c':
                        if (name is ['s', _, 'a', _, 'e'])
                        {
                            return CssValueKeyword.Scale;
                        }

                        return null;
                    case 'i':
                        if (name is ['f', _, 'e', _, 'd'])
                        {
                            return CssValueKeyword.Field;
                        }

                        return null;
                    case 'm':
                        if (name is ['s', _, 'a', _, 'l'])
                        {
                            return CssValueKeyword.Small;
                        }

                        return null;
                    case 't':
                        if (name is ['s', _, 'y', _, 'e'])
                        {
                            return CssValueKeyword.Style;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'm':
                if (name is ['c', 'l', 'a', _, 'p'])
                {
                    return CssValueKeyword.Clamp;
                }

                return null;
            case 'n':
                switch (name[0])
                {
                    case 'a':
                        if (name is [_, 't', 'a', _, '2'])
                        {
                            return CssValueKeyword.Atan2;
                        }

                        return null;
                    case 'b':
                        if (name is [_, 'l', 'i', _, 'k'])
                        {
                            return CssValueKeyword.Blink;
                        }

                        return null;
                    case 'c':
                        if (name is [_, 'l', 'o', _, 'e'])
                        {
                            return CssValueKeyword.Clone;
                        }

                        return null;
                    case 'h':
                        if (name is [_, 'l', 'i', _, 'e'])
                        {
                            return CssValueKeyword.Hline;
                        }

                        return null;
                    case 'i':
                        if (name is [_, 'd', 'e', _, 't'])
                        {
                            return CssValueKeyword.Ident;
                        }

                        return null;
                    case 'p':
                        if (name is [_, 'a', 'i', _, 't'])
                        {
                            return CssValueKeyword.Paint;
                        }

                        return null;
                    case 'r':
                        if (name is [_, 'o', 'u', _, 'd'])
                        {
                            return CssValueKeyword.Round;
                        }

                        return null;
                    case 'v':
                        if (name is [_, 'l', 'i', _, 'e'])
                        {
                            return CssValueKeyword.Vline;
                        }

                        return null;
                    case 'x':
                        if (name is [_, '-', 'e', _, 'd'])
                        {
                            return CssValueKeyword.XEnd;
                        }

                        return null;
                    case 'y':
                        if (name is [_, '-', 'e', _, 'd'])
                        {
                            return CssValueKeyword.YEnd;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'o':
                switch (name[0])
                {
                    case 'b':
                        if (name is [_, 'e', 'l', _, 'w'])
                        {
                            return CssValueKeyword.Below;
                        }

                        return null;
                    case 'c':
                        if (name is [_, 'o', 'l', _, 'r'])
                        {
                            return CssValueKeyword.Color;
                        }

                        return null;
                    case 'h':
                        if (name is [_, 'y', 'p', _, 't'])
                        {
                            return CssValueKeyword.Hypot;
                        }

                        return null;
                    case 's':
                        if (name is [_, 'c', 'o', _, 'p'])
                        {
                            return CssValueKeyword.Scoop;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'p':
                switch (name[1])
                {
                    case 'c':
                        if (name is ['s', _, 'o', _, 'e'])
                        {
                            return CssValueKeyword.Scope;
                        }

                        return null;
                    case 'h':
                        if (name is ['s', _, 'a', _, 'e'])
                        {
                            return CssValueKeyword.Shape;
                        }

                        return null;
                    case 't':
                        if (name is ['s', _, 'e', _, 's'])
                        {
                            return CssValueKeyword.Steps;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'r':
                switch (name[2])
                {
                    case '-':
                        if (name is ['t', 'b', _, _, 'l'])
                        {
                            return CssValueKeyword.TbRl;
                        }

                        return null;
                    case 'a':
                        switch (name[0])
                        {
                            case 'a':
                                if (name is [_, 'v', _, _, '2'])
                                {
                                    return CssValueKeyword.Avar2;
                                }

                                return null;
                            case 's':
                                if (name is [_, 't', _, _, 't'])
                                {
                                    return CssValueKeyword.Start;
                                }

                                return null;
                            default:
                                return null;
                        }
                    case 'e':
                        if (name is ['i', 'n', _, _, 't'])
                        {
                            return CssValueKeyword.Inert;
                        }

                        return null;
                    case 'o':
                        if (name is ['i', 'v', _, _, 'y'])
                        {
                            return CssValueKeyword.Ivory;
                        }

                        return null;
                    case 't':
                        if (name is ['e', 'n', _, _, 'y'])
                        {
                            return CssValueKeyword.Entry;
                        }

                        return null;
                    case 'u':
                        if (name is ['a', 'z', _, _, 'e'])
                        {
                            return CssValueKeyword.Azure;
                        }

                        return null;
                    default:
                        return null;
                }
            case 's':
                switch (name[0])
                {
                    case 'c':
                        if (name is [_, 'l', 'o', _, 'e'])
                        {
                            return CssValueKeyword.Close;
                        }

                        return null;
                    case 'd':
                        if (name is [_, 'e', 'n', _, 'e'])
                        {
                            return CssValueKeyword.Dense;
                        }

                        return null;
                    case 'f':
                        switch (name[1])
                        {
                            case 'a':
                                if (name is [_, _, 'l', _, 'e'])
                                {
                                    return CssValueKeyword.False;
                                }

                                return null;
                            case 'i':
                                if (name is [_, _, 'r', _, 't'])
                                {
                                    return CssValueKeyword.First;
                                }

                                return null;
                            default:
                                return null;
                        }
                    case 'l':
                        if (name is [_, 'o', 'o', _, 'e'])
                        {
                            return CssValueKeyword.Loose;
                        }

                        return null;
                    case 'p':
                        if (name is [_, 'a', 'u', _, 'e'])
                        {
                            return CssValueKeyword.Pause;
                        }

                        return null;
                    case 'r':
                        if (name is [_, 'a', 'i', _, 'e'])
                        {
                            return CssValueKeyword.Raise;
                        }

                        return null;
                    case 's':
                        if (name is [_, 'w', 'a', _, 'h'])
                        {
                            return CssValueKeyword.Swash;
                        }

                        return null;
                    case 'v':
                        if (name is [_, 'e', 'r', _, 'o'])
                        {
                            return CssValueKeyword.Verso;
                        }

                        return null;
                    default:
                        return null;
                }
            case 't':
                switch (name[1])
                {
                    case 'e':
                        if (name is ['r', _, 'c', _, 'o'])
                        {
                            return CssValueKeyword.Recto;
                        }

                        return null;
                    case 'h':
                        if (name is ['w', _, 'i', _, 'e'])
                        {
                            return CssValueKeyword.White;
                        }

                        return null;
                    case 'i':
                        if (name is ['w', _, 'd', _, 'h'])
                        {
                            return CssValueKeyword.Width;
                        }

                        return null;
                    case 'l':
                        if (name is ['r', _, '-', _, 'b'])
                        {
                            return CssValueKeyword.RlTb;
                        }

                        return null;
                    case 'r':
                        if (name is ['l', _, '-', _, 'b'])
                        {
                            return CssValueKeyword.LrTb;
                        }

                        return null;
                    case 't':
                        if (name is ['s', _, 'a', _, 'e'])
                        {
                            return CssValueKeyword.State;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'v':
                switch (name[0])
                {
                    case 'a':
                        if (name is [_, 'b', 'o', _, 'e'])
                        {
                            return CssValueKeyword.Above;
                        }

                        return null;
                    case 'c':
                        if (name is [_, 'u', 'r', _, 'e'])
                        {
                            return CssValueKeyword.Curve;
                        }

                        return null;
                    case 'o':
                        if (name is [_, 'l', 'i', _, 'e'])
                        {
                            return CssValueKeyword.Olive;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'w':
                switch (name[4])
                {
                    case 'n':
                        if (name is ['b', 'r', 'o', _, _])
                        {
                            return CssValueKeyword.Brown;
                        }

                        return null;
                    case 'x':
                        if (name is ['s', 'k', 'e', _, _])
                        {
                            return CssValueKeyword.SkewX;
                        }

                        return null;
                    case 'y':
                        if (name is ['s', 'k', 'e', _, _])
                        {
                            return CssValueKeyword.SkewY;
                        }

                        return null;
                    default:
                        return null;
                }
            default:
                return null;
        }
    }

    private static CssValueKeyword? FindWithLength6(ReadOnlySpan<char> name)
    {
        switch (name[4])
        {
            case '-':
                switch (name[5])
                {
                    case 'x':
                        if (name is ['f', 'l', 'i', 'p', _, _])
                        {
                            return CssValueKeyword.FlipX;
                        }

                        return null;
                    case 'y':
                        if (name is ['f', 'l', 'i', 'p', _, _])
                        {
                            return CssValueKeyword.FlipY;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'a':
                switch (name[0])
                {
                    case 'c':
                        if (name is [_, 'a', 'n', 'v', _, 's'])
                        {
                            return CssValueKeyword.Canvas;
                        }

                        return null;
                    case 'f':
                        if (name is [_, 'o', 'r', 'm', _, 't'])
                        {
                            return CssValueKeyword.Format;
                        }

                        return null;
                    case 'l':
                        if (name is [_, 'i', 'n', 'e', _, 'r'])
                        {
                            return CssValueKeyword.Linear;
                        }

                        return null;
                    case 'm':
                        switch (name[1])
                        {
                            case 'a':
                                if (name is [_, _, 'n', 'u', _, 'l'])
                                {
                                    return CssValueKeyword.Manual;
                                }

                                return null;
                            case 'i':
                                if (name is [_, _, 'n', 'm', _, 'x'])
                                {
                                    return CssValueKeyword.Minmax;
                                }

                                return null;
                            default:
                                return null;
                        }
                    case 'n':
                        switch (name[2])
                        {
                            case 'r':
                                if (name is [_, 'o', _, 'm', _, 'l'])
                                {
                                    return CssValueKeyword.Normal;
                                }

                                return null;
                            case 'w':
                                if (name is [_, 'o', _, 'r', _, 'p'])
                                {
                                    return CssValueKeyword.Nowrap;
                                }

                                return null;
                            default:
                                return null;
                        }
                    case 'r':
                        switch (name[3])
                        {
                            case 'e':
                                if (name is [_, 'e', 'p', _, _, 't'])
                                {
                                    return CssValueKeyword.Repeat;
                                }

                                return null;
                            case 'i':
                                if (name is [_, 'a', 'd', _, _, 'l'])
                                {
                                    return CssValueKeyword.Radial;
                                }

                                return null;
                            case 'l':
                                if (name is [_, 'e', 'p', _, _, 'y'])
                                {
                                    return CssValueKeyword.Replay;
                                }

                                return null;
                            default:
                                return null;
                        }
                    case 'v':
                        if (name is [_, 'i', 's', 'u', _, 'l'])
                        {
                            return CssValueKeyword.Visual;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'b':
                switch (name[5])
                {
                    case '4':
                        if (name is ['j', 'i', 's', '-', _, _])
                        {
                            return CssValueKeyword.JisB4;
                        }

                        return null;
                    case '5':
                        if (name is ['j', 'i', 's', '-', _, _])
                        {
                            return CssValueKeyword.JisB5;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'c':
                switch (name[0])
                {
                    case 'l':
                        if (name is [_, 'e', 'g', 'a', _, 'y'])
                        {
                            return CssValueKeyword.Legacy;
                        }

                        return null;
                    case 'r':
                        if (name is [_, 'e', 'd', 'u', _, 'e'])
                        {
                            return CssValueKeyword.Reduce;
                        }

                        return null;
                    case 's':
                        if (name is [_, 't', 'r', 'i', _, 't'])
                        {
                            return CssValueKeyword.Strict;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'd':
                if (name is ['i', 'n', 's', 'i', _, 'e'])
                {
                    return CssValueKeyword.Inside;
                }

                return null;
            case 'e':
                switch (name[3])
                {
                    case 'b':
                        if (name is ['t', 'a', 'b', _, _, 'd'])
                        {
                            return CssValueKeyword.Tabbed;
                        }

                        return null;
                    case 'c':
                        if (name is ['s', 'p', 'a', _, _, 's'])
                        {
                            return CssValueKeyword.Spaces;
                        }

                        return null;
                    case 'd':
                        switch (name[0])
                        {
                            case 'b':
                                switch (name[2])
                                {
                                    case 'l':
                                        if (name is [_, 'o', _, _, _, 'r'])
                                        {
                                            return CssValueKeyword.Bolder;
                                        }

                                        return null;
                                    case 'r':
                                        if (name is [_, 'o', _, _, _, 'r'])
                                        {
                                            return CssValueKeyword.Border;
                                        }

                                        return null;
                                    default:
                                        return null;
                                }
                            case 'f':
                                if (name is [_, 'o', 'l', _, _, 'd'])
                                {
                                    return CssValueKeyword.Folded;
                                }

                                return null;
                            case 'h':
                                if (name is [_, 'i', 'd', _, _, 'n'])
                                {
                                    return CssValueKeyword.Hidden;
                                }

                                return null;
                            default:
                                return null;
                        }
                    case 'e':
                        if (name is ['s', 'c', 'r', _, _, 'n'])
                        {
                            return CssValueKeyword.Screen;
                        }

                        return null;
                    case 'g':
                        switch (name[1])
                        {
                            case 'a':
                                if (name is ['l', _, 'r', _, _, 'r'])
                                {
                                    return CssValueKeyword.Larger;
                                }

                                return null;
                            case 'e':
                                if (name is ['l', _, 'd', _, _, 'r'])
                                {
                                    return CssValueKeyword.Ledger;
                                }

                                return null;
                            case 'o':
                                if (name is ['l', _, 'n', _, _, 'r'])
                                {
                                    return CssValueKeyword.Longer;
                                }

                                return null;
                            default:
                                return null;
                        }
                    case 'h':
                        if (name is ['d', 'a', 's', _, _, 'd'])
                        {
                            return CssValueKeyword.Dashed;
                        }

                        return null;
                    case 'k':
                        if (name is ['d', 'a', 'r', _, _, 'n'])
                        {
                            return CssValueKeyword.Darken;
                        }

                        return null;
                    case 'l':
                        switch (name[5])
                        {
                            case 'd':
                                if (name is ['f', 'i', 'l', _, _, _])
                                {
                                    return CssValueKeyword.Filled;
                                }

                                return null;
                            case 't':
                                if (name is ['v', 'i', 'o', _, _, _])
                                {
                                    return CssValueKeyword.Violet;
                                }

                                return null;
                            case 'x':
                                if (name is ['s', 'c', 'a', _, _, _])
                                {
                                    return CssValueKeyword.ScaleX;
                                }

                                return null;
                            case 'y':
                                if (name is ['s', 'c', 'a', _, _, _])
                                {
                                    return CssValueKeyword.ScaleY;
                                }

                                return null;
                            case 'z':
                                if (name is ['s', 'c', 'a', _, _, _])
                                {
                                    return CssValueKeyword.ScaleZ;
                                }

                                return null;
                            default:
                                return null;
                        }
                    case 'm':
                        if (name is ['f', 'r', 'a', _, _, 's'])
                        {
                            return CssValueKeyword.Frames;
                        }

                        return null;
                    case 's':
                        switch (name[0])
                        {
                            case 'o':
                                if (name is [_, 'u', 't', _, _, 't'])
                                {
                                    return CssValueKeyword.Outset;
                                }

                                return null;
                            case 'p':
                                if (name is [_, 'a', 'u', _, _, 'd'])
                                {
                                    return CssValueKeyword.Paused;
                                }

                                return null;
                            default:
                                return null;
                        }
                    case 't':
                        switch (name[0])
                        {
                            case 'c':
                                if (name is [_, 'e', 'n', _, _, 'r'])
                                {
                                    return CssValueKeyword.Center;
                                }

                                return null;
                            case 'd':
                                if (name is [_, 'o', 't', _, _, 'd'])
                                {
                                    return CssValueKeyword.Dotted;
                                }

                                return null;
                            case 'l':
                                if (name is [_, 'e', 't', _, _, 'r'])
                                {
                                    return CssValueKeyword.Letter;
                                }

                                return null;
                            default:
                                return null;
                        }
                    case 'v':
                        if (name is ['s', 'i', 'l', _, _, 'r'])
                        {
                            return CssValueKeyword.Silver;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'f':
                if (name is ['u', 'n', 's', 'a', _, 'e'])
                {
                    return CssValueKeyword.Unsafe;
                }

                return null;
            case 'g':
                switch (name[0])
                {
                    case 'i':
                        if (name is [_, 'n', 'd', 'i', _, 'o'])
                        {
                            return CssValueKeyword.Indigo;
                        }

                        return null;
                    case 'o':
                        if (name is [_, 'r', 'a', 'n', _, 'e'])
                        {
                            return CssValueKeyword.Orange;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'h':
                switch (name[0])
                {
                    case 'h':
                        if (name is [_, 'e', 'i', 'g', _, 't'])
                        {
                            return CssValueKeyword.Height;
                        }

                        return null;
                    case 'w':
                        if (name is [_, 'e', 'i', 'g', _, 't'])
                        {
                            return CssValueKeyword.Weight;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'i':
                switch (name[0])
                {
                    case 'c':
                        if (name is [_, 'y', 'c', 'l', _, 'c'])
                        {
                            return CssValueKeyword.Cyclic;
                        }

                        return null;
                    case 'i':
                        if (name is [_, 't', 'a', 'l', _, 'c'])
                        {
                            return CssValueKeyword.Italic;
                        }

                        return null;
                    case 'm':
                        if (name is [_, 'a', 't', 'r', _, 'x'])
                        {
                            return CssValueKeyword.Matrix;
                        }

                        return null;
                    case 'o':
                        switch (name[2])
                        {
                            case 'c':
                                if (name is [_, 'r', _, 'h', _, 'd'])
                                {
                                    return CssValueKeyword.Orchid;
                                }

                                return null;
                            case 'i':
                                if (name is [_, 'r', _, 'g', _, 'n'])
                                {
                                    return CssValueKeyword.Origin;
                                }

                                return null;
                            default:
                                return null;
                        }
                    case 's':
                        if (name is [_, 't', 'a', 't', _, 'c'])
                        {
                            return CssValueKeyword.Static;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'k':
                switch (name[2])
                {
                    case 'i':
                        if (name is ['s', 't', _, 'c', _, 'y'])
                        {
                            return CssValueKeyword.Sticky;
                        }

                        return null;
                    case 'r':
                        if (name is ['s', 't', _, 'o', _, 'e'])
                        {
                            return CssValueKeyword.Stroke;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'l':
                switch (name[0])
                {
                    case 'c':
                        if (name is [_, 'i', 'r', 'c', _, 'e'])
                        {
                            return CssValueKeyword.Circle;
                        }

                        return null;
                    case 'd':
                        if (name is [_, 'o', 'u', 'b', _, 'e'])
                        {
                            return CssValueKeyword.Double;
                        }

                        return null;
                    case 'm':
                        if (name is [_, 'i', 'd', 'd', _, 'e'])
                        {
                            return CssValueKeyword.Middle;
                        }

                        return null;
                    case 'p':
                        if (name is [_, 'u', 'r', 'p', _, 'e'])
                        {
                            return CssValueKeyword.Purple;
                        }

                        return null;
                    case 's':
                        switch (name[1])
                        {
                            case 'c':
                                if (name is [_, _, 'r', 'o', _, 'l'])
                                {
                                    return CssValueKeyword.Scroll;
                                }

                                return null;
                            case 't':
                                if (name is [_, _, 'a', 'b', _, 'e'])
                                {
                                    return CssValueKeyword.Stable;
                                }

                                return null;
                            default:
                                return null;
                        }
                    default:
                        return null;
                }
            case 'm':
                switch (name[0])
                {
                    case 'c':
                        if (name is [_, 'o', 'l', 'u', _, 'n'])
                        {
                            return CssValueKeyword.Column;
                        }

                        return null;
                    case 's':
                        if (name is [_, 'e', 's', 'a', _, 'e'])
                        {
                            return CssValueKeyword.Sesame;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'n':
                switch (name[1])
                {
                    case 'h':
                        if (name is ['s', _, 'r', 'i', _, 'k'])
                        {
                            return CssValueKeyword.Shrink;
                        }

                        return null;
                    case 'i':
                        if (name is ['s', _, 'e', 'n', _, 'a'])
                        {
                            return CssValueKeyword.Sienna;
                        }

                        return null;
                    case 'n':
                        if (name is ['i', _, 'l', 'i', _, 'e'])
                        {
                            return CssValueKeyword.Inline;
                        }

                        return null;
                    case 'r':
                        if (name is ['a', _, 'o', 'u', _, 'd'])
                        {
                            return CssValueKeyword.Around;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'o':
                switch (name[0])
                {
                    case 'a':
                        if (name is [_, 'n', 'c', 'h', _, 'r'])
                        {
                            return CssValueKeyword.Anchor;
                        }

                        return null;
                    case 'b':
                        switch (name[1])
                        {
                            case 'o':
                                if (name is [_, _, 't', 't', _, 'm'])
                                {
                                    return CssValueKeyword.Bottom;
                                }

                                return null;
                            case 'u':
                                if (name is [_, _, 't', 't', _, 'n'])
                                {
                                    return CssValueKeyword.Button;
                                }

                                return null;
                            default:
                                return null;
                        }
                    case 'c':
                        if (name is [_, 'u', 's', 't', _, 'm'])
                        {
                            return CssValueKeyword.Custom;
                        }

                        return null;
                    case 'm':
                        if (name is [_, 'a', 'r', 'o', _, 'n'])
                        {
                            return CssValueKeyword.Maroon;
                        }

                        return null;
                    case 'r':
                        if (name is [_, 'a', 'n', 'd', _, 'm'])
                        {
                            return CssValueKeyword.Random;
                        }

                        return null;
                    case 's':
                        if (name is [_, 'a', 'l', 'm', _, 'n'])
                        {
                            return CssValueKeyword.Salmon;
                        }

                        return null;
                    case 'w':
                        if (name is [_, 'i', 'n', 'd', _, 'w'])
                        {
                            return CssValueKeyword.Window;
                        }

                        return null;
                    case 'y':
                        if (name is [_, 'e', 'l', 'l', _, 'w'])
                        {
                            return CssValueKeyword.Yellow;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'p':
                if (name is ['a', 'b', 'r', 'u', _, 't'])
                {
                    return CssValueKeyword.Abrupt;
                }

                return null;
            case 'r':
                switch (name[0])
                {
                    case 'b':
                        if (name is [_, 'e', 'f', 'o', _, 'e'])
                        {
                            return CssValueKeyword.Before;
                        }

                        return null;
                    case 'i':
                        if (name is [_, 'n', 'v', 'e', _, 't'])
                        {
                            return CssValueKeyword.Invert;
                        }

                        return null;
                    case 'r':
                        if (name is [_, 'e', 'v', 'e', _, 't'])
                        {
                            return CssValueKeyword.Revert;
                        }

                        return null;
                    case 's':
                        if (name is [_, 'q', 'u', 'a', _, 'e'])
                        {
                            return CssValueKeyword.Square;
                        }

                        return null;
                    default:
                        return null;
                }
            case 's':
                if (name is ['c', 'o', 'a', 'r', _, 'e'])
                {
                    return CssValueKeyword.Coarse;
                }

                return null;
            case 't':
                switch (name[0])
                {
                    case 'd':
                        if (name is [_, 'i', 'g', 'i', _, 's'])
                        {
                            return CssValueKeyword.Digits;
                        }

                        return null;
                    case 'p':
                        if (name is [_, 'r', 'e', 't', _, 'y'])
                        {
                            return CssValueKeyword.Pretty;
                        }

                        return null;
                    case 'r':
                        if (name is [_, 'o', 't', 'a', _, 'e'])
                        {
                            return CssValueKeyword.Rotate;
                        }

                        return null;
                    case 's':
                        if (name is [_, 'm', 'o', 'o', _, 'h'])
                        {
                            return CssValueKeyword.Smooth;
                        }

                        return null;
                    case 't':
                        if (name is [_, 'o', 'm', 'a', _, 'o'])
                        {
                            return CssValueKeyword.Tomato;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'u':
                switch (name[0])
                {
                    case 'b':
                        if (name is [_, 'i', 's', 'q', _, 'e'])
                        {
                            return CssValueKeyword.Bisque;
                        }

                        return null;
                    case 'l':
                        if (name is [_, 'a', 'y', 'o', _, 't'])
                        {
                            return CssValueKeyword.Layout;
                        }

                        return null;
                    case 'm':
                        if (name is [_, 'e', 'd', 'i', _, 'm'])
                        {
                            return CssValueKeyword.Medium;
                        }

                        return null;
                    case 'p':
                        if (name is [_, 'a', 'n', '-', _, 'p'])
                        {
                            return CssValueKeyword.PanUp;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'v':
                switch (name[0])
                {
                    case 'a':
                        if (name is [_, 'c', 't', 'i', _, 'e'])
                        {
                            return CssValueKeyword.Active;
                        }

                        return null;
                    case 'g':
                        if (name is [_, 'r', 'o', 'o', _, 'e'])
                        {
                            return CssValueKeyword.Groove;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'y':
                if (name is ['a', 'l', 'w', 'a', _, 's'])
                {
                    return CssValueKeyword.Always;
                }

                return null;
            default:
                return null;
        }
    }

    private static CssValueKeyword? FindWithLength7(ReadOnlySpan<char> name)
    {
        switch (name[2])
        {
            case '-':
                switch (name[5])
                {
                    case 'a':
                        if (name is ['n', 'o', _, 'd', 'r', _, 'g'])
                        {
                            return CssValueKeyword.NoDrag;
                        }

                        return null;
                    case 'i':
                        if (name is ['n', 'o', _, 'c', 'l', _, 'p'])
                        {
                            return CssValueKeyword.NoClip;
                        }

                        return null;
                    case 'l':
                        if (name is ['a', 't', _, 'r', 'u', _, 'e'])
                        {
                            return CssValueKeyword.AtRule;
                        }

                        return null;
                    case 'o':
                        if (name is ['n', 'o', _, 'd', 'r', _, 'p'])
                        {
                            return CssValueKeyword.NoDrop;
                        }

                        return null;
                    case 'r':
                        if (name is ['t', 'o', _, 'z', 'e', _, 'o'])
                        {
                            return CssValueKeyword.ToZero;
                        }

                        return null;
                    default:
                        return null;
                }
            case '8':
                if (name is ['a', '9', _, '-', 'r', 'g', 'b'])
                {
                    return CssValueKeyword.A98Rgb;
                }

                return null;
            case 'a':
                switch (name[1])
                {
                    case 'c':
                        if (name is ['s', _, _, 'l', 'e', '3', 'd'])
                        {
                            return CssValueKeyword.Scale3d;
                        }

                        return null;
                    case 'e':
                        if (name is ['n', _, _, 'r', 'e', 's', 't'])
                        {
                            return CssValueKeyword.Nearest;
                        }

                        return null;
                    case 'm':
                        if (name is ['s', _, _, 'l', 'l', 'e', 'r'])
                        {
                            return CssValueKeyword.Smaller;
                        }

                        return null;
                    case 'n':
                        if (name is ['e', _, _, 'b', 'l', 'e', 'd'])
                        {
                            return CssValueKeyword.Enabled;
                        }

                        return null;
                    case 'p':
                        if (name is ['o', _, _, 'c', 'i', 't', 'y'])
                        {
                            return CssValueKeyword.Opacity;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'b':
                if (name is ['s', 'u', _, 'g', 'r', 'i', 'd'])
                {
                    return CssValueKeyword.Subgrid;
                }

                return null;
            case 'c':
                switch (name[0])
                {
                    case 'd':
                        if (name is [_, 'e', _, 'i', 'm', 'a', 'l'])
                        {
                            return CssValueKeyword.Decimal;
                        }

                        return null;
                    case 'e':
                        if (name is [_, 'x', _, 'l', 'u', 'd', 'e'])
                        {
                            return CssValueKeyword.Exclude;
                        }

                        return null;
                    case 'f':
                        if (name is [_, 'u', _, 'h', 's', 'i', 'a'])
                        {
                            return CssValueKeyword.Fuchsia;
                        }

                        return null;
                    case 'r':
                        if (name is [_, 'e', _, '2', '0', '2', '0'])
                        {
                            return CssValueKeyword.Rec2020;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'd':
                switch (name[1])
                {
                    case 'a':
                        if (name is ['p', _, _, 'd', 'i', 'n', 'g'])
                        {
                            return CssValueKeyword.Padding;
                        }

                        return null;
                    case 'l':
                        if (name is ['o', _, _, 'l', 'a', 'c', 'e'])
                        {
                            return CssValueKeyword.Oldlace;
                        }

                        return null;
                    case 'r':
                        if (name is ['o', _, _, 'i', 'n', 'a', 'l'])
                        {
                            return CssValueKeyword.Ordinal;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'e':
                switch (name[3])
                {
                    case 'm':
                        if (name is ['e', 'l', _, _, 'e', 'n', 't'])
                        {
                            return CssValueKeyword.Element;
                        }

                        return null;
                    case 'n':
                        if (name is ['e', 'v', _, _, 'o', 'd', 'd'])
                        {
                            return CssValueKeyword.Evenodd;
                        }

                        return null;
                    case 'r':
                        if (name is ['o', 'v', _, _, 'l', 'a', 'y'])
                        {
                            return CssValueKeyword.Overlay;
                        }

                        return null;
                    case 'v':
                        if (name is ['p', 'r', _, _, 'i', 'e', 'w'])
                        {
                            return CssValueKeyword.Preview;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'f':
                if (name is ['d', 'e', _, 'a', 'u', 'l', 't'])
                {
                    return CssValueKeyword.Default;
                }

                return null;
            case 'g':
                switch (name[6])
                {
                    case 'a':
                        if (name is ['m', 'a', _, 'e', 'n', 't', _])
                        {
                            return CssValueKeyword.Magenta;
                        }

                        return null;
                    case 'l':
                        if (name is ['l', 'o', _, 'i', 'c', 'a', _])
                        {
                            return CssValueKeyword.Logical;
                        }

                        return null;
                    case 'n':
                        if (name is ['l', 'i', _, 'h', 't', 'e', _])
                        {
                            return CssValueKeyword.Lighten;
                        }

                        return null;
                    case 'r':
                        if (name is ['l', 'i', _, 'h', 't', 'e', _])
                        {
                            return CssValueKeyword.Lighter;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'h':
                if (name is ['i', 'n', _, 'e', 'r', 'i', 't'])
                {
                    return CssValueKeyword.Inherit;
                }

                return null;
            case 'i':
                switch (name[5])
                {
                    case 'a':
                        if (name is ['i', 'n', _, 't', 'i', _, 'l'])
                        {
                            return CssValueKeyword.Initial;
                        }

                        return null;
                    case 'd':
                        if (name is ['u', 'n', _, 'c', 'o', _, 'e'])
                        {
                            return CssValueKeyword.Unicode;
                        }

                        return null;
                    case 'e':
                        switch (name[1])
                        {
                            case 'a':
                                if (name is ['p', _, _, 'n', 't', _, 'd'])
                                {
                                    return CssValueKeyword.Painted;
                                }

                                return null;
                            case 'o':
                                if (name is ['p', _, _, 'n', 't', _, 'r'])
                                {
                                    return CssValueKeyword.Pointer;
                                }

                                return null;
                            default:
                                return null;
                        }
                    case 'l':
                        if (name is ['t', 'h', _, 's', 't', _, 'e'])
                        {
                            return CssValueKeyword.Thistle;
                        }

                        return null;
                    case 'o':
                        if (name is ['c', 'r', _, 'm', 's', _, 'n'])
                        {
                            return CssValueKeyword.Crimson;
                        }

                        return null;
                    case 's':
                        if (name is ['u', 'n', _, 'c', 'a', _, 'e'])
                        {
                            return CssValueKeyword.Unicase;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'l':
                switch (name[1])
                {
                    case '-':
                        if (name is ['x', _, _, 'a', 'r', 'g', 'e'])
                        {
                            return CssValueKeyword.XLarge;
                        }

                        return null;
                    case 'a':
                        if (name is ['b', _, _, 'a', 'n', 'c', 'e'])
                        {
                            return CssValueKeyword.Balance;
                        }

                        return null;
                    case 'b':
                        if (name is ['o', _, _, 'i', 'q', 'u', 'e'])
                        {
                            return CssValueKeyword.Oblique;
                        }

                        return null;
                    case 'l':
                        if (name is ['e', _, _, 'i', 'p', 's', 'e'])
                        {
                            return CssValueKeyword.Ellipse;
                        }

                        return null;
                    case 'o':
                        if (name is ['p', _, _, 'y', 'g', 'o', 'n'])
                        {
                            return CssValueKeyword.Polygon;
                        }

                        return null;
                    case 'u':
                        if (name is ['b', _, _, 'l', 'e', 't', 's'])
                        {
                            return CssValueKeyword.Bullets;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'm':
                switch (name[5])
                {
                    case 'a':
                        if (name is ['d', 'i', _, 'g', 'r', _, 'y'])
                        {
                            return CssValueKeyword.Dimgray;
                        }

                        return null;
                    case 'c':
                        if (name is ['c', 'o', _, 'p', 'a', _, 't'])
                        {
                            return CssValueKeyword.Compact;
                        }

                        return null;
                    case 'e':
                        if (name is ['d', 'i', _, 'g', 'r', _, 'y'])
                        {
                            return CssValueKeyword.Dimgrey;
                        }

                        return null;
                    case 'i':
                        if (name is ['n', 'u', _, 'e', 'r', _, 'c'])
                        {
                            return CssValueKeyword.Numeric;
                        }

                        return null;
                    case 'l':
                        if (name is ['s', 'y', _, 'b', 'o', _, 's'])
                        {
                            return CssValueKeyword.Symbols;
                        }

                        return null;
                    case 'r':
                        if (name is ['n', 'u', _, 'b', 'e', _, 's'])
                        {
                            return CssValueKeyword.Numbers;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'n':
                switch (name[6])
                {
                    case 'c':
                        if (name is ['d', 'y', _, 'a', 'm', 'i', _])
                        {
                            return CssValueKeyword.Dynamic;
                        }

                        return null;
                    case 'g':
                        switch (name[0])
                        {
                            case 'h':
                                if (name is [_, 'a', _, 'g', 'i', 'n', _])
                                {
                                    return CssValueKeyword.Hanging;
                                }

                                return null;
                            case 'r':
                                if (name is [_, 'u', _, 'n', 'i', 'n', _])
                                {
                                    return CssValueKeyword.Running;
                                }

                                return null;
                            default:
                                return null;
                        }
                    case 'l':
                        if (name is ['c', 'e', _, 't', 'r', 'a', _])
                        {
                            return CssValueKeyword.Central;
                        }

                        return null;
                    case 'n':
                        if (name is ['c', 'o', _, 't', 'a', 'i', _])
                        {
                            return CssValueKeyword.Contain;
                        }

                        return null;
                    case 'o':
                        if (name is ['n', 'o', _, 'z', 'e', 'r', _])
                        {
                            return CssValueKeyword.Nonzero;
                        }

                        return null;
                    case 't':
                        if (name is ['c', 'o', _, 't', 'e', 'n', _])
                        {
                            return CssValueKeyword.Content;
                        }

                        return null;
                    case 'y':
                        if (name is ['f', 'a', _, 't', 'a', 's', _])
                        {
                            return CssValueKeyword.Fantasy;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'o':
                switch (name[1])
                {
                    case 'c':
                        if (name is ['e', _, _, 'n', 'o', 'm', 'y'])
                        {
                            return CssValueKeyword.Economy;
                        }

                        return null;
                    case 'h':
                        if (name is ['s', _, _, 'r', 't', 'e', 'r'])
                        {
                            return CssValueKeyword.Shorter;
                        }

                        return null;
                    case 'o':
                        if (name is ['z', _, _, 'm', '-', 'i', 'n'])
                        {
                            return CssValueKeyword.ZoomIn;
                        }

                        return null;
                    case 'r':
                        if (name is ['b', _, _, 'w', 's', 'e', 'r'])
                        {
                            return CssValueKeyword.Browser;
                        }

                        return null;
                    case 's':
                        if (name is ['i', _, _, 'l', 'a', 't', 'e'])
                        {
                            return CssValueKeyword.Isolate;
                        }

                        return null;
                    case 't':
                        if (name is ['s', _, _, 'p', 'p', 'e', 'd'])
                        {
                            return CssValueKeyword.Stopped;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'p':
                switch (name[0])
                {
                    case 'c':
                        if (name is [_, 'a', _, 't', 'i', 'o', 'n'])
                        {
                            return CssValueKeyword.Caption;
                        }

                        return null;
                    case 'r':
                        if (name is [_, 'e', _, 'l', 'a', 'c', 'e'])
                        {
                            return CssValueKeyword.Replace;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'r':
                switch (name[0])
                {
                    case 'c':
                        if (name is [_, 'u', _, 's', 'i', 'v', 'e'])
                        {
                            return CssValueKeyword.Cursive;
                        }

                        return null;
                    case 'd':
                        if (name is [_, 'a', _, 'k', 'r', 'e', 'd'])
                        {
                            return CssValueKeyword.Darkred;
                        }

                        return null;
                    case 'm':
                        if (name is [_, 'a', _, 'k', 'e', 'r', 's'])
                        {
                            return CssValueKeyword.Markers;
                        }

                        return null;
                    case 's':
                        if (name is [_, 't', _, 'e', 't', 'c', 'h'])
                        {
                            return CssValueKeyword.Stretch;
                        }

                        return null;
                    case 'u':
                        if (name is [_, 'p', _, 'i', 'g', 'h', 't'])
                        {
                            return CssValueKeyword.Upright;
                        }

                        return null;
                    default:
                        return null;
                }
            case 's':
                switch (name[0])
                {
                    case 'e':
                        if (name is [_, 'a', _, 'e', '-', 'i', 'n'])
                        {
                            return CssValueKeyword.EaseIn;
                        }

                        return null;
                    case 'j':
                        if (name is [_, 'u', _, 't', 'i', 'f', 'y'])
                        {
                            return CssValueKeyword.Justify;
                        }

                        return null;
                    case 'l':
                        if (name is [_, 'i', _, 't', 'b', 'o', 'x'])
                        {
                            return CssValueKeyword.Listbox;
                        }

                        return null;
                    case 'v':
                        if (name is [_, 'i', _, 'i', 'b', 'l', 'e'])
                        {
                            return CssValueKeyword.Visible;
                        }

                        return null;
                    case 'x':
                        switch (name[3])
                        {
                            case 'm':
                                if (name is [_, '-', _, _, 'a', 'l', 'l'])
                                {
                                    return CssValueKeyword.XSmall;
                                }

                                return null;
                            case 't':
                                if (name is [_, '-', _, _, 'a', 'r', 't'])
                                {
                                    return CssValueKeyword.XStart;
                                }

                                return null;
                            default:
                                return null;
                        }
                    case 'y':
                        if (name is [_, '-', _, 't', 'a', 'r', 't'])
                        {
                            return CssValueKeyword.YStart;
                        }

                        return null;
                    default:
                        return null;
                }
            case 't':
                switch (name[6])
                {
                    case 'e':
                        if (name is ['o', 'u', _, 's', 'i', 'd', _])
                        {
                            return CssValueKeyword.Outside;
                        }

                        return null;
                    case 'k':
                        if (name is ['h', 'o', _, 'p', 'i', 'n', _])
                        {
                            return CssValueKeyword.Hotpink;
                        }

                        return null;
                    case 'n':
                        if (name is ['b', 'e', _, 'w', 'e', 'e', _])
                        {
                            return CssValueKeyword.Between;
                        }

                        return null;
                    case 's':
                        switch (name[0])
                        {
                            case 'e':
                                if (name is [_, 'x', _, 'e', 'n', 'd', _])
                                {
                                    return CssValueKeyword.Extends;
                                }

                                return null;
                            case 'r':
                                if (name is [_, 'e', _, 'u', 'r', 'n', _])
                                {
                                    return CssValueKeyword.Returns;
                                }

                                return null;
                            default:
                                return null;
                        }
                    case 'x':
                        if (name is ['r', 'o', _, 'a', 't', 'e', _])
                        {
                            return CssValueKeyword.RotateX;
                        }

                        return null;
                    case 'y':
                        if (name is ['r', 'o', _, 'a', 't', 'e', _])
                        {
                            return CssValueKeyword.RotateY;
                        }

                        return null;
                    case 'z':
                        if (name is ['r', 'o', _, 'a', 't', 'e', _])
                        {
                            return CssValueKeyword.RotateZ;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'u':
                if (name is ['c', 'o', _, 'n', 't', 'e', 'r'])
                {
                    return CssValueKeyword.Counter;
                }

                return null;
            case 'v':
                if (name is ['r', 'e', _, 'e', 'r', 's', 'e'])
                {
                    return CssValueKeyword.Reverse;
                }

                return null;
            case 'y':
                switch (name[0])
                {
                    case 'l':
                        if (name is [_, 'a', _, 'e', 'r', 'e', 'd'])
                        {
                            return CssValueKeyword.Layered;
                        }

                        return null;
                    case 's':
                        if (name is [_, 'k', _, 'b', 'l', 'u', 'e'])
                        {
                            return CssValueKeyword.Skyblue;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'z':
                switch (name[5])
                {
                    case '5':
                        if (name is ['x', 'y', _, '-', 'd', _, '0'])
                        {
                            return CssValueKeyword.XyzD50;
                        }

                        return null;
                    case '6':
                        if (name is ['x', 'y', _, '-', 'd', _, '5'])
                        {
                            return CssValueKeyword.XyzD65;
                        }

                        return null;
                    default:
                        return null;
                }
            default:
                return null;
        }
    }

    private static CssValueKeyword? FindWithLength8(ReadOnlySpan<char> name)
    {
        switch (name[0])
        {
            case 'a':
                switch (name[5])
                {
                    case 'a':
                        if (name is [_, 'u', 't', 'o', '-', _, 'd', 'd'])
                        {
                            return CssValueKeyword.AutoAdd;
                        }

                        return null;
                    case 'e':
                        if (name is [_, 'n', 'y', 'w', 'h', _, 'r', 'e'])
                        {
                            return CssValueKeyword.Anywhere;
                        }

                        return null;
                    case 'f':
                        if (name is [_, 'u', 't', 'o', '-', _, 'i', 't'])
                        {
                            return CssValueKeyword.AutoFit;
                        }

                        return null;
                    case 'i':
                        if (name is [_, 'd', 'd', 'i', 't', _, 'v', 'e'])
                        {
                            return CssValueKeyword.Additive;
                        }

                        return null;
                    case 'r':
                        if (name is [_, 'n', 'c', 'h', 'o', _, 'e', 'd'])
                        {
                            return CssValueKeyword.Anchored;
                        }

                        return null;
                    case 'u':
                        if (name is [_, 'b', 's', 'o', 'l', _, 't', 'e'])
                        {
                            return CssValueKeyword.Absolute;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'b':
                if (name is [_, 'a', 's', 'e', 'l', 'i', 'n', 'e'])
                {
                    return CssValueKeyword.Baseline;
                }

                return null;
            case 'c':
                switch (name[4])
                {
                    case 'a':
                        if (name is [_, 'o', 'l', 'l', _, 'p', 's', 'e'])
                        {
                            return CssValueKeyword.Collapse;
                        }

                        return null;
                    case 'e':
                        if (name is [_, 'o', 'n', 't', _, 'n', 't', 's'])
                        {
                            return CssValueKeyword.Contents;
                        }

                        return null;
                    case 'i':
                        if (name is [_, 'h', '-', 'w', _, 'd', 't', 'h'])
                        {
                            return CssValueKeyword.ChWidth;
                        }

                        return null;
                    case 'k':
                        if (name is [_, 'h', 'e', 'c', _, 'b', 'o', 'x'])
                        {
                            return CssValueKeyword.Checkbox;
                        }

                        return null;
                    case 'r':
                        if (name is [_, 'o', 'n', 't', _, 'a', 's', 't'])
                        {
                            return CssValueKeyword.Contrast;
                        }

                        return null;
                    case 's':
                        if (name is [_, 'o', 'r', 'n', _, 'i', 'l', 'k'])
                        {
                            return CssValueKeyword.Cornsilk;
                        }

                        return null;
                    case 't':
                        if (name is [_, 'o', 'u', 'n', _, 'e', 'r', 's'])
                        {
                            return CssValueKeyword.Counters;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'd':
                switch (name[4])
                {
                    case 'b':
                        if (name is [_, 'a', 'r', 'k', _, 'l', 'u', 'e'])
                        {
                            return CssValueKeyword.Darkblue;
                        }

                        return null;
                    case 'c':
                        if (name is [_, 'a', 'r', 'k', _, 'y', 'a', 'n'])
                        {
                            return CssValueKeyword.Darkcyan;
                        }

                        return null;
                    case 'g':
                        switch (name[6])
                        {
                            case 'a':
                                if (name is [_, 'a', 'r', 'k', _, 'r', _, 'y'])
                                {
                                    return CssValueKeyword.Darkgray;
                                }

                                return null;
                            case 'e':
                                if (name is [_, 'a', 'r', 'k', _, 'r', _, 'y'])
                                {
                                    return CssValueKeyword.Darkgrey;
                                }

                                return null;
                            default:
                                return null;
                        }
                    case 'm':
                        if (name is [_, 'o', 'c', 'u', _, 'e', 'n', 't'])
                        {
                            return CssValueKeyword.Document;
                        }

                        return null;
                    case 'p':
                        if (name is [_, 'e', 'e', 'p', _, 'i', 'n', 'k'])
                        {
                            return CssValueKeyword.Deeppink;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'e':
                switch (name[1])
                {
                    case '-':
                        if (name is [_, _, 'r', 'e', 's', 'i', 'z', 'e'])
                        {
                            return CssValueKeyword.EResize;
                        }

                        return null;
                    case 'a':
                        if (name is [_, _, 's', 'e', '-', 'o', 'u', 't'])
                        {
                            return CssValueKeyword.EaseOut;
                        }

                        return null;
                    case 'l':
                        if (name is [_, _, 'l', 'i', 'p', 's', 'i', 's'])
                        {
                            return CssValueKeyword.Ellipsis;
                        }

                        return null;
                    case 'x':
                        if (name is [_, _, 'p', 'a', 'n', 'd', 'e', 'd'])
                        {
                            return CssValueKeyword.Expanded;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'f':
                switch (name[1])
                {
                    case 'a':
                        if (name is [_, _, 'l', 'l', 'b', 'a', 'c', 'k'])
                        {
                            return CssValueKeyword.Fallback;
                        }

                        return null;
                    case 'i':
                        if (name is [_, _, 'l', 'l', '-', 'b', 'o', 'x'])
                        {
                            return CssValueKeyword.FillBox;
                        }

                        return null;
                    case 'l':
                        switch (name[2])
                        {
                            case 'e':
                                if (name is [_, _, _, 'x', '-', 'e', 'n', 'd'])
                                {
                                    return CssValueKeyword.FlexEnd;
                                }

                                return null;
                            case 'o':
                                if (name is [_, _, _, 'w', '-', 'e', 'n', 'd'])
                                {
                                    return CssValueKeyword.FlowEnd;
                                }

                                return null;
                            default:
                                return null;
                        }
                    case 'o':
                        if (name is [_, _, 'r', 'w', 'a', 'r', 'd', 's'])
                        {
                            return CssValueKeyword.Forwards;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'g':
                switch (name[3])
                {
                    case 'b':
                        if (name is [_, 'r', 'a', _, 'b', 'i', 'n', 'g'])
                        {
                            return CssValueKeyword.Grabbing;
                        }

                        return null;
                    case 'y':
                        if (name is [_, 'r', 'a', _, 't', 'e', 'x', 't'])
                        {
                            return CssValueKeyword.Graytext;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'h':
                if (name is [_, 'o', 'n', 'e', 'y', 'd', 'e', 'w'])
                {
                    return CssValueKeyword.Honeydew;
                }

                return null;
            case 'i':
                switch (name[7])
                {
                    case 'd':
                        if (name is [_, 'n', 'v', 'e', 'r', 't', 'e', _])
                        {
                            return CssValueKeyword.Inverted;
                        }

                        return null;
                    case 'e':
                        if (name is [_, 'n', 'f', 'i', 'n', 'i', 't', _])
                        {
                            return CssValueKeyword.Infinite;
                        }

                        return null;
                    case 'h':
                        if (name is [_, 'c', '-', 'w', 'i', 'd', 't', _])
                        {
                            return CssValueKeyword.IcWidth;
                        }

                        return null;
                    case 't':
                        if (name is [_, 'n', 'f', 'o', 't', 'e', 'x', _])
                        {
                            return CssValueKeyword.Infotext;
                        }

                        return null;
                    case 'y':
                        if (name is [_, 'n', 'f', 'i', 'n', 'i', 't', _])
                        {
                            return CssValueKeyword.Infinity;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'j':
                if (name is [_, 'u', 'm', 'p', '-', 'e', 'n', 'd'])
                {
                    return CssValueKeyword.JumpEnd;
                }

                return null;
            case 'k':
                if (name is [_, 'e', 'e', 'p', '-', 'a', 'l', 'l'])
                {
                    return CssValueKeyword.KeepAll;
                }

                return null;
            case 'l':
                switch (name[1])
                {
                    case 'a':
                        if (name is [_, _, 'v', 'e', 'n', 'd', 'e', 'r'])
                        {
                            return CssValueKeyword.Lavender;
                        }

                        return null;
                    case 'i':
                        if (name is [_, _, 'n', 'k', 't', 'e', 'x', 't'])
                        {
                            return CssValueKeyword.Linktext;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'm':
                switch (name[2])
                {
                    case 'c':
                        if (name is [_, 'o', _, 'c', 'a', 's', 'i', 'n'])
                        {
                            return CssValueKeyword.Moccasin;
                        }

                        return null;
                    case 'l':
                        if (name is [_, 'u', _, 't', 'i', 'p', 'l', 'y'])
                        {
                            return CssValueKeyword.Multiply;
                        }

                        return null;
                    case 'n':
                        switch (name[4])
                        {
                            case 'l':
                                if (name is [_, 'e', _, 'u', _, 'i', 's', 't'])
                                {
                                    return CssValueKeyword.Menulist;
                                }

                                return null;
                            case 't':
                                if (name is [_, 'e', _, 'u', _, 'e', 'x', 't'])
                                {
                                    return CssValueKeyword.Menutext;
                                }

                                return null;
                            default:
                                return null;
                        }
                    case 'r':
                        if (name is [_, 'a', _, 'k', 't', 'e', 'x', 't'])
                        {
                            return CssValueKeyword.Marktext;
                        }

                        return null;
                    case 't':
                        if (name is [_, 'a', _, 'r', 'i', 'x', '3', 'd'])
                        {
                            return CssValueKeyword.Matrix3d;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'n':
                switch (name[3])
                {
                    case 'c':
                        if (name is [_, 'o', '-', _, 'l', 'a', 'm', 'p'])
                        {
                            return CssValueKeyword.NoClamp;
                        }

                        return null;
                    case 'e':
                        if (name is [_, '-', 'r', _, 's', 'i', 'z', 'e'])
                        {
                            return CssValueKeyword.NResize;
                        }

                        return null;
                    case 'l':
                        if (name is [_, 'o', '-', _, 'i', 'm', 'i', 't'])
                        {
                            return CssValueKeyword.NoLimit;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'o':
                switch (name[3])
                {
                    case 'i':
                        if (name is [_, 'p', 't', _, 'o', 'n', 'a', 'l'])
                        {
                            return CssValueKeyword.Optional;
                        }

                        return null;
                    case 'n':
                        if (name is [_, 'p', 'e', _, 't', 'y', 'p', 'e'])
                        {
                            return CssValueKeyword.Opentype;
                        }

                        return null;
                    case 'r':
                        if (name is [_, 'v', 'e', _, 'l', 'i', 'n', 'e'])
                        {
                            return CssValueKeyword.Overline;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'p':
                switch (name[6])
                {
                    case 'a':
                        if (name is [_, 'r', 'e', '-', 'w', 'r', _, 'p'])
                        {
                            return CssValueKeyword.PreWrap;
                        }

                        return null;
                    case 'e':
                        if (name is [_, 'a', 'l', 'e', 't', 't', _, 's'])
                        {
                            return CssValueKeyword.Palettes;
                        }

                        return null;
                    case 'f':
                        if (name is [_, 'a', 'n', '-', 'l', 'e', _, 't'])
                        {
                            return CssValueKeyword.PanLeft;
                        }

                        return null;
                    case 'i':
                        if (name is [_, 'o', 'r', 't', 'r', 'a', _, 't'])
                        {
                            return CssValueKeyword.Portrait;
                        }

                        return null;
                    case 'n':
                        switch (name[1])
                        {
                            case 'e':
                                if (name is [_, _, 'r', '-', 'l', 'i', _, 'e'])
                                {
                                    return CssValueKeyword.PerLine;
                                }

                                return null;
                            case 'r':
                                if (name is [_, _, 'e', '-', 'l', 'i', _, 'e'])
                                {
                                    return CssValueKeyword.PreLine;
                                }

                                return null;
                            default:
                                return null;
                        }
                    case 's':
                        if (name is [_, 'r', 'o', 'g', 'r', 'e', _, 's'])
                        {
                            return CssValueKeyword.Progress;
                        }

                        return null;
                    case 'v':
                        if (name is [_, 'r', 'e', 's', 'e', 'r', _, 'e'])
                        {
                            return CssValueKeyword.Preserve;
                        }

                        return null;
                    case 'w':
                        if (name is [_, 'a', 'n', '-', 'd', 'o', _, 'n'])
                        {
                            return CssValueKeyword.PanDown;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'r':
                switch (name[2])
                {
                    case 'l':
                        if (name is [_, 'e', _, 'a', 't', 'i', 'v', 'e'])
                        {
                            return CssValueKeyword.Relative;
                        }

                        return null;
                    case 'p':
                        switch (name[7])
                        {
                            case 'x':
                                if (name is [_, 'e', _, 'e', 'a', 't', '-', _])
                                {
                                    return CssValueKeyword.RepeatX;
                                }

                                return null;
                            case 'y':
                                if (name is [_, 'e', _, 'e', 'a', 't', '-', _])
                                {
                                    return CssValueKeyword.RepeatY;
                                }

                                return null;
                            default:
                                return null;
                        }
                    case 't':
                        if (name is [_, 'o', _, 'a', 't', 'e', '3', 'd'])
                        {
                            return CssValueKeyword.Rotate3d;
                        }

                        return null;
                    case 'v':
                        if (name is [_, 'e', _, 'e', 'r', 's', 'e', 'd'])
                        {
                            return CssValueKeyword.Reversed;
                        }

                        return null;
                    default:
                        return null;
                }
            case 's':
                switch (name[3])
                {
                    case 'a':
                        if (name is [_, 'e', 'p', _, 'r', 'a', 't', 'e'])
                        {
                            return CssValueKeyword.Separate;
                        }

                        return null;
                    case 'b':
                        if (name is [_, 'y', 'm', _, 'o', 'l', 'i', 'c'])
                        {
                            return CssValueKeyword.Symbolic;
                        }

                        return null;
                    case 'e':
                        switch (name[1])
                        {
                            case '-':
                                if (name is [_, _, 'r', _, 's', 'i', 'z', 'e'])
                                {
                                    return CssValueKeyword.SResize;
                                }

                                return null;
                            case 'e':
                                if (name is [_, _, 'l', _, 'c', 't', 'o', 'r'])
                                {
                                    return CssValueKeyword.Selector;
                                }

                                return null;
                            case 'i':
                                if (name is [_, _, 'd', _, 'w', 'a', 'y', 's'])
                                {
                                    return CssValueKeyword.Sideways;
                                }

                                return null;
                            default:
                                return null;
                        }
                    case 'f':
                        if (name is [_, 'e', 'l', _, '-', 'e', 'n', 'd'])
                        {
                            return CssValueKeyword.SelfEnd;
                        }

                        return null;
                    case 'g':
                        if (name is [_, 'e', 'a', _, 'r', 'e', 'e', 'n'])
                        {
                            return CssValueKeyword.Seagreen;
                        }

                        return null;
                    case 'i':
                        if (name is [_, 'q', 'u', _, 'r', 'c', 'l', 'e'])
                        {
                            return CssValueKeyword.Squircle;
                        }

                        return null;
                    case 'l':
                        if (name is [_, 't', 'y', _, 'e', 's', 'e', 't'])
                        {
                            return CssValueKeyword.Styleset;
                        }

                        return null;
                    case 'n':
                        switch (name[6])
                        {
                            case 'l':
                                if (name is [_, 'p', 'a', _, '-', 'a', _, 'l'])
                                {
                                    return CssValueKeyword.SpanAll;
                                }

                                return null;
                            case 'n':
                                if (name is [_, 'p', 'a', _, '-', 'e', _, 'd'])
                                {
                                    return CssValueKeyword.SpanEnd;
                                }

                                return null;
                            case 'o':
                                if (name is [_, 'p', 'a', _, '-', 't', _, 'p'])
                                {
                                    return CssValueKeyword.SpanTop;
                                }

                                return null;
                            case 'r':
                                if (name is [_, 't', 'a', _, 'd', 'a', _, 'd'])
                                {
                                    return CssValueKeyword.Standard;
                                }

                                return null;
                            default:
                                return null;
                        }
                    case 'p':
                        switch (name[1])
                        {
                            case 't':
                                if (name is [_, _, 'e', _, '-', 'e', 'n', 'd'])
                                {
                                    return CssValueKeyword.StepEnd;
                                }

                                return null;
                            case 'u':
                                if (name is [_, _, 'p', _, 'o', 'r', 't', 's'])
                                {
                                    return CssValueKeyword.Supports;
                                }

                                return null;
                            default:
                                return null;
                        }
                    case 's':
                        if (name is [_, 'e', 'a', _, 'h', 'e', 'l', 'l'])
                        {
                            return CssValueKeyword.Seashell;
                        }

                        return null;
                    case 't':
                        if (name is [_, 'u', 'b', _, 'r', 'a', 'c', 't'])
                        {
                            return CssValueKeyword.Subtract;
                        }

                        return null;
                    case 'u':
                        if (name is [_, 'a', 't', _, 'r', 'a', 't', 'e'])
                        {
                            return CssValueKeyword.Saturate;
                        }

                        return null;
                    default:
                        return null;
                }
            case 't':
                switch (name[5])
                {
                    case 'e':
                        if (name is [_, 'r', 'i', 'm', '-', _, 'n', 'd'])
                        {
                            return CssValueKeyword.TrimEnd;
                        }

                        return null;
                    case 'g':
                        if (name is [_, 'r', 'i', 'a', 'n', _, 'l', 'e'])
                        {
                            return CssValueKeyword.Triangle;
                        }

                        return null;
                    case 'r':
                        if (name is [_, 'e', 'x', 't', 'a', _, 'e', 'a'])
                        {
                            return CssValueKeyword.Textarea;
                        }

                        return null;
                    case 't':
                        if (name is [_, 'e', 'x', 't', '-', _, 'o', 'p'])
                        {
                            return CssValueKeyword.TextTop;
                        }

                        return null;
                    case 'y':
                        if (name is [_, 'r', 'u', 'e', 't', _, 'p', 'e'])
                        {
                            return CssValueKeyword.Truetype;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'u':
                if (name is [_, 'n', 'f', 'r', 'a', 'm', 'e', 'd'])
                {
                    return CssValueKeyword.Unframed;
                }

                return null;
            case 'v':
                switch (name[1])
                {
                    case 'e':
                        if (name is [_, _, 'r', 't', 'i', 'c', 'a', 'l'])
                        {
                            return CssValueKeyword.Vertical;
                        }

                        return null;
                    case 'i':
                        if (name is [_, _, 'e', 'w', '-', 'b', 'o', 'x'])
                        {
                            return CssValueKeyword.ViewBox;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'w':
                if (name is [_, '-', 'r', 'e', 's', 'i', 'z', 'e'])
                {
                    return CssValueKeyword.WResize;
                }

                return null;
            case 'x':
                switch (name[3])
                {
                    case 'l':
                        if (name is [_, 'x', '-', _, 'a', 'r', 'g', 'e'])
                        {
                            return CssValueKeyword.XxLarge;
                        }

                        return null;
                    case 's':
                        if (name is [_, 'x', '-', _, 'm', 'a', 'l', 'l'])
                        {
                            return CssValueKeyword.XxSmall;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'z':
                if (name is [_, 'o', 'o', 'm', '-', 'o', 'u', 't'])
                {
                    return CssValueKeyword.ZoomOut;
                }

                return null;
            default:
                return null;
        }
    }

    private static CssValueKeyword? FindWithLength9(ReadOnlySpan<char> name)
    {
        switch (name[3])
        {
            case '-':
                switch (name[0])
                {
                    case 'p':
                        if (name is [_, 'a', 'n', _, 'r', 'i', 'g', 'h', 't'])
                        {
                            return CssValueKeyword.PanRight;
                        }

                        return null;
                    case 'x':
                        if (name is [_, 'x', 'x', _, 'l', 'a', 'r', 'g', 'e'])
                        {
                            return CssValueKeyword.XxxLarge;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'a':
                switch (name[0])
                {
                    case 'b':
                        if (name is [_, 'r', 'e', _, 'k', '-', 'a', 'l', 'l'])
                        {
                            return CssValueKeyword.BreakAll;
                        }

                        return null;
                    case 'o':
                        if (name is [_, 'r', 'n', _, 'm', 'e', 'n', 't', 's'])
                        {
                            return CssValueKeyword.Ornaments;
                        }

                        return null;
                    case 'r':
                        if (name is [_, 'o', 'y', _, 'l', 'b', 'l', 'u', 'e'])
                        {
                            return CssValueKeyword.Royalblue;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'c':
                switch (name[7])
                {
                    case 'f':
                        if (name is ['p', 'e', 'a', _, 'h', 'p', 'u', _, 'f'])
                        {
                            return CssValueKeyword.Peachpuff;
                        }

                        return null;
                    case 'g':
                        if (name is ['n', 'o', '-', _, 'h', 'a', 'n', _, 'e'])
                        {
                            return CssValueKeyword.NoChange;
                        }

                        return null;
                    case 'l':
                        if (name is ['s', 'p', 'a', _, 'e', '-', 'a', _, 'l'])
                        {
                            return CssValueKeyword.SpaceAll;
                        }

                        return null;
                    case 'n':
                        if (name is ['b', 'l', 'o', _, 'k', '-', 'e', _, 'd'])
                        {
                            return CssValueKeyword.BlockEnd;
                        }

                        return null;
                    case 't':
                        if (name is ['c', 'h', 'o', _, 'o', 'l', 'a', _, 'e'])
                        {
                            return CssValueKeyword.Chocolate;
                        }

                        return null;
                    case 'u':
                        if (name is ['a', 'l', 'i', _, 'e', 'b', 'l', _, 'e'])
                        {
                            return CssValueKeyword.Aliceblue;
                        }

                        return null;
                    case 'z':
                        if (name is ['c', 'a', 'l', _, '-', 's', 'i', _, 'e'])
                        {
                            return CssValueKeyword.CalcSize;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'd':
                switch (name[7])
                {
                    case 'e':
                        if (name is ['c', 'o', 'n', _, 'e', 'n', 's', _, 'd'])
                        {
                            return CssValueKeyword.Condensed;
                        }

                        return null;
                    case 'l':
                        if (name is ['r', 'e', 'a', _, '-', 'o', 'n', _, 'y'])
                        {
                            return CssValueKeyword.ReadOnly;
                        }

                        return null;
                    case 'n':
                        if (name is ['o', 'n', '-', _, 'e', 'm', 'a', _, 'd'])
                        {
                            return CssValueKeyword.OnDemand;
                        }

                        return null;
                    case 'o':
                        if (name is ['g', 'o', 'l', _, 'e', 'n', 'r', _, 'd'])
                        {
                            return CssValueKeyword.Goldenrod;
                        }

                        return null;
                    case 'p':
                        if (name is ['l', 'a', 'n', _, 's', 'c', 'a', _, 'e'])
                        {
                            return CssValueKeyword.Landscape;
                        }

                        return null;
                    case 'r':
                        if (name is ['m', 'a', 'n', _, 'a', 't', 'o', _, 'y'])
                        {
                            return CssValueKeyword.Mandatory;
                        }

                        return null;
                    case 'w':
                        if (name is ['g', 'r', 'i', _, '-', 'r', 'o', _, 's'])
                        {
                            return CssValueKeyword.GridRows;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'e':
                switch (name[2])
                {
                    case 'd':
                        switch (name[0])
                        {
                            case 'c':
                                if (name is [_, 'a', _, _, 't', 'b', 'l', 'u', 'e'])
                                {
                                    return CssValueKeyword.Cadetblue;
                                }

                                return null;
                            case 'u':
                                if (name is [_, 'n', _, _, 'r', 'l', 'i', 'n', 'e'])
                                {
                                    return CssValueKeyword.Underline;
                                }

                                return null;
                            default:
                                return null;
                        }
                    case 'e':
                        if (name is ['s', 't', _, _, 'l', 'b', 'l', 'u', 'e'])
                        {
                            return CssValueKeyword.Steelblue;
                        }

                        return null;
                    case 'l':
                        if (name is ['p', 'a', _, _, 'g', 'r', 'e', 'e', 'n'])
                        {
                            return CssValueKeyword.Palegreen;
                        }

                        return null;
                    case 'm':
                        if (name is ['l', 'i', _, _, 'g', 'r', 'e', 'e', 'n'])
                        {
                            return CssValueKeyword.Limegreen;
                        }

                        return null;
                    case 'n':
                        if (name is ['l', 'i', _, _, 'a', 'r', 'r', 'g', 'b'])
                        {
                            return CssValueKeyword.Linearrgb;
                        }

                        return null;
                    case 'p':
                        if (name is ['u', 'p', _, _, 'r', 'c', 'a', 's', 'e'])
                        {
                            return CssValueKeyword.Uppercase;
                        }

                        return null;
                    case 'r':
                        if (name is ['f', 'i', _, _, 'b', 'r', 'i', 'c', 'k'])
                        {
                            return CssValueKeyword.Firebrick;
                        }

                        return null;
                    case 't':
                        switch (name[5])
                        {
                            case 'l':
                                if (name is ['i', 'n', _, _, 'r', _, 'a', 'c', 'e'])
                                {
                                    return CssValueKeyword.Interlace;
                                }

                                return null;
                            case 'n':
                                if (name is ['a', 'l', _, _, 'r', _, 'a', 't', 'e'])
                                {
                                    return CssValueKeyword.Alternate;
                                }

                                return null;
                            case 'r':
                                if (name is ['i', 'n', _, _, 'g', _, 'i', 't', 'y'])
                                {
                                    return CssValueKeyword.Integrity;
                                }

                                return null;
                            case 's':
                                if (name is ['i', 'n', _, _, 'r', _, 'e', 'c', 't'])
                                {
                                    return CssValueKeyword.Intersect;
                                }

                                return null;
                            default:
                                return null;
                        }
                    case 'w':
                        if (name is ['l', 'o', _, _, 'r', 'c', 'a', 's', 'e'])
                        {
                            return CssValueKeyword.Lowercase;
                        }

                        return null;
                    case 'x':
                        if (name is ['p', 'i', _, _, 'l', 'a', 't', 'e', 'd'])
                        {
                            return CssValueKeyword.Pixelated;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'f':
                if (name is ['-', 'i', 'n', _, 'i', 'n', 'i', 't', 'y'])
                {
                    return CssValueKeyword.NegativeInfinity;
                }

                return null;
            case 'g':
                if (name is ['i', 'm', 'a', _, 'e', '-', 's', 'e', 't'])
                {
                    return CssValueKeyword.ImageSet;
                }

                return null;
            case 'h':
                switch (name[5])
                {
                    case 'a':
                        if (name is ['m', 'a', 't', _, '-', _, 'u', 't', 'o'])
                        {
                            return CssValueKeyword.MathAuto;
                        }

                        return null;
                    case 'b':
                        if (name is ['l', 'i', 'g', _, 't', _, 'l', 'u', 'e'])
                        {
                            return CssValueKeyword.Lightblue;
                        }

                        return null;
                    case 'c':
                        if (name is ['l', 'i', 'g', _, 't', _, 'y', 'a', 'n'])
                        {
                            return CssValueKeyword.Lightcyan;
                        }

                        return null;
                    case 'g':
                        switch (name[7])
                        {
                            case 'a':
                                if (name is ['l', 'i', 'g', _, 't', _, 'r', _, 'y'])
                                {
                                    return CssValueKeyword.Lightgray;
                                }

                                return null;
                            case 'e':
                                if (name is ['l', 'i', 'g', _, 't', _, 'r', _, 'y'])
                                {
                                    return CssValueKeyword.Lightgrey;
                                }

                                return null;
                            default:
                                return null;
                        }
                    case 'i':
                        switch (name[0])
                        {
                            case 'e':
                                if (name is [_, 'x', '-', _, 'e', _, 'g', 'h', 't'])
                                {
                                    return CssValueKeyword.ExHeight;
                                }

                                return null;
                            case 'h':
                                if (name is [_, 'i', 'g', _, 'l', _, 'g', 'h', 't'])
                                {
                                    return CssValueKeyword.Highlight;
                                }

                                return null;
                            case 'i':
                                if (name is [_, 'c', '-', _, 'e', _, 'g', 'h', 't'])
                                {
                                    return CssValueKeyword.IcHeight;
                                }

                                return null;
                            default:
                                return null;
                        }
                    case 'l':
                        if (name is ['e', 'a', 'c', _, '-', _, 'i', 'n', 'e'])
                        {
                            return CssValueKeyword.EachLine;
                        }

                        return null;
                    case 'p':
                        if (name is ['l', 'i', 'g', _, 't', _, 'i', 'n', 'k'])
                        {
                            return CssValueKeyword.Lightpink;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'i':
                switch (name[1])
                {
                    case 'a':
                        if (name is ['m', _, 'x', _, 'm', 'i', 'z', 'e', 'd'])
                        {
                            return CssValueKeyword.Maximized;
                        }

                        return null;
                    case 'i':
                        if (name is ['m', _, 'n', _, 'm', 'i', 'z', 'e', 'd'])
                        {
                            return CssValueKeyword.Minimized;
                        }

                        return null;
                    case 'l':
                        if (name is ['p', _, 'a', _, 'n', 't', 'e', 'x', 't'])
                        {
                            return CssValueKeyword.Plaintext;
                        }

                        return null;
                    case 'n':
                        if (name is ['i', _, 'd', _, 'a', 'n', 'r', 'e', 'd'])
                        {
                            return CssValueKeyword.Indianred;
                        }

                        return null;
                    case 'u':
                        if (name is ['l', _, 'm', _, 'n', 'a', 'n', 'c', 'e'])
                        {
                            return CssValueKeyword.Luminance;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'k':
                switch (name[4])
                {
                    case 'g':
                        if (name is ['d', 'a', 'r', _, _, 'r', 'e', 'e', 'n'])
                        {
                            return CssValueKeyword.Darkgreen;
                        }

                        return null;
                    case 'k':
                        if (name is ['d', 'a', 'r', _, _, 'h', 'a', 'k', 'i'])
                        {
                            return CssValueKeyword.Darkkhaki;
                        }

                        return null;
                    case 'w':
                        if (name is ['b', 'a', 'c', _, _, 'a', 'r', 'd', 's'])
                        {
                            return CssValueKeyword.Backwards;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'l':
                switch (name[1])
                {
                    case 'a':
                        if (name is ['t', _, 'b', _, 'e', '-', 'r', 'o', 'w'])
                        {
                            return CssValueKeyword.TableRow;
                        }

                        return null;
                    case 'i':
                        if (name is ['f', _, 'e', _, 'd', 't', 'e', 'x', 't'])
                        {
                            return CssValueKeyword.Fieldtext;
                        }

                        return null;
                    case 'p':
                        if (name is ['s', _, 'e', _, 'l', '-', 'o', 'u', 't'])
                        {
                            return CssValueKeyword.SpellOut;
                        }

                        return null;
                    case 't':
                        if (name is ['s', _, 'y', _, 'i', 's', 't', 'i', 'c'])
                        {
                            return CssValueKeyword.Stylistic;
                        }

                        return null;
                    case 'u':
                        if (name is ['b', _, 'r', _, 'y', 'w', 'o', 'o', 'd'])
                        {
                            return CssValueKeyword.Burlywood;
                        }

                        return null;
                    case 'x':
                        if (name is ['e', _, 'c', _, 'u', 's', 'i', 'o', 'n'])
                        {
                            return CssValueKeyword.Exclusion;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'm':
                switch (name[0])
                {
                    case 'f':
                        if (name is [_, 'r', 'o', _, '-', 'f', 'o', 'n', 't'])
                        {
                            return CssValueKeyword.FromFont;
                        }

                        return null;
                    case 't':
                        if (name is [_, 'r', 'i', _, '-', 'b', 'o', 't', 'h'])
                        {
                            return CssValueKeyword.TrimBoth;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'n':
                switch (name[0])
                {
                    case 'a':
                        if (name is [_, 'n', 'o', _, 'y', 'm', 'o', 'u', 's'])
                        {
                            return CssValueKeyword.Anonymous;
                        }

                        return null;
                    case 'g':
                        if (name is [_, 'a', 'i', _, 's', 'b', 'o', 'r', 'o'])
                        {
                            return CssValueKeyword.Gainsboro;
                        }

                        return null;
                    case 'l':
                        if (name is [_, 'a', 'w', _, 'g', 'r', 'e', 'e', 'n'])
                        {
                            return CssValueKeyword.Lawngreen;
                        }

                        return null;
                    case 'o':
                        if (name is [_, 'r', 'a', _, 'g', 'e', 'r', 'e', 'd'])
                        {
                            return CssValueKeyword.Orangered;
                        }

                        return null;
                    case 's':
                        if (name is [_, 'p', 'a', _, '-', 'l', 'e', 'f', 't'])
                        {
                            return CssValueKeyword.SpanLeft;
                        }

                        return null;
                    case 't':
                        if (name is [_, 'r', 'a', _, 's', 'l', 'a', 't', 'e'])
                        {
                            return CssValueKeyword.Translate;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'o':
                switch (name[6])
                {
                    case 'a':
                        if (name is ['m', 'o', 'n', _, 's', 'p', _, 'c', 'e'])
                        {
                            return CssValueKeyword.Monospace;
                        }

                        return null;
                    case 'b':
                        if (name is ['s', 'c', 'r', _, 'l', 'l', _, 'a', 'r'])
                        {
                            return CssValueKeyword.Scrollbar;
                        }

                        return null;
                    case 'e':
                        if (name is ['a', 'l', 'l', _, 'w', '-', _, 'n', 'd'])
                        {
                            return CssValueKeyword.AllowEnd;
                        }

                        return null;
                    case 'i':
                        if (name is ['a', 'u', 't', _, '-', 'f', _, 'l', 'l'])
                        {
                            return CssValueKeyword.AutoFill;
                        }

                        return null;
                    case 'l':
                        if (name is ['a', 'u', 't', _, '-', 'f', _, 'o', 'w'])
                        {
                            return CssValueKeyword.AutoFlow;
                        }

                        return null;
                    case 'm':
                        if (name is ['c', 'o', 'l', _, 'r', '-', _, 'i', 'x'])
                        {
                            return CssValueKeyword.ColorMix;
                        }

                        return null;
                    case 's':
                        if (name is ['c', 'o', 'l', _, 'r', '-', _, 'v', 'g'])
                        {
                            return CssValueKeyword.ColorSvg;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'p':
                switch (name[5])
                {
                    case 'b':
                        if (name is ['j', 'u', 'm', _, '-', _, 'o', 't', 'h'])
                        {
                            return CssValueKeyword.JumpBoth;
                        }

                        return null;
                    case 'n':
                        if (name is ['j', 'u', 'm', _, '-', _, 'o', 'n', 'e'])
                        {
                            return CssValueKeyword.JumpNone;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'q':
                if (name is ['t', 'u', 'r', _, 'u', 'o', 'i', 's', 'e'])
                {
                    return CssValueKeyword.Turquoise;
                }

                return null;
            case 'r':
                switch (name[1])
                {
                    case 'e':
                        switch (name[0])
                        {
                            case 'n':
                                if (name is [_, _, '-', _, 'e', 's', 'i', 'z', 'e'])
                                {
                                    return CssValueKeyword.NeResize;
                                }

                                return null;
                            case 's':
                                if (name is [_, _, '-', _, 'e', 's', 'i', 'z', 'e'])
                                {
                                    return CssValueKeyword.SeResize;
                                }

                                return null;
                            default:
                                return null;
                        }
                    case 'o':
                        switch (name[0])
                        {
                            case 'n':
                                if (name is [_, _, '-', _, 'e', 'p', 'e', 'a', 't'])
                                {
                                    return CssValueKeyword.NoRepeat;
                                }

                                return null;
                            case 's':
                                if (name is [_, _, 'u', _, 'c', 'e', '-', 'i', 'n'])
                                {
                                    return CssValueKeyword.SourceIn;
                                }

                                return null;
                            default:
                                return null;
                        }
                    case 's':
                        if (name is ['n', _, '-', _, 'e', 's', 'i', 'z', 'e'])
                        {
                            return CssValueKeyword.NsResize;
                        }

                        return null;
                    case 'w':
                        switch (name[0])
                        {
                            case 'e':
                                if (name is [_, _, '-', _, 'e', 's', 'i', 'z', 'e'])
                                {
                                    return CssValueKeyword.EwResize;
                                }

                                return null;
                            case 'n':
                                if (name is [_, _, '-', _, 'e', 's', 'i', 'z', 'e'])
                                {
                                    return CssValueKeyword.NwResize;
                                }

                                return null;
                            case 's':
                                if (name is [_, _, '-', _, 'e', 's', 'i', 'z', 'e'])
                                {
                                    return CssValueKeyword.SwResize;
                                }

                                return null;
                            default:
                                return null;
                        }
                    default:
                        return null;
                }
            case 's':
                if (name is ['c', 'r', 'o', _, 's', 'h', 'a', 'i', 'r'])
                {
                    return CssValueKeyword.Crosshair;
                }

                return null;
            case 't':
                switch (name[5])
                {
                    case 'b':
                        if (name is ['s', 'l', 'a', _, 'e', _, 'l', 'u', 'e'])
                        {
                            return CssValueKeyword.Slateblue;
                        }

                        return null;
                    case 'g':
                        switch (name[7])
                        {
                            case 'a':
                                if (name is ['s', 'l', 'a', _, 'e', _, 'r', _, 'y'])
                                {
                                    return CssValueKeyword.Slategray;
                                }

                                return null;
                            case 'e':
                                if (name is ['s', 'l', 'a', _, 'e', _, 'r', _, 'y'])
                                {
                                    return CssValueKeyword.Slategrey;
                                }

                                return null;
                            default:
                                return null;
                        }
                    case 'i':
                        switch (name[0])
                        {
                            case 'l':
                                if (name is [_, 'i', 's', _, '-', _, 't', 'e', 'm'])
                                {
                                    return CssValueKeyword.ListItem;
                                }

                                return null;
                            case 't':
                                if (name is [_, 'e', 'x', _, 'f', _, 'e', 'l', 'd'])
                                {
                                    return CssValueKeyword.Textfield;
                                }

                                return null;
                            default:
                                return null;
                        }
                    case 'm':
                        if (name is ['s', 'y', 's', _, 'e', _, '-', 'u', 'i'])
                        {
                            return CssValueKeyword.SystemUi;
                        }

                        return null;
                    case 'r':
                        switch (name[2])
                        {
                            case 'n':
                                if (name is ['m', 'i', _, _, 'c', _, 'e', 'a', 'm'])
                                {
                                    return CssValueKeyword.Mintcream;
                                }

                                return null;
                            case 's':
                                if (name is ['m', 'i', _, _, 'y', _, 'o', 's', 'e'])
                                {
                                    return CssValueKeyword.Mistyrose;
                                }

                                return null;
                            default:
                                return null;
                        }
                    case 't':
                        if (name is ['f', 'o', 'n', _, '-', _, 'e', 'c', 'h'])
                        {
                            return CssValueKeyword.FontTech;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'v':
                if (name is ['o', 'l', 'i', _, 'e', 'd', 'r', 'a', 'b'])
                {
                    return CssValueKeyword.Olivedrab;
                }

                return null;
            case 'w':
                if (name is ['f', 'l', 'o', _, '-', 'r', 'o', 'o', 't'])
                {
                    return CssValueKeyword.FlowRoot;
                }

                return null;
            case 'x':
                switch (name[0])
                {
                    case 'f':
                        if (name is [_, 'l', 'e', _, '-', 'f', 'l', 'o', 'w'])
                        {
                            return CssValueKeyword.FlexFlow;
                        }

                        return null;
                    case 'p':
                        if (name is [_, 'r', 'o', _, 'i', 'm', 'i', 't', 'y'])
                        {
                            return CssValueKeyword.Proximity;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'y':
                switch (name[1])
                {
                    case 'l':
                        if (name is ['p', _, 'a', _, '-', 'o', 'n', 'c', 'e'])
                        {
                            return CssValueKeyword.PlayOnce;
                        }

                        return null;
                    case 'o':
                        if (name is ['r', _, 's', _, 'b', 'r', 'o', 'w', 'n'])
                        {
                            return CssValueKeyword.Rosybrown;
                        }

                        return null;
                    case 'r':
                        if (name is ['g', _, 'a', _, 's', 'c', 'a', 'l', 'e'])
                        {
                            return CssValueKeyword.Grayscale;
                        }

                        return null;
                    case 'u':
                        if (name is ['r', _, 'b', _, '-', 't', 'e', 'x', 't'])
                        {
                            return CssValueKeyword.RubyText;
                        }

                        return null;
                    default:
                        return null;
                }
            default:
                return null;
        }
    }

    private static CssValueKeyword? FindWithLength10(ReadOnlySpan<char> name)
    {
        switch (name[3])
        {
            case '-':
                switch (name[0])
                {
                    case 'a':
                        if (name is [_, 'l', 'l', _, 's', 'c', 'r', 'o', 'l', 'l'])
                        {
                            return CssValueKeyword.AllScroll;
                        }

                        return null;
                    case 'c':
                        switch (name[1])
                        {
                            case 'a':
                                if (name is [_, _, 'p', _, 'h', 'e', 'i', 'g', 'h', 't'])
                                {
                                    return CssValueKeyword.CapHeight;
                                }

                                return null;
                            case 'o':
                                if (name is [_, _, 'l', _, 'r', 'e', 's', 'i', 'z', 'e'])
                                {
                                    return CssValueKeyword.ColResize;
                                }

                                return null;
                            default:
                                return null;
                        }
                    case 'h':
                        if (name is [_, 'u', 'e', _, 'r', 'o', 't', 'a', 't', 'e'])
                        {
                            return CssValueKeyword.HueRotate;
                        }

                        return null;
                    case 'r':
                        if (name is [_, 'o', 'w', _, 'r', 'e', 's', 'i', 'z', 'e'])
                        {
                            return CssValueKeyword.RowResize;
                        }

                        return null;
                    case 'u':
                        if (name is [_, 's', 'e', _, 's', 'c', 'r', 'i', 'p', 't'])
                        {
                            return CssValueKeyword.UseScript;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'a':
                switch (name[0])
                {
                    case 'a':
                        if (name is [_, 'q', 'u', _, 'm', 'a', 'r', 'i', 'n', 'e'])
                        {
                            return CssValueKeyword.Aquamarine;
                        }

                        return null;
                    case 'b':
                        if (name is [_, 'r', 'e', _, 'k', '-', 'w', 'o', 'r', 'd'])
                        {
                            return CssValueKeyword.BreakWord;
                        }

                        return null;
                    case 'p':
                        if (name is [_, 'a', 'p', _, 'y', 'a', 'w', 'h', 'i', 'p'])
                        {
                            return CssValueKeyword.Papayawhip;
                        }

                        return null;
                    case 'u':
                        if (name is [_, 'n', 's', _, 'f', 'e', '-', 'u', 'r', 'l'])
                        {
                            return CssValueKeyword.UnsafeUrl;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'c':
                switch (name[6])
                {
                    case 'a':
                        if (name is ['b', 'l', 'o', _, 'k', '-', _, 'x', 'i', 's'])
                        {
                            return CssValueKeyword.BlockAxis;
                        }

                        return null;
                    case 's':
                        if (name is ['b', 'l', 'o', _, 'k', '-', _, 'i', 'z', 'e'])
                        {
                            return CssValueKeyword.BlockSize;
                        }

                        return null;
                    case 'z':
                        if (name is ['p', 'i', 'n', _, 'h', '-', _, 'o', 'o', 'm'])
                        {
                            return CssValueKeyword.PinchZoom;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'd':
                switch (name[7])
                {
                    case 'b':
                        if (name is ['b', 'o', 'r', _, 'e', 'r', '-', _, 'o', 'x'])
                        {
                            return CssValueKeyword.BorderBox;
                        }

                        return null;
                    case 'd':
                        if (name is ['g', 'r', 'i', _, '-', 'o', 'r', _, 'e', 'r'])
                        {
                            return CssValueKeyword.GridOrder;
                        }

                        return null;
                    case 'e':
                        if (name is ['w', 'i', 'n', _, 'o', 'w', 't', _, 'x', 't'])
                        {
                            return CssValueKeyword.Windowtext;
                        }

                        return null;
                    case 'g':
                        if (name is ['h', 'a', 'r', _, '-', 'l', 'i', _, 'h', 't'])
                        {
                            return CssValueKeyword.HardLight;
                        }

                        return null;
                    case 'i':
                        if (name is ['r', 'e', 'a', _, '-', 'w', 'r', _, 't', 'e'])
                        {
                            return CssValueKeyword.ReadWrite;
                        }

                        return null;
                    case 'l':
                        if (name is ['p', 'o', 'w', _, 'e', 'r', 'b', _, 'u', 'e'])
                        {
                            return CssValueKeyword.Powderblue;
                        }

                        return null;
                    case 'n':
                        if (name is ['g', 'r', 'i', _, '-', 'l', 'a', _, 'e', 's'])
                        {
                            return CssValueKeyword.GridLanes;
                        }

                        return null;
                    case 'o':
                        if (name is ['s', 'a', 'n', _, 'y', 'b', 'r', _, 'w', 'n'])
                        {
                            return CssValueKeyword.Sandybrown;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'e':
                switch (name[0])
                {
                    case 'a':
                        if (name is [_, 'f', 't', _, 'r', '-', 'e', 'd', 'g', 'e'])
                        {
                            return CssValueKeyword.AfterEdge;
                        }

                        return null;
                    case 'b':
                        if (name is [_, 'l', 'u', _, 'v', 'i', 'o', 'l', 'e', 't'])
                        {
                            return CssValueKeyword.Blueviolet;
                        }

                        return null;
                    case 'i':
                        if (name is [_, 'n', 't', _, 'r', '-', 'w', 'o', 'r', 'd'])
                        {
                            return CssValueKeyword.InterWord;
                        }

                        return null;
                    case 'r':
                        if (name is [_, 'e', 's', _, 't', '-', 's', 'i', 'z', 'e'])
                        {
                            return CssValueKeyword.ResetSize;
                        }

                        return null;
                    case 't':
                        if (name is [_, 'h', 'r', _, 'e', 'd', 'f', 'a', 'c', 'e'])
                        {
                            return CssValueKeyword.Threedface;
                        }

                        return null;
                    case 'u':
                        if (name is [_, 'n', 'd', _, 'r', 's', 'c', 'o', 'r', 'e'])
                        {
                            return CssValueKeyword.Underscore;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'f':
                switch (name[5])
                {
                    case 'b':
                        if (name is ['s', 'e', 'l', _, '-', _, 'l', 'o', 'c', 'k'])
                        {
                            return CssValueKeyword.SelfBlock;
                        }

                        return null;
                    case 'r':
                        if (name is ['d', 'i', 'f', _, 'e', _, 'e', 'n', 'c', 'e'])
                        {
                            return CssValueKeyword.Difference;
                        }

                        return null;
                    case 's':
                        if (name is ['s', 'e', 'l', _, '-', _, 't', 'a', 'r', 't'])
                        {
                            return CssValueKeyword.SelfStart;
                        }

                        return null;
                    case 'x':
                        if (name is ['s', 'e', 'l', _, '-', _, '-', 'e', 'n', 'd'])
                        {
                            return CssValueKeyword.SelfXEnd;
                        }

                        return null;
                    case 'y':
                        if (name is ['s', 'e', 'l', _, '-', _, '-', 'e', 'n', 'd'])
                        {
                            return CssValueKeyword.SelfYEnd;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'g':
                switch (name[0])
                {
                    case 'b':
                        if (name is [_, 'r', 'i', _, 'h', 't', 'n', 'e', 's', 's'])
                        {
                            return CssValueKeyword.Brightness;
                        }

                        return null;
                    case 'd':
                        if (name is [_, 'o', 'd', _, 'e', 'r', 'b', 'l', 'u', 'e'])
                        {
                            return CssValueKeyword.Dodgerblue;
                        }

                        return null;
                    case 'm':
                        if (name is [_, 'a', 'r', _, 'i', 'n', '-', 'b', 'o', 'x'])
                        {
                            return CssValueKeyword.MarginBox;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'h':
                switch (name[5])
                {
                    case '-':
                        if (name is ['l', 'i', 'g', _, 't', _, 'd', 'a', 'r', 'k'])
                        {
                            return CssValueKeyword.LightDark;
                        }

                        return null;
                    case 'b':
                        if (name is ['a', 'l', 'p', _, 'a', _, 'e', 't', 'i', 'c'])
                        {
                            return CssValueKeyword.Alphabetic;
                        }

                        return null;
                    case 'c':
                        if (name is ['l', 'i', 'g', _, 't', _, 'o', 'r', 'a', 'l'])
                        {
                            return CssValueKeyword.Lightcoral;
                        }

                        return null;
                    case 'e':
                        if (name is ['b', 'o', 't', _, '-', _, 'd', 'g', 'e', 's'])
                        {
                            return CssValueKeyword.BothEdges;
                        }

                        return null;
                    case 'g':
                        if (name is ['l', 'i', 'g', _, 't', _, 'r', 'e', 'e', 'n'])
                        {
                            return CssValueKeyword.Lightgreen;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'i':
                switch (name[2])
                {
                    case 'd':
                        if (name is ['m', 'e', _, _, 'u', 'm', 'b', 'l', 'u', 'e'])
                        {
                            return CssValueKeyword.Mediumblue;
                        }

                        return null;
                    case 'l':
                        if (name is ['i', 'n', _, _, 'n', 'e', '-', 'e', 'n', 'd'])
                        {
                            return CssValueKeyword.InlineEnd;
                        }

                        return null;
                    case 'm':
                        if (name is ['l', 'u', _, _, 'n', 'o', 's', 'i', 't', 'y'])
                        {
                            return CssValueKeyword.Luminosity;
                        }

                        return null;
                    case 'n':
                        if (name is ['m', 'i', _, _, 'm', 'a', 'l', '-', 'u', 'i'])
                        {
                            return CssValueKeyword.MinimalUi;
                        }

                        return null;
                    case 'o':
                        if (name is ['a', 'v', _, _, 'd', '-', 'p', 'a', 'g', 'e'])
                        {
                            return CssValueKeyword.AvoidPage;
                        }

                        return null;
                    case 'p':
                        if (name is ['c', 'a', _, _, 't', 'a', 'l', 'i', 'z', 'e'])
                        {
                            return CssValueKeyword.Capitalize;
                        }

                        return null;
                    case 'r':
                        switch (name[0])
                        {
                            case 'h':
                                if (name is [_, 'o', _, _, 'z', 'o', 'n', 't', 'a', 'l'])
                                {
                                    return CssValueKeyword.Horizontal;
                                }

                                return null;
                            case 'v':
                                if (name is [_, 'a', _, _, 'a', 't', 'i', 'o', 'n', 's'])
                                {
                                    return CssValueKeyword.Variations;
                                }

                                return null;
                            default:
                                return null;
                        }
                    case 't':
                        if (name is ['a', 'c', _, _, 'v', 'e', 't', 'e', 'x', 't'])
                        {
                            return CssValueKeyword.Activetext;
                        }

                        return null;
                    case 'v':
                        if (name is ['n', 'a', _, _, 'g', 'a', 't', 'i', 'o', 'n'])
                        {
                            return CssValueKeyword.Navigation;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'k':
                switch (name[7])
                {
                    case 'h':
                        if (name is ['d', 'a', 'r', _, 'o', 'r', 'c', _, 'i', 'd'])
                        {
                            return CssValueKeyword.Darkorchid;
                        }

                        return null;
                    case 'l':
                        if (name is ['d', 'a', 'r', _, 'v', 'i', 'o', _, 'e', 't'])
                        {
                            return CssValueKeyword.Darkviolet;
                        }

                        return null;
                    case 'm':
                        if (name is ['d', 'a', 'r', _, 's', 'a', 'l', _, 'o', 'n'])
                        {
                            return CssValueKeyword.Darksalmon;
                        }

                        return null;
                    case 'n':
                        if (name is ['d', 'a', 'r', _, 'o', 'r', 'a', _, 'g', 'e'])
                        {
                            return CssValueKeyword.Darkorange;
                        }

                        return null;
                    case 'u':
                        if (name is ['b', 'a', 'c', _, 'g', 'r', 'o', _, 'n', 'd'])
                        {
                            return CssValueKeyword.Background;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'l':
                switch (name[8])
                {
                    case 'e':
                        if (name is ['f', 'u', 'l', _, 's', 'c', 'r', 'e', _, 'n'])
                        {
                            return CssValueKeyword.Fullscreen;
                        }

                        return null;
                    case 'l':
                        if (name is ['t', 'a', 'b', _, 'e', '-', 'c', 'e', _, 'l'])
                        {
                            return CssValueKeyword.TableCell;
                        }

                        return null;
                    case 'o':
                        if (name is ['c', 'o', 'l', _, 'e', 'c', 't', 'i', _, 'n'])
                        {
                            return CssValueKeyword.Collection;
                        }

                        return null;
                    case 'p':
                        if (name is ['s', 'm', 'a', _, 'l', '-', 'c', 'a', _, 's'])
                        {
                            return CssValueKeyword.SmallCaps;
                        }

                        return null;
                    case 't':
                        if (name is ['f', 'u', 'l', _, '-', 'w', 'i', 'd', _, 'h'])
                        {
                            return CssValueKeyword.FullWidth;
                        }

                        return null;
                    case 'w':
                        if (name is ['s', 'c', 'a', _, 'e', '-', 'd', 'o', _, 'n'])
                        {
                            return CssValueKeyword.ScaleDown;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'm':
                switch (name[0])
                {
                    case 'f':
                        if (name is [_, 'r', 'o', _, '-', 'i', 'm', 'a', 'g', 'e'])
                        {
                            return CssValueKeyword.FromImage;
                        }

                        return null;
                    case 't':
                        if (name is [_, 'r', 'i', _, '-', 's', 't', 'a', 'r', 't'])
                        {
                            return CssValueKeyword.TrimStart;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'n':
                switch (name[5])
                {
                    case 'a':
                        if (name is ['s', 't', 'a', _, 'd', _, 'l', 'o', 'n', 'e'])
                        {
                            return CssValueKeyword.Standalone;
                        }

                        return null;
                    case 'l':
                        switch (name[9])
                        {
                            case 'x':
                                if (name is ['t', 'r', 'a', _, 's', _, 'a', 't', 'e', _])
                                {
                                    return CssValueKeyword.TranslateX;
                                }

                                return null;
                            case 'y':
                                if (name is ['t', 'r', 'a', _, 's', _, 'a', 't', 'e', _])
                                {
                                    return CssValueKeyword.TranslateY;
                                }

                                return null;
                            case 'z':
                                if (name is ['t', 'r', 'a', _, 's', _, 'a', 't', 'e', _])
                                {
                                    return CssValueKeyword.TranslateZ;
                                }

                                return null;
                            default:
                                return null;
                        }
                    case 'q':
                        if (name is ['o', 'p', 'e', _, '-', _, 'u', 'o', 't', 'e'])
                        {
                            return CssValueKeyword.OpenQuote;
                        }

                        return null;
                    case 'r':
                        if (name is ['s', 'p', 'a', _, '-', _, 'i', 'g', 'h', 't'])
                        {
                            return CssValueKeyword.SpanRight;
                        }

                        return null;
                    case 's':
                        if (name is ['s', 'p', 'a', _, '-', _, 't', 'a', 'r', 't'])
                        {
                            return CssValueKeyword.SpanStart;
                        }

                        return null;
                    case 'x':
                        if (name is ['s', 'p', 'a', _, '-', _, '-', 'e', 'n', 'd'])
                        {
                            return CssValueKeyword.SpanXEnd;
                        }

                        return null;
                    case 'y':
                        if (name is ['s', 'p', 'a', _, '-', _, '-', 'e', 'n', 'd'])
                        {
                            return CssValueKeyword.SpanYEnd;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'o':
                switch (name[6])
                {
                    case '-':
                        if (name is ['s', 't', 'r', _, 'k', 'e', _, 'b', 'o', 'x'])
                        {
                            return CssValueKeyword.StrokeBox;
                        }

                        return null;
                    case 'b':
                        if (name is ['c', 'o', 'l', _, 'r', '-', _, 'u', 'r', 'n'])
                        {
                            return CssValueKeyword.ColorBurn;
                        }

                        return null;
                    case 'c':
                        if (name is ['c', 'o', 'l', _, 'r', '-', _, 'b', 'd', 't'])
                        {
                            return CssValueKeyword.ColorCbdt;
                        }

                        return null;
                    case 's':
                        switch (name[7])
                        {
                            case 'b':
                                if (name is ['c', 'o', 'l', _, 'r', '-', _, _, 'i', 'x'])
                                {
                                    return CssValueKeyword.ColorSbix;
                                }

                                return null;
                            case 't':
                                if (name is ['c', 'o', 'l', _, 'r', '-', _, _, 'o', 'p'])
                                {
                                    return CssValueKeyword.ColorStop;
                                }

                                return null;
                            default:
                                return null;
                        }
                    case 't':
                        if (name is ['a', 'n', 'n', _, 't', 'a', _, 'i', 'o', 'n'])
                        {
                            return CssValueKeyword.Annotation;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'p':
                switch (name[0])
                {
                    case 'd':
                        if (name is [_, 'i', 's', _, 'l', 'a', 'y', '-', 'p', '3'])
                        {
                            return CssValueKeyword.DisplayP3;
                        }

                        return null;
                    case 'f':
                        switch (name[5])
                        {
                            case 'b':
                                if (name is [_, 'l', 'i', _, '-', _, 'l', 'o', 'c', 'k'])
                                {
                                    return CssValueKeyword.FlipBlock;
                                }

                                return null;
                            case 's':
                                if (name is [_, 'l', 'i', _, '-', _, 't', 'a', 'r', 't'])
                                {
                                    return CssValueKeyword.FlipStart;
                                }

                                return null;
                            default:
                                return null;
                        }
                    case 'j':
                        if (name is [_, 'u', 'm', _, '-', 's', 't', 'a', 'r', 't'])
                        {
                            return CssValueKeyword.JumpStart;
                        }

                        return null;
                    case 's':
                        switch (name[1])
                        {
                            case 'i':
                                if (name is [_, _, 'm', _, 'l', 'i', 'f', 'i', 'e', 'd'])
                                {
                                    return CssValueKeyword.Simplified;
                                }

                                return null;
                            case 't':
                                if (name is [_, _, 'e', _, '-', 's', 't', 'a', 'r', 't'])
                                {
                                    return CssValueKeyword.StepStart;
                                }

                                return null;
                            default:
                                return null;
                        }
                    default:
                        return null;
                }
            case 'r':
                switch (name[0])
                {
                    case 'c':
                        if (name is [_, 'h', 'a', _, 't', 'r', 'e', 'u', 's', 'e'])
                        {
                            return CssValueKeyword.Chartreuse;
                        }

                        return null;
                    case 'd':
                        if (name is [_, 'e', 'c', _, 'e', 'a', 's', 'i', 'n', 'g'])
                        {
                            return CssValueKeyword.Decreasing;
                        }

                        return null;
                    case 'f':
                        if (name is [_, 'a', 'b', _, 'i', 'c', 'a', 't', 'e', 'd'])
                        {
                            return CssValueKeyword.Fabricated;
                        }

                        return null;
                    case 'i':
                        if (name is [_, 'n', 'c', _, 'e', 'a', 's', 'i', 'n', 'g'])
                        {
                            return CssValueKeyword.Increasing;
                        }

                        return null;
                    case 's':
                        if (name is [_, 'o', 'u', _, 'c', 'e', '-', 'o', 'u', 't'])
                        {
                            return CssValueKeyword.SourceOut;
                        }

                        return null;
                    default:
                        return null;
                }
            case 's':
                switch (name[4])
                {
                    case '-':
                        if (name is ['s', 'a', 'n', _, _, 's', 'e', 'r', 'i', 'f'])
                        {
                            return CssValueKeyword.SansSerif;
                        }

                        return null;
                    case 'i':
                        if (name is ['c', 'o', 'n', _, _, 's', 't', 'e', 'n', 't'])
                        {
                            return CssValueKeyword.Consistent;
                        }

                        return null;
                    case 'p':
                        if (name is ['c', 'r', 'i', _, _, 'e', 'd', 'g', 'e', 's'])
                        {
                            return CssValueKeyword.Crispedges;
                        }

                        return null;
                    case 's':
                        if (name is ['c', 'r', 'o', _, _, '-', 'f', 'a', 'd', 'e'])
                        {
                            return CssValueKeyword.CrossFade;
                        }

                        return null;
                    case 't':
                        if (name is ['g', 'h', 'o', _, _, 'w', 'h', 'i', 't', 'e'])
                        {
                            return CssValueKeyword.Ghostwhite;
                        }

                        return null;
                    default:
                        return null;
                }
            case 't':
                switch (name[6])
                {
                    case '-':
                        if (name is ['s', 't', 'a', _, 'u', 's', _, 'b', 'a', 'r'])
                        {
                            return CssValueKeyword.StatusBar;
                        }

                        return null;
                    case 'b':
                        if (name is ['d', 'i', 's', _, 'r', 'i', _, 'u', 't', 'e'])
                        {
                            return CssValueKeyword.Distribute;
                        }

                        return null;
                    case 'f':
                        if (name is ['b', 'u', 't', _, 'o', 'n', _, 'a', 'c', 'e'])
                        {
                            return CssValueKeyword.Buttonface;
                        }

                        return null;
                    case 'i':
                        switch (name[0])
                        {
                            case 'm':
                                if (name is [_, 'o', 's', _, '-', 'w', _, 'd', 't', 'h'])
                                {
                                    return CssValueKeyword.MostWidth;
                                }

                                return null;
                            case 's':
                                if (name is [_, 'o', 'f', _, '-', 'l', _, 'g', 'h', 't'])
                                {
                                    return CssValueKeyword.SoftLight;
                                }

                                return null;
                            default:
                                return null;
                        }
                    case 'm':
                        if (name is ['w', 'h', 'i', _, 'e', 's', _, 'o', 'k', 'e'])
                        {
                            return CssValueKeyword.Whitesmoke;
                        }

                        return null;
                    case 't':
                        switch (name[0])
                        {
                            case 'b':
                                if (name is [_, 'u', 't', _, 'o', 'n', _, 'e', 'x', 't'])
                                {
                                    return CssValueKeyword.Buttontext;
                                }

                                return null;
                            case 'c':
                                if (name is [_, 'o', 'n', _, 'e', 'x', _, 'u', 'a', 'l'])
                                {
                                    return CssValueKeyword.Contextual;
                                }

                                return null;
                            default:
                                return null;
                        }
                    case 'u':
                        if (name is ['c', 'o', 'n', _, 'i', 'n', _, 'o', 'u', 's'])
                        {
                            return CssValueKeyword.Continuous;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'u':
                switch (name[0])
                {
                    case 'a':
                        if (name is [_, 'c', 'c', _, 'm', 'u', 'l', 'a', 't', 'e'])
                        {
                            return CssValueKeyword.Accumulate;
                        }

                        return null;
                    case 's':
                        if (name is [_, 'a', 't', _, 'r', 'a', 't', 'i', 'o', 'n'])
                        {
                            return CssValueKeyword.Saturation;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'v':
                if (name is ['c', 'a', 'n', _, 'a', 's', 't', 'e', 'x', 't'])
                {
                    return CssValueKeyword.Canvastext;
                }

                return null;
            case 'w':
                if (name is ['f', 'l', 'o', _, '-', 's', 't', 'a', 'r', 't'])
                {
                    return CssValueKeyword.FlowStart;
                }

                return null;
            case 'x':
                if (name is ['f', 'l', 'e', _, '-', 's', 't', 'a', 'r', 't'])
                {
                    return CssValueKeyword.FlexStart;
                }

                return null;
            case 'y':
                if (name is ['p', 'l', 'a', _, '-', 'p', 'a', 'u', 's', 'e'])
                {
                    return CssValueKeyword.PlayPause;
                }

                return null;
            default:
                return null;
        }
    }

    private static CssValueKeyword? FindWithLength11(ReadOnlySpan<char> name)
    {
        switch (name[5])
        {
            case '-':
                switch (name[6])
                {
                    case 'd':
                        if (name is ['c', 'o', 'l', 'o', 'r', _, _, 'o', 'd', 'g', 'e'])
                        {
                            return CssValueKeyword.ColorDodge;
                        }

                        return null;
                    case 'e':
                        if (name is ['c', 'r', 'i', 's', 'p', _, _, 'd', 'g', 'e', 's'])
                        {
                            return CssValueKeyword.CrispEdges;
                        }

                        return null;
                    case 'f':
                        if (name is ['s', 'p', 'a', 'c', 'e', _, _, 'i', 'r', 's', 't'])
                        {
                            return CssValueKeyword.SpaceFirst;
                        }

                        return null;
                    case 'q':
                        if (name is ['c', 'l', 'o', 's', 'e', _, _, 'u', 'o', 't', 'e'])
                        {
                            return CssValueKeyword.CloseQuote;
                        }

                        return null;
                    case 's':
                        if (name is ['b', 'l', 'o', 'c', 'k', _, _, 't', 'a', 'r', 't'])
                        {
                            return CssValueKeyword.BlockStart;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'a':
                switch (name[10])
                {
                    case 'a':
                        if (name is ['d', 'a', 'r', 'k', 'm', _, 'g', 'e', 'n', 't', _])
                        {
                            return CssValueKeyword.Darkmagenta;
                        }

                        return null;
                    case 'l':
                        if (name is ['s', 'i', 'd', 'e', 'w', _, 'y', 's', '-', 'r', _])
                        {
                            return CssValueKeyword.SidewaysRl;
                        }

                        return null;
                    case 'n':
                        if (name is ['u', 'r', 'l', '-', 'p', _, 't', 't', 'e', 'r', _])
                        {
                            return CssValueKeyword.UrlPattern;
                        }

                        return null;
                    case 'r':
                        if (name is ['s', 'i', 'd', 'e', 'w', _, 'y', 's', '-', 'l', _])
                        {
                            return CssValueKeyword.SidewaysLr;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'b':
                switch (name[0])
                {
                    case 'b':
                        if (name is [_, 'a', 'c', 'k', '-', _, 'u', 't', 't', 'o', 'n'])
                        {
                            return CssValueKeyword.BackButton;
                        }

                        return null;
                    case 's':
                        if (name is [_, 'p', 'a', 'n', '-', _, 'o', 't', 't', 'o', 'm'])
                        {
                            return CssValueKeyword.SpanBottom;
                        }

                        return null;
                    case 't':
                        if (name is [_, 'e', 'x', 't', '-', _, 'o', 't', 't', 'o', 'm'])
                        {
                            return CssValueKeyword.TextBottom;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'c':
                switch (name[9])
                {
                    case 'l':
                        if (name is ['v', 'e', 'r', 't', 'i', _, 'a', 'l', '-', _, 'r'])
                        {
                            return CssValueKeyword.VerticalLr;
                        }

                        return null;
                    case 'r':
                        if (name is ['v', 'e', 'r', 't', 'i', _, 'a', 'l', '-', _, 'l'])
                        {
                            return CssValueKeyword.VerticalRl;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'e':
                switch (name[9])
                {
                    case 'e':
                        switch (name[0])
                        {
                            case 'i':
                                if (name is [_, 'n', 'l', 'i', 'n', _, '-', 'f', 'l', _, 'x'])
                                {
                                    return CssValueKeyword.InlineFlex;
                                }

                                return null;
                            case 's':
                                if (name is [_, 'o', 'u', 'r', 'c', _, '-', 'o', 'v', _, 'r'])
                                {
                                    return CssValueKeyword.SourceOver;
                                }

                                return null;
                            default:
                                return null;
                        }
                    case 'f':
                        if (name is ['r', 'o', 't', 'a', 't', _, '-', 'l', 'e', _, 't'])
                        {
                            return CssValueKeyword.RotateLeft;
                        }

                        return null;
                    case 'g':
                        if (name is ['b', 'e', 'f', 'o', 'r', _, '-', 'e', 'd', _, 'e'])
                        {
                            return CssValueKeyword.BeforeEdge;
                        }

                        return null;
                    case 'i':
                        switch (name[7])
                        {
                            case 'a':
                                if (name is ['i', 'n', 'l', 'i', 'n', _, '-', _, 'x', _, 's'])
                                {
                                    return CssValueKeyword.InlineAxis;
                                }

                                return null;
                            case 'g':
                                if (name is ['i', 'n', 'l', 'i', 'n', _, '-', _, 'r', _, 'd'])
                                {
                                    return CssValueKeyword.InlineGrid;
                                }

                                return null;
                            default:
                                return null;
                        }
                    case 'o':
                        switch (name[0])
                        {
                            case 'n':
                                if (name is [_, 'o', '-', 'o', 'v', _, 'r', 'f', 'l', _, 'w'])
                                {
                                    return CssValueKeyword.NoOverflow;
                                }

                                return null;
                            case 's':
                                if (name is [_, 'o', 'u', 'r', 'c', _, '-', 'a', 't', _, 'p'])
                                {
                                    return CssValueKeyword.SourceAtop;
                                }

                                return null;
                            default:
                                return null;
                        }
                    case 'p':
                        if (name is ['p', 'e', 't', 'i', 't', _, '-', 'c', 'a', _, 's'])
                        {
                            return CssValueKeyword.PetiteCaps;
                        }

                        return null;
                    case 's':
                        if (name is ['r', 'o', 'w', '-', 'r', _, 'v', 'e', 'r', _, 'e'])
                        {
                            return CssValueKeyword.RowReverse;
                        }

                        return null;
                    case 'v':
                        switch (name[1])
                        {
                            case 'e':
                                if (name is ['p', _, 'r', 's', 'p', _, 'c', 't', 'i', _, 'e'])
                                {
                                    return CssValueKeyword.Perspective;
                                }

                                return null;
                            case 'r':
                                if (name is ['p', _, 'o', 'g', 'r', _, 's', 's', 'i', _, 'e'])
                                {
                                    return CssValueKeyword.Progressive;
                                }

                                return null;
                            default:
                                return null;
                        }
                    case 'w':
                        if (name is ['s', 'a', 'd', 'd', 'l', _, 'b', 'r', 'o', _, 'n'])
                        {
                            return CssValueKeyword.Saddlebrown;
                        }

                        return null;
                    case 'x':
                        if (name is ['v', 'i', 's', 'i', 't', _, 'd', 't', 'e', _, 't'])
                        {
                            return CssValueKeyword.Visitedtext;
                        }

                        return null;
                    case 'z':
                        if (name is ['i', 'n', 'l', 'i', 'n', _, '-', 's', 'i', _, 'e'])
                        {
                            return CssValueKeyword.InlineSize;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'f':
                switch (name[0])
                {
                    case 'f':
                        if (name is [_, 'o', 'n', 't', '-', _, 'o', 'r', 'm', 'a', 't'])
                        {
                            return CssValueKeyword.FontFormat;
                        }

                        return null;
                    case 'n':
                        if (name is [_, 'o', '-', 'r', 'e', _, 'e', 'r', 'r', 'e', 'r'])
                        {
                            return CssValueKeyword.NoReferrer;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'g':
                switch (name[0])
                {
                    case 'l':
                        if (name is [_, 'i', 'n', 'i', 'n', _, '-', 'n', 'u', 'm', 's'])
                        {
                            return CssValueKeyword.LiningNums;
                        }

                        return null;
                    case 'm':
                        if (name is [_, 'e', 's', 's', 'a', _, 'e', '-', 'b', 'o', 'x'])
                        {
                            return CssValueKeyword.MessageBox;
                        }

                        return null;
                    case 's':
                        if (name is [_, 'p', 'r', 'i', 'n', _, 'g', 'r', 'e', 'e', 'n'])
                        {
                            return CssValueKeyword.Springgreen;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'h':
                switch (name[0])
                {
                    case 'm':
                        if (name is [_, 'o', 's', 't', '-', _, 'e', 'i', 'g', 'h', 't'])
                        {
                            return CssValueKeyword.MostHeight;
                        }

                        return null;
                    case 's':
                        if (name is [_, 'e', 'a', 'r', 'c', _, 'f', 'i', 'e', 'l', 'd'])
                        {
                            return CssValueKeyword.Searchfield;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'i':
                switch (name[0])
                {
                    case '-':
                        if (name is [_, 'w', 'e', 'b', 'k', _, 't', '-', 'b', 'o', 'x'])
                        {
                            return CssValueKeyword.WebkitBox;
                        }

                        return null;
                    case 'e':
                        if (name is [_, 'a', 's', 'e', '-', _, 'n', '-', 'o', 'u', 't'])
                        {
                            return CssValueKeyword.EaseInOut;
                        }

                        return null;
                    case 'f':
                        if (name is [_, 'l', 'i', 'p', '-', _, 'n', 'l', 'i', 'n', 'e'])
                        {
                            return CssValueKeyword.FlipInline;
                        }

                        return null;
                    case 's':
                        if (name is [_, 'e', 'l', 'f', '-', _, 'n', 'l', 'i', 'n', 'e'])
                        {
                            return CssValueKeyword.SelfInline;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'k':
                if (name is ['d', 'e', 'e', 'p', 's', _, 'y', 'b', 'l', 'u', 'e'])
                {
                    return CssValueKeyword.Deepskyblue;
                }

                return null;
            case 'l':
                switch (name[7])
                {
                    case 'a':
                        if (name is ['a', 'n', 't', 'i', 'a', _, 'i', _, 's', 'e', 'd'])
                        {
                            return CssValueKeyword.Antialiased;
                        }

                        return null;
                    case 'f':
                        if (name is ['v', 'i', 's', 'i', 'b', _, 'e', _, 'i', 'l', 'l'])
                        {
                            return CssValueKeyword.Visiblefill;
                        }

                        return null;
                    case 'h':
                        if (name is ['f', 'l', 'o', 'r', 'a', _, 'w', _, 'i', 't', 'e'])
                        {
                            return CssValueKeyword.Floralwhite;
                        }

                        return null;
                    case 'n':
                        if (name is ['s', 'r', 'g', 'b', '-', _, 'i', _, 'e', 'a', 'r'])
                        {
                            return CssValueKeyword.SrgbLinear;
                        }

                        return null;
                    case 'o':
                        if (name is ['n', 'o', 't', '-', 'a', _, 'l', _, 'w', 'e', 'd'])
                        {
                            return CssValueKeyword.NotAllowed;
                        }

                        return null;
                    case 'p':
                        if (name is ['n', 'o', '-', 'e', 'l', _, 'i', _, 's', 'i', 's'])
                        {
                            return CssValueKeyword.NoEllipsis;
                        }

                        return null;
                    case 't':
                        if (name is ['t', 'r', 'a', 'n', 's', _, 'a', _, 'e', '3', 'd'])
                        {
                            return CssValueKeyword.Translate3d;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'm':
                if (name is ['i', 'n', 'c', 'r', 'e', _, 'e', 'n', 't', 'a', 'l'])
                {
                    return CssValueKeyword.Incremental;
                }

                return null;
            case 'n':
                switch (name[0])
                {
                    case 'c':
                        if (name is [_, 'o', 'n', 't', 'e', _, 't', '-', 'b', 'o', 'x'])
                        {
                            return CssValueKeyword.ContentBox;
                        }

                        return null;
                    case 'p':
                        if (name is [_, 'a', 'd', 'd', 'i', _, 'g', '-', 'b', 'o', 'x'])
                        {
                            return CssValueKeyword.PaddingBox;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'o':
                switch (name[2])
                {
                    case 'm':
                        if (name is ['s', 'a', _, 'e', '-', _, 'r', 'i', 'g', 'i', 'n'])
                        {
                            return CssValueKeyword.SameOrigin;
                        }

                        return null;
                    case 'n':
                        if (name is ['m', 'i', _, '-', 'c', _, 'n', 't', 'e', 'n', 't'])
                        {
                            return CssValueKeyword.MinContent;
                        }

                        return null;
                    case 'p':
                        if (name is ['c', 'a', _, 't', 'i', _, 'n', 't', 'e', 'x', 't'])
                        {
                            return CssValueKeyword.Captiontext;
                        }

                        return null;
                    case 't':
                        if (name is ['f', 'i', _, '-', 'c', _, 'n', 't', 'e', 'n', 't'])
                        {
                            return CssValueKeyword.FitContent;
                        }

                        return null;
                    case 'v':
                        if (name is ['n', 'a', _, 'a', 'j', _, 'w', 'h', 'i', 't', 'e'])
                        {
                            return CssValueKeyword.Navajowhite;
                        }

                        return null;
                    case 'x':
                        if (name is ['m', 'a', _, '-', 'c', _, 'n', 't', 'e', 'n', 't'])
                        {
                            return CssValueKeyword.MaxContent;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'p':
                switch (name[0])
                {
                    case 'a':
                        if (name is [_, 'u', 't', 'o', '-', _, 'h', 'r', 'a', 's', 'e'])
                        {
                            return CssValueKeyword.AutoPhrase;
                        }

                        return null;
                    case 't':
                        if (name is [_, 'r', 'a', 'n', 's', _, 'a', 'r', 'e', 'n', 't'])
                        {
                            return CssValueKeyword.Transparent;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'r':
                switch (name[0])
                {
                    case 'a':
                        if (name is [_, 'n', 'c', 'h', 'o', _, '-', 's', 'i', 'z', 'e'])
                        {
                            return CssValueKeyword.AnchorSize;
                        }

                        return null;
                    case 'b':
                        if (name is [_, 'o', 'r', 'd', 'e', _, '-', 'a', 'r', 'e', 'a'])
                        {
                            return CssValueKeyword.BorderArea;
                        }

                        return null;
                    case 'c':
                        if (name is [_, 'o', 'n', 's', 't', _, 'a', 'i', 'n', 'e', 'd'])
                        {
                            return CssValueKeyword.Constrained;
                        }

                        return null;
                    case 'i':
                        if (name is [_, 'd', 'e', 'o', 'g', _, 'a', 'p', 'h', 'i', 'c'])
                        {
                            return CssValueKeyword.Ideographic;
                        }

                        return null;
                    case 'n':
                        switch (name[1])
                        {
                            case 'e':
                                if (name is [_, _, 's', 'w', '-', _, 'e', 's', 'i', 'z', 'e'])
                                {
                                    return CssValueKeyword.NeswResize;
                                }

                                return null;
                            case 'w':
                                if (name is [_, _, 's', 'e', '-', _, 'e', 's', 'i', 'z', 'e'])
                                {
                                    return CssValueKeyword.NwseResize;
                                }

                                return null;
                            default:
                                return null;
                        }
                    case 'p':
                        if (name is [_, 'r', 'e', 's', 'e', _, 'v', 'e', '-', '3', 'd'])
                        {
                            return CssValueKeyword.Preserve3d;
                        }

                        return null;
                    default:
                        return null;
                }
            case 's':
                switch (name[0])
                {
                    case 'b':
                        if (name is [_, 'a', 's', 'e', '-', _, 'e', 'l', 'e', 'c', 't'])
                        {
                            return CssValueKeyword.BaseSelect;
                        }

                        return null;
                    case 'd':
                        if (name is [_, 'r', 'o', 'p', '-', _, 'h', 'a', 'd', 'o', 'w'])
                        {
                            return CssValueKeyword.DropShadow;
                        }

                        return null;
                    case 'l':
                        if (name is [_, 'i', 'g', 'h', 't', _, 'a', 'l', 'm', 'o', 'n'])
                        {
                            return CssValueKeyword.Lightsalmon;
                        }

                        return null;
                    default:
                        return null;
                }
            case 't':
                switch (name[0])
                {
                    case 'a':
                        if (name is [_, 'c', 'c', 'e', 'n', _, 'c', 'o', 'l', 'o', 'r'])
                        {
                            return CssValueKeyword.Accentcolor;
                        }

                        return null;
                    case 'f':
                        if (name is [_, 'o', 'r', 'e', 's', _, 'g', 'r', 'e', 'e', 'n'])
                        {
                            return CssValueKeyword.Forestgreen;
                        }

                        return null;
                    case 'p':
                        if (name is [_, 'a', 'l', 'e', 't', _, 'e', '-', 'm', 'i', 'x'])
                        {
                            return CssValueKeyword.PaletteMix;
                        }

                        return null;
                    case 'r':
                        if (name is [_, 'e', 'v', 'e', 'r', _, '-', 'r', 'u', 'l', 'e'])
                        {
                            return CssValueKeyword.RevertRule;
                        }

                        return null;
                    case 't':
                        if (name is [_, 'r', 'a', 'd', 'i', _, 'i', 'o', 'n', 'a', 'l'])
                        {
                            return CssValueKeyword.Traditional;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'v':
                if (name is ['f', 'l', 'e', 'x', '-', _, 'i', 's', 'u', 'a', 'l'])
                {
                    return CssValueKeyword.FlexVisual;
                }

                return null;
            case 'w':
                switch (name[0])
                {
                    case 'w':
                        if (name is [_, 'i', 'n', 'd', 'o', _, 'f', 'r', 'a', 'm', 'e'])
                        {
                            return CssValueKeyword.Windowframe;
                        }

                        return null;
                    case 'y':
                        if (name is [_, 'e', 'l', 'l', 'o', _, 'g', 'r', 'e', 'e', 'n'])
                        {
                            return CssValueKeyword.Yellowgreen;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'y':
                switch (name[0])
                {
                    case 'g':
                        if (name is [_, 'r', 'e', 'e', 'n', _, 'e', 'l', 'l', 'o', 'w'])
                        {
                            return CssValueKeyword.Greenyellow;
                        }

                        return null;
                    case 'l':
                        if (name is [_, 'i', 'g', 'h', 't', _, 'e', 'l', 'l', 'o', 'w'])
                        {
                            return CssValueKeyword.Lightyellow;
                        }

                        return null;
                    default:
                        return null;
                }
            default:
                return null;
        }
    }

    private static CssValueKeyword? FindWithLength12(ReadOnlySpan<char> name)
    {
        switch (name[3])
        {
            case '-':
                if (name is ['p', 'e', 'r', _, 'l', 'i', 'n', 'e', '-', 'a', 'l', 'l'])
                {
                    return CssValueKeyword.PerLineAll;
                }

                return null;
            case 'a':
                switch (name[0])
                {
                    case 'b':
                        if (name is [_, 'r', 'e', _, 'k', '-', 's', 'p', 'a', 'c', 'e', 's'])
                        {
                            return CssValueKeyword.BreakSpaces;
                        }

                        return null;
                    case 'n':
                        if (name is [_, 'o', '-', _, 'u', 't', 'o', 's', 'p', 'a', 'c', 'e'])
                        {
                            return CssValueKeyword.NoAutospace;
                        }

                        return null;
                    case 'r':
                        if (name is [_, 'o', 't', _, 't', 'e', '-', 'r', 'i', 'g', 'h', 't'])
                        {
                            return CssValueKeyword.RotateRight;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'b':
                switch (name[9])
                {
                    case 'a':
                        if (name is ['-', 'w', 'e', _, 'k', 'i', 't', '-', 'c', _, 'l', 'c'])
                        {
                            return CssValueKeyword.WebkitCalc;
                        }

                        return null;
                    case 'e':
                        if (name is ['-', 'w', 'e', _, 'k', 'i', 't', '-', 'l', _, 'f', 't'])
                        {
                            return CssValueKeyword.WebkitLeft;
                        }

                        return null;
                    case 'i':
                        if (name is ['-', 'w', 'e', _, 'k', 'i', 't', '-', 'l', _, 'n', 'k'])
                        {
                            return CssValueKeyword.WebkitLink;
                        }

                        return null;
                    case 'l':
                        if (name is ['-', 'w', 'e', _, 'k', 'i', 't', '-', 'f', _, 'e', 'x'])
                        {
                            return CssValueKeyword.WebkitFlex;
                        }

                        return null;
                    case 'o':
                        if (name is ['-', 'w', 'e', _, 'k', 'i', 't', '-', 'b', _, 'd', 'y'])
                        {
                            return CssValueKeyword.WebkitBody;
                        }

                        return null;
                    case 'r':
                        if (name is ['-', 'w', 'e', _, 'k', 'i', 't', '-', 'g', _, 'a', 'b'])
                        {
                            return CssValueKeyword.WebkitGrab;
                        }

                        return null;
                    case 'u':
                        if (name is ['-', 'w', 'e', _, 'k', 'i', 't', '-', 'a', _, 't', 'o'])
                        {
                            return CssValueKeyword.WebkitAuto;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'c':
                switch (name[6])
                {
                    case 'a':
                        if (name is ['s', 'p', 'a', _, 'e', '-', _, 'r', 'o', 'u', 'n', 'd'])
                        {
                            return CssValueKeyword.SpaceAround;
                        }

                        return null;
                    case 'e':
                        if (name is ['s', 'p', 'a', _, 'e', '-', _, 'v', 'e', 'n', 'l', 'y'])
                        {
                            return CssValueKeyword.SpaceEvenly;
                        }

                        return null;
                    case 'p':
                        if (name is ['m', 'a', 't', _, 'h', '-', _, 'a', 'r', 'e', 'n', 't'])
                        {
                            return CssValueKeyword.MatchParent;
                        }

                        return null;
                    case 's':
                        if (name is ['m', 'a', 't', _, 'h', '-', _, 'o', 'u', 'r', 'c', 'e'])
                        {
                            return CssValueKeyword.MatchSource;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'd':
                if (name is ['g', 'r', 'i', _, '-', 'c', 'o', 'l', 'u', 'm', 'n', 's'])
                {
                    return CssValueKeyword.GridColumns;
                }

                return null;
            case 'e':
                switch (name[2])
                {
                    case 'l':
                        if (name is ['s', 'e', _, _, 'c', 't', 'e', 'd', 'i', 't', 'e', 'm'])
                        {
                            return CssValueKeyword.Selecteditem;
                        }

                        return null;
                    case 'm':
                        if (name is ['n', 'u', _, _, 'r', 'i', 'c', '-', 'o', 'n', 'l', 'y'])
                        {
                            return CssValueKeyword.NumericOnly;
                        }

                        return null;
                    case 'n':
                        if (name is ['l', 'i', _, _, '-', 't', 'h', 'r', 'o', 'u', 'g', 'h'])
                        {
                            return CssValueKeyword.LineThrough;
                        }

                        return null;
                    case 'p':
                        if (name is ['s', 'u', _, _, 'r', 'e', 'l', 'l', 'i', 'p', 's', 'e'])
                        {
                            return CssValueKeyword.Superellipse;
                        }

                        return null;
                    case 'r':
                        if (name is ['t', 'h', _, _, 'e', 'd', 's', 'h', 'a', 'd', 'o', 'w'])
                        {
                            return CssValueKeyword.Threedshadow;
                        }

                        return null;
                    case 't':
                        if (name is ['i', 'n', _, _, 'r', 's', 'e', 'c', 't', 'i', 'o', 'n'])
                        {
                            return CssValueKeyword.Intersection;
                        }

                        return null;
                    case 'v':
                        if (name is ['r', 'e', _, _, 'r', 't', '-', 'l', 'a', 'y', 'e', 'r'])
                        {
                            return CssValueKeyword.RevertLayer;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'f':
                switch (name[5])
                {
                    case 'x':
                        if (name is ['s', 'e', 'l', _, '-', _, '-', 's', 't', 'a', 'r', 't'])
                        {
                            return CssValueKeyword.SelfXStart;
                        }

                        return null;
                    case 'y':
                        if (name is ['s', 'e', 'l', _, '-', _, '-', 's', 't', 'a', 'r', 't'])
                        {
                            return CssValueKeyword.SelfYStart;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'g':
                if (name is ['p', 'r', 'o', _, 'r', 'e', 's', 's', '-', 'b', 'a', 'r'])
                {
                    return CssValueKeyword.ProgressBar;
                }

                return null;
            case 'h':
                switch (name[0])
                {
                    case 'a':
                        if (name is [_, 'n', 'c', _, 'o', 'r', '-', 'v', 'a', 'l', 'i', 'd'])
                        {
                            return CssValueKeyword.AnchorValid;
                        }

                        return null;
                    case 'l':
                        if (name is [_, 'i', 'g', _, 't', 's', 'k', 'y', 'b', 'l', 'u', 'e'])
                        {
                            return CssValueKeyword.Lightskyblue;
                        }

                        return null;
                    case 'm':
                        if (name is [_, 'a', 't', _, 'e', 'm', 'a', 't', 'i', 'c', 'a', 'l'])
                        {
                            return CssValueKeyword.Mathematical;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'i':
                switch (name[7])
                {
                    case 'a':
                        if (name is ['m', 'a', 'n', _, 'p', 'u', 'l', _, 't', 'i', 'o', 'n'])
                        {
                            return CssValueKeyword.Manipulation;
                        }

                        return null;
                    case 'b':
                        if (name is ['i', 'n', 'l', _, 'n', 'e', '-', _, 'l', 'o', 'c', 'k'])
                        {
                            return CssValueKeyword.InlineBlock;
                        }

                        return null;
                    case 'e':
                        if (name is ['c', 'u', 'b', _, 'c', '-', 'b', _, 'z', 'i', 'e', 'r'])
                        {
                            return CssValueKeyword.CubicBezier;
                        }

                        return null;
                    case 'o':
                        switch (name[1])
                        {
                            case 'c':
                                if (name is ['a', _, 't', _, 'v', 'e', 'b', _, 'r', 'd', 'e', 'r'])
                                {
                                    return CssValueKeyword.Activeborder;
                                }

                                return null;
                            case 'v':
                                if (name is ['a', _, 'o', _, 'd', '-', 'c', _, 'l', 'u', 'm', 'n'])
                                {
                                    return CssValueKeyword.AvoidColumn;
                                }

                                return null;
                            default:
                                return null;
                        }
                    case 'r':
                        if (name is ['m', 'e', 'd', _, 'u', 'm', 'o', _, 'c', 'h', 'i', 'd'])
                        {
                            return CssValueKeyword.Mediumorchid;
                        }

                        return null;
                    case 's':
                        if (name is ['i', 'n', 'l', _, 'n', 'e', '-', _, 't', 'a', 'r', 't'])
                        {
                            return CssValueKeyword.InlineStart;
                        }

                        return null;
                    case 't':
                        if (name is ['i', 'n', 'l', _, 'n', 'e', '-', _, 'a', 'b', 'l', 'e'])
                        {
                            return CssValueKeyword.InlineTable;
                        }

                        return null;
                    case 'u':
                        if (name is ['m', 'e', 'd', _, 'u', 'm', 'p', _, 'r', 'p', 'l', 'e'])
                        {
                            return CssValueKeyword.Mediumpurple;
                        }

                        return null;
                    case 'w':
                        if (name is ['a', 'n', 't', _, 'q', 'u', 'e', _, 'h', 'i', 't', 'e'])
                        {
                            return CssValueKeyword.Antiquewhite;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'k':
                if (name is ['d', 'a', 'r', _, 's', 'e', 'a', 'g', 'r', 'e', 'e', 'n'])
                {
                    return CssValueKeyword.Darkseagreen;
                }

                return null;
            case 'l':
                switch (name[2])
                {
                    case 'b':
                        if (name is ['t', 'a', _, _, 'e', '-', 'c', 'o', 'l', 'u', 'm', 'n'])
                        {
                            return CssValueKeyword.TableColumn;
                        }

                        return null;
                    case 'l':
                        if (name is ['f', 'i', _, _, '-', 'r', 'e', 'v', 'e', 'r', 's', 'e'])
                        {
                            return CssValueKeyword.FillReverse;
                        }

                        return null;
                    case 't':
                        if (name is ['t', 'i', _, _, 'i', 'n', 'g', '-', 'c', 'a', 'p', 's'])
                        {
                            return CssValueKeyword.TitlingCaps;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'n':
                switch (name[5])
                {
                    case 'g':
                        if (name is ['m', 'i', 'd', _, 'i', _, 'h', 't', 'b', 'l', 'u', 'e'])
                        {
                            return CssValueKeyword.Midnightblue;
                        }

                        return null;
                    case 'i':
                        if (name is ['b', 'o', 'u', _, 'd', _, 'n', 'g', '-', 'b', 'o', 'x'])
                        {
                            return CssValueKeyword.BoundingBox;
                        }

                        return null;
                    case 'x':
                        if (name is ['s', 'p', 'a', _, '-', _, '-', 's', 't', 'a', 'r', 't'])
                        {
                            return CssValueKeyword.SpanXStart;
                        }

                        return null;
                    case 'y':
                        if (name is ['s', 'p', 'a', _, '-', _, '-', 's', 't', 'a', 'r', 't'])
                        {
                            return CssValueKeyword.SpanYStart;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'o':
                switch (name[11])
                {
                    case '0':
                        if (name is ['c', 'o', 'l', _, 'r', '-', 'c', 'o', 'l', 'r', 'v', _])
                        {
                            return CssValueKeyword.ColorColrv0;
                        }

                        return null;
                    case '1':
                        if (name is ['c', 'o', 'l', _, 'r', '-', 'c', 'o', 'l', 'r', 'v', _])
                        {
                            return CssValueKeyword.ColorColrv1;
                        }

                        return null;
                    case 'e':
                        if (name is ['s', 'c', 'r', _, 'l', 'l', '-', 's', 't', 'a', 't', _])
                        {
                            return CssValueKeyword.ScrollState;
                        }

                        return null;
                    case 'n':
                        if (name is ['l', 'e', 'm', _, 'n', 'c', 'h', 'i', 'f', 'f', 'o', _])
                        {
                            return CssValueKeyword.Lemonchiffon;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'p':
                switch (name[0])
                {
                    case 'p':
                        if (name is [_, 'r', 'o', _, 'h', 'o', 't', 'o', '-', 'r', 'g', 'b'])
                        {
                            return CssValueKeyword.ProphotoRgb;
                        }

                        return null;
                    case 'w':
                        if (name is [_, 'r', 'a', _, '-', 'r', 'e', 'v', 'e', 'r', 's', 'e'])
                        {
                            return CssValueKeyword.WrapReverse;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'r':
                switch (name[0])
                {
                    case 'c':
                        if (name is [_, 'u', 'r', _, 'e', 'n', 't', 'c', 'o', 'l', 'o', 'r'])
                        {
                            return CssValueKeyword.Currentcolor;
                        }

                        return null;
                    case 'o':
                        if (name is [_, 'v', 'e', _, 'l', 'a', 'p', '-', 'j', 'o', 'i', 'n'])
                        {
                            return CssValueKeyword.OverlapJoin;
                        }

                        return null;
                    case 's':
                        if (name is [_, 'o', 'u', _, 'c', 'e', '-', 'o', 'r', 'd', 'e', 'r'])
                        {
                            return CssValueKeyword.SourceOrder;
                        }

                        return null;
                    default:
                        return null;
                }
            case 's':
                switch (name[4])
                {
                    case '-':
                        if (name is ['p', 'l', 'u', _, _, 'l', 'i', 'g', 'h', 't', 'e', 'r'])
                        {
                            return CssValueKeyword.PlusLighter;
                        }

                        return null;
                    case 'e':
                        if (name is ['c', 'l', 'o', _, _, 's', 't', '-', 's', 'i', 'd', 'e'])
                        {
                            return CssValueKeyword.ClosestSide;
                        }

                        return null;
                    case 'h':
                        if (name is ['s', 'l', 'a', _, _, 'e', 'd', '-', 'z', 'e', 'r', 'o'])
                        {
                            return CssValueKeyword.SlashedZero;
                        }

                        return null;
                    case 's':
                        if (name is ['c', 'r', 'o', _, _, '-', 'o', 'r', 'i', 'g', 'i', 'n'])
                        {
                            return CssValueKeyword.CrossOrigin;
                        }

                        return null;
                    default:
                        return null;
                }
            case 't':
                switch (name[8])
                {
                    case '-':
                        if (name is ['f', 'e', 'a', _, 'u', 'r', 'e', 's', _, 'a', 'a', 't'])
                        {
                            return CssValueKeyword.FeaturesAat;
                        }

                        return null;
                    case 'a':
                        if (name is ['b', 'u', 't', _, 'o', 'n', 's', 'h', _, 'd', 'o', 'w'])
                        {
                            return CssValueKeyword.Buttonshadow;
                        }

                        return null;
                    case 'f':
                        if (name is ['c', 'o', 'n', _, 'e', 'x', 't', '-', _, 'i', 'l', 'l'])
                        {
                            return CssValueKeyword.ContextFill;
                        }

                        return null;
                    case 'm':
                        if (name is ['c', 'o', 'n', _, 'e', 'x', 't', '-', _, 'e', 'n', 'u'])
                        {
                            return CssValueKeyword.ContextMenu;
                        }

                        return null;
                    case 'o':
                        if (name is ['i', 'n', 'i', _, 'i', 'a', 'l', '-', _, 'n', 'l', 'y'])
                        {
                            return CssValueKeyword.InitialOnly;
                        }

                        return null;
                    case 'r':
                        if (name is ['b', 'u', 't', _, 'o', 'n', 'b', 'o', _, 'd', 'e', 'r'])
                        {
                            return CssValueKeyword.Buttonborder;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'u':
                if (name is ['t', 'a', 'b', _, 'l', 'a', 'r', '-', 'n', 'u', 'm', 's'])
                {
                    return CssValueKeyword.TabularNums;
                }

                return null;
            case 'w':
                if (name is ['a', 'p', 'p', _, 'o', 'r', 'k', 's', 'p', 'a', 'c', 'e'])
                {
                    return CssValueKeyword.Appworkspace;
                }

                return null;
            default:
                return null;
        }
    }

    private static CssValueKeyword? FindWithLength13(ReadOnlySpan<char> name)
    {
        switch (name[0])
        {
            case '-':
                if (name is [_, 'w', 'e', 'b', 'k', 'i', 't', '-', 'r', 'i', 'g', 'h', 't'])
                {
                    return CssValueKeyword.WebkitRight;
                }

                return null;
            case 'a':
                switch (name[1])
                {
                    case 'c':
                        if (name is [_, _, 't', 'i', 'v', 'e', 'c', 'a', 'p', 't', 'i', 'o', 'n'])
                        {
                            return CssValueKeyword.Activecaption;
                        }

                        return null;
                    case 'n':
                        if (name is [_, _, 'c', 'h', 'o', 'r', '-', 'c', 'e', 'n', 't', 'e', 'r'])
                        {
                            return CssValueKeyword.AnchorCenter;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'b':
                switch (name[1])
                {
                    case 'i':
                        if (name is [_, _, 'd', 'i', '-', 'o', 'v', 'e', 'r', 'r', 'i', 'd', 'e'])
                        {
                            return CssValueKeyword.BidiOverride;
                        }

                        return null;
                    case 'l':
                        if (name is [_, _, 'i', 'n', 'k', '-', 'f', 'e', 'a', 't', 'u', 'r', 'e'])
                        {
                            return CssValueKeyword.BlinkFeature;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'c':
                if (name is [_, 'o', 'n', 't', 'e', 'n', 't', '-', 'w', 'i', 'd', 't', 'h'])
                {
                    return CssValueKeyword.ContentWidth;
                }

                return null;
            case 'd':
                switch (name[11])
                {
                    case 'a':
                        if (name is [_, 'a', 'r', 'k', 's', 'l', 'a', 't', 'e', 'g', 'r', _, 'y'])
                        {
                            return CssValueKeyword.Darkslategray;
                        }

                        return null;
                    case 'e':
                        if (name is [_, 'a', 'r', 'k', 's', 'l', 'a', 't', 'e', 'g', 'r', _, 'y'])
                        {
                            return CssValueKeyword.Darkslategrey;
                        }

                        return null;
                    case 'l':
                        if (name is [_, 'o', 'u', 'b', 'l', 'e', '-', 'c', 'i', 'r', 'c', _, 'e'])
                        {
                            return CssValueKeyword.DoubleCircle;
                        }

                        return null;
                    case 'o':
                        if (name is [_, 'a', 'r', 'k', 'g', 'o', 'l', 'd', 'e', 'n', 'r', _, 'd'])
                        {
                            return CssValueKeyword.Darkgoldenrod;
                        }

                        return null;
                    case 's':
                        if (name is [_, 'a', 'r', 'k', 't', 'u', 'r', 'q', 'u', 'o', 'i', _, 'e'])
                        {
                            return CssValueKeyword.Darkturquoise;
                        }

                        return null;
                    case 'u':
                        if (name is [_, 'a', 'r', 'k', 's', 'l', 'a', 't', 'e', 'b', 'l', _, 'e'])
                        {
                            return CssValueKeyword.Darkslateblue;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'e':
                if (name is [_, 'x', 'i', 't', '-', 'c', 'r', 'o', 's', 's', 'i', 'n', 'g'])
                {
                    return CssValueKeyword.ExitCrossing;
                }

                return null;
            case 'f':
                if (name is [_, 'a', 'r', 't', 'h', 'e', 's', 't', '-', 's', 'i', 'd', 'e'])
                {
                    return CssValueKeyword.FarthestSide;
                }

                return null;
            case 'g':
                if (name is [_, 'r', 'a', 'm', 'm', 'a', 'r', '-', 'e', 'r', 'r', 'o', 'r'])
                {
                    return CssValueKeyword.GrammarError;
                }

                return null;
            case 'h':
                switch (name[1])
                {
                    case 'i':
                        if (name is [_, _, 'g', 'h', 'l', 'i', 'g', 'h', 't', 't', 'e', 'x', 't'])
                        {
                            return CssValueKeyword.Highlighttext;
                        }

                        return null;
                    case 'o':
                        if (name is [_, _, 'r', 'i', 'z', 'o', 'n', 't', 'a', 'l', '-', 't', 'b'])
                        {
                            return CssValueKeyword.HorizontalTb;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'i':
                if (name is [_, 'n', 'l', 'i', 'n', 'e', '-', 'l', 'a', 'y', 'o', 'u', 't'])
                {
                    return CssValueKeyword.InlineLayout;
                }

                return null;
            case 'l':
                switch (name[2])
                {
                    case 'g':
                        if (name is [_, 'i', _, 'h', 't', 's', 'e', 'a', 'g', 'r', 'e', 'e', 'n'])
                        {
                            return CssValueKeyword.Lightseagreen;
                        }

                        return null;
                    case 's':
                        if (name is [_, 'a', _, 't', '-', 'b', 'a', 's', 'e', 'l', 'i', 'n', 'e'])
                        {
                            return CssValueKeyword.LastBaseline;
                        }

                        return null;
                    case 'v':
                        if (name is [_, 'a', _, 'e', 'n', 'd', 'e', 'r', 'b', 'l', 'u', 's', 'h'])
                        {
                            return CssValueKeyword.Lavenderblush;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'm':
                if (name is [_, 'a', 't', 'c', 'h', '-', 'e', 'l', 'e', 'm', 'e', 'n', 't'])
                {
                    return CssValueKeyword.MatchElement;
                }

                return null;
            case 'n':
                switch (name[3])
                {
                    case 'c':
                        if (name is [_, 'o', '-', _, 'o', 'n', 't', 'e', 'x', 't', 'u', 'a', 'l'])
                        {
                            return CssValueKeyword.NoContextual;
                        }

                        return null;
                    case 'e':
                        if (name is [_, 'a', 'm', _, 'd', '-', 'f', 'e', 'a', 't', 'u', 'r', 'e'])
                        {
                            return CssValueKeyword.NamedFeature;
                        }

                        return null;
                    case 'o':
                        if (name is [_, 'o', '-', _, 'p', 'e', 'n', '-', 'q', 'u', 'o', 't', 'e'])
                        {
                            return CssValueKeyword.NoOpenQuote;
                        }

                        return null;
                    case 'p':
                        if (name is [_, 'o', '-', _, 'r', 'e', 'f', 'e', 'r', 'e', 'n', 'c', 'e'])
                        {
                            return CssValueKeyword.NoPreference;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'o':
                switch (name[1])
                {
                    case 'l':
                        if (name is [_, _, 'd', 's', 't', 'y', 'l', 'e', '-', 'n', 'u', 'm', 's'])
                        {
                            return CssValueKeyword.OldstyleNums;
                        }

                        return null;
                    case 'p':
                        if (name is [_, _, 't', 'i', 'm', 'i', 'z', 'e', 's', 'p', 'e', 'e', 'd'])
                        {
                            return CssValueKeyword.Optimizespeed;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'p':
                switch (name[7])
                {
                    case 'd':
                        if (name is [_, 'a', 'l', 'e', 'g', 'o', 'l', _, 'e', 'n', 'r', 'o', 'd'])
                        {
                            return CssValueKeyword.Palegoldenrod;
                        }

                        return null;
                    case 'l':
                        if (name is [_, 'a', 'l', 'e', 'v', 'i', 'o', _, 'e', 't', 'r', 'e', 'd'])
                        {
                            return CssValueKeyword.Palevioletred;
                        }

                        return null;
                    case 'n':
                        if (name is [_, 'o', 's', 'i', 't', 'i', 'o', _, '-', 'a', 'r', 'e', 'a'])
                        {
                            return CssValueKeyword.PositionArea;
                        }

                        return null;
                    case 'q':
                        if (name is [_, 'a', 'l', 'e', 't', 'u', 'r', _, 'u', 'o', 'i', 's', 'e'])
                        {
                            return CssValueKeyword.Paleturquoise;
                        }

                        return null;
                    case 'r':
                        if (name is [_, 'l', 'a', 'y', '-', 'f', 'o', _, 'w', 'a', 'r', 'd', 's'])
                        {
                            return CssValueKeyword.PlayForwards;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'r':
                if (name is [_, 'e', 'b', 'e', 'c', 'c', 'a', 'p', 'u', 'r', 'p', 'l', 'e'])
                {
                    return CssValueKeyword.Rebeccapurple;
                }

                return null;
            case 's':
                switch (name[8])
                {
                    case 'a':
                        if (name is [_, 'e', 'm', 'i', '-', 'e', 'x', 'p', _, 'n', 'd', 'e', 'd'])
                        {
                            return CssValueKeyword.SemiExpanded;
                        }

                        return null;
                    case 'c':
                        if (name is [_, 'i', 'b', 'l', 'i', 'n', 'g', '-', _, 'o', 'u', 'n', 't'])
                        {
                            return CssValueKeyword.SiblingCount;
                        }

                        return null;
                    case 'f':
                        if (name is [_, 'p', 'a', 'n', '-', 's', 'e', 'l', _, '-', 'e', 'n', 'd'])
                        {
                            return CssValueKeyword.SpanSelfEnd;
                        }

                        return null;
                    case 'i':
                        if (name is [_, 'i', 'b', 'l', 'i', 'n', 'g', '-', _, 'n', 'd', 'e', 'x'])
                        {
                            return CssValueKeyword.SiblingIndex;
                        }

                        return null;
                    case 'o':
                        if (name is [_, 'h', 'r', 'i', 'n', 'k', '-', 't', _, '-', 'f', 'i', 't'])
                        {
                            return CssValueKeyword.ShrinkToFit;
                        }

                        return null;
                    case 'p':
                        if (name is [_, 'm', 'a', 'l', 'l', '-', 'c', 'a', _, 't', 'i', 'o', 'n'])
                        {
                            return CssValueKeyword.SmallCaption;
                        }

                        return null;
                    case 'r':
                        if (name is [_, 't', 'r', 'i', 'c', 't', '-', 'o', _, 'i', 'g', 'i', 'n'])
                        {
                            return CssValueKeyword.StrictOrigin;
                        }

                        return null;
                    case 't':
                        if (name is [_, 'p', 'a', 'c', 'e', '-', 'b', 'e', _, 'w', 'e', 'e', 'n'])
                        {
                            return CssValueKeyword.SpaceBetween;
                        }

                        return null;
                    default:
                        return null;
                }
            case 't':
                switch (name[1])
                {
                    case 'a':
                        if (name is [_, _, 'b', 'l', 'e', '-', 'c', 'a', 'p', 't', 'i', 'o', 'n'])
                        {
                            return CssValueKeyword.TableCaption;
                        }

                        return null;
                    case 'r':
                        if (name is [_, _, 'a', 'c', 'k', '-', 'r', 'e', 'v', 'e', 'r', 's', 'e'])
                        {
                            return CssValueKeyword.TrackReverse;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'v':
                switch (name[1])
                {
                    case 'e':
                        if (name is [_, _, 'r', 't', 'i', 'c', 'a', 'l', '-', 't', 'e', 'x', 't'])
                        {
                            return CssValueKeyword.VerticalText;
                        }

                        return null;
                    case 'i':
                        if (name is [_, _, 's', 'i', 'b', 'l', 'e', 's', 't', 'r', 'o', 'k', 'e'])
                        {
                            return CssValueKeyword.Visiblestroke;
                        }

                        return null;
                    default:
                        return null;
                }
            default:
                return null;
        }
    }

    private static CssValueKeyword? FindWithLength14(ReadOnlySpan<char> name)
    {
        switch (name[7])
        {
            case '-':
                switch (name[11])
                {
                    case 'a':
                        if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', _, 'l', 'e', 'g', _, 'c', 'y'])
                        {
                            return CssValueKeyword.WebkitLegacy;
                        }

                        return null;
                    case 'e':
                        if (name is ['r', 'e', 'c', '2', '1', '0', '0', _, 'l', 'i', 'n', _, 'a', 'r'])
                        {
                            return CssValueKeyword.Rec2100Linear;
                        }

                        return null;
                    case 'g':
                        if (name is ['c', 'o', 'n', 't', 'e', 'n', 't', _, 'h', 'e', 'i', _, 'h', 't'])
                        {
                            return CssValueKeyword.ContentHeight;
                        }

                        return null;
                    case 'n':
                        if (name is ['c', 'l', 'o', 's', 'e', 's', 't', _, 'c', 'o', 'r', _, 'e', 'r'])
                        {
                            return CssValueKeyword.ClosestCorner;
                        }

                        return null;
                    case 'o':
                        if (name is ['c', 'o', 'n', 't', 'e', 'x', 't', _, 's', 't', 'r', _, 'k', 'e'])
                        {
                            return CssValueKeyword.ContextStroke;
                        }

                        return null;
                    case 't':
                        if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', _, 'c', 'e', 'n', _, 'e', 'r'])
                        {
                            return CssValueKeyword.WebkitCenter;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'a':
                switch (name[12])
                {
                    case 'a':
                        if (name is ['l', 'i', 'g', 'h', 't', 's', 'l', _, 't', 'e', 'g', 'r', _, 'y'])
                        {
                            return CssValueKeyword.Lightslategray;
                        }

                        return null;
                    case 'e':
                        if (name is ['l', 'i', 'g', 'h', 't', 's', 'l', _, 't', 'e', 'g', 'r', _, 'y'])
                        {
                            return CssValueKeyword.Lightslategrey;
                        }

                        return null;
                    case 'n':
                        if (name is ['f', 'i', 'r', 's', 't', '-', 'b', _, 's', 'e', 'l', 'i', _, 'e'])
                        {
                            return CssValueKeyword.FirstBaseline;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'c':
                if (name is ['p', 'l', 'a', 'y', '-', 'b', 'a', _, 'k', 'w', 'a', 'r', 'd', 's'])
                {
                    return CssValueKeyword.PlayBackwards;
                }

                return null;
            case 'd':
                if (name is ['b', 'l', 'a', 'n', 'c', 'h', 'e', _, 'a', 'l', 'm', 'o', 'n', 'd'])
                {
                    return CssValueKeyword.Blanchedalmond;
                }

                return null;
            case 'e':
                switch (name[0])
                {
                    case 'a':
                        if (name is [_, 'l', 'l', 'o', 'w', '-', 'k', _, 'y', 'w', 'o', 'r', 'd', 's'])
                        {
                            return CssValueKeyword.AllowKeywords;
                        }

                        return null;
                    case 'i':
                        if (name is [_, 'n', 'a', 'c', 't', 'i', 'v', _, 'b', 'o', 'r', 'd', 'e', 'r'])
                        {
                            return CssValueKeyword.Inactiveborder;
                        }

                        return null;
                    case 'l':
                        if (name is [_, 'i', 'g', 'h', 't', 's', 't', _, 'e', 'l', 'b', 'l', 'u', 'e'])
                        {
                            return CssValueKeyword.Lightsteelblue;
                        }

                        return null;
                    case 'm':
                        if (name is [_, 'e', 'd', 'i', 'u', 'm', 's', _, 'a', 'g', 'r', 'e', 'e', 'n'])
                        {
                            return CssValueKeyword.Mediumseagreen;
                        }

                        return null;
                    case 'n':
                        if (name is [_, 'o', '-', 'c', 'l', 'o', 's', _, '-', 'q', 'u', 'o', 't', 'e'])
                        {
                            return CssValueKeyword.NoCloseQuote;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'g':
                if (name is ['s', 'p', 'e', 'l', 'l', 'i', 'n', _, '-', 'e', 'r', 'r', 'o', 'r'])
                {
                    return CssValueKeyword.SpellingError;
                }

                return null;
            case 'i':
                if (name is ['a', 'l', 'l', 'o', 'w', '-', 'd', _, 's', 'c', 'r', 'e', 't', 'e'])
                {
                    return CssValueKeyword.AllowDiscrete;
                }

                return null;
            case 'k':
                if (name is ['i', 'n', 'f', 'o', 'b', 'a', 'c', _, 'g', 'r', 'o', 'u', 'n', 'd'])
                {
                    return CssValueKeyword.Infobackground;
                }

                return null;
            case 'l':
                switch (name[0])
                {
                    case 'a':
                        if (name is [_, 'l', 'l', '-', 's', 'm', 'a', _, 'l', '-', 'c', 'a', 'p', 's'])
                        {
                            return CssValueKeyword.AllSmallCaps;
                        }

                        return null;
                    case 'v':
                        if (name is [_, 'e', 'r', 't', 'i', 'c', 'a', _, '-', 'r', 'i', 'g', 'h', 't'])
                        {
                            return CssValueKeyword.VerticalRight;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'n':
                if (name is ['s', 'e', 'm', 'i', '-', 'c', 'o', _, 'd', 'e', 'n', 's', 'e', 'd'])
                {
                    return CssValueKeyword.SemiCondensed;
                }

                return null;
            case 'o':
                switch (name[1])
                {
                    case 'e':
                        if (name is ['s', _, 'l', 'f', '-', 'b', 'l', _, 'c', 'k', '-', 'e', 'n', 'd'])
                        {
                            return CssValueKeyword.SelfBlockEnd;
                        }

                        return null;
                    case 'p':
                        if (name is ['s', _, 'a', 'n', '-', 'b', 'l', _, 'c', 'k', '-', 'e', 'n', 'd'])
                        {
                            return CssValueKeyword.SpanBlockEnd;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'p':
                if (name is ['v', 'i', 's', 'i', 'b', 'l', 'e', _, 'a', 'i', 'n', 't', 'e', 'd'])
                {
                    return CssValueKeyword.Visiblepainted;
                }

                return null;
            case 'r':
                switch (name[2])
                {
                    case 'd':
                        if (name is ['m', 'e', _, 'i', 'a', '-', 'p', _, 'o', 'g', 'r', 'e', 's', 's'])
                        {
                            return CssValueKeyword.MediaProgress;
                        }

                        return null;
                    case 'l':
                        if (name is ['c', 'o', _, 'u', 'm', 'n', '-', _, 'e', 'v', 'e', 'r', 's', 'e'])
                        {
                            return CssValueKeyword.ColumnReverse;
                        }

                        return null;
                    case 'n':
                        if (name is ['c', 'o', _, 'i', 'c', '-', 'g', _, 'a', 'd', 'i', 'e', 'n', 't'])
                        {
                            return CssValueKeyword.ConicGradient;
                        }

                        return null;
                    case 't':
                        if (name is ['e', 'n', _, 'r', 'y', '-', 'c', _, 'o', 's', 's', 'i', 'n', 'g'])
                        {
                            return CssValueKeyword.EntryCrossing;
                        }

                        return null;
                    default:
                        return null;
                }
            case 's':
                if (name is ['s', 'i', 'd', 'e', 'w', 'a', 'y', _, '-', 'r', 'i', 'g', 'h', 't'])
                {
                    return CssValueKeyword.SidewaysRight;
                }

                return null;
            case 't':
                switch (name[0])
                {
                    case 'c':
                        if (name is [_, 'o', 'n', 't', 'r', 'a', 's', _, '-', 'c', 'o', 'l', 'o', 'r'])
                        {
                            return CssValueKeyword.ContrastColor;
                        }

                        return null;
                    case 'd':
                        if (name is [_, 'e', 's', 't', 'i', 'n', 'a', _, 'i', 'o', 'n', '-', 'i', 'n'])
                        {
                            return CssValueKeyword.DestinationIn;
                        }

                        return null;
                    case 'n':
                        if (name is [_, 'o', '-', 'p', 'u', 'n', 'c', _, 'u', 'a', 't', 'i', 'o', 'n'])
                        {
                            return CssValueKeyword.NoPunctuation;
                        }

                        return null;
                    case 'p':
                        if (name is [_, 'l', 'a', 'y', '-', 'a', 'l', _, 'e', 'r', 'n', 'a', 't', 'e'])
                        {
                            return CssValueKeyword.PlayAlternate;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'v':
                switch (name[0])
                {
                    case 'a':
                        if (name is [_, 'n', 'c', 'h', 'o', 'r', '-', _, 'i', 's', 'i', 'b', 'l', 'e'])
                        {
                            return CssValueKeyword.AnchorVisible;
                        }

                        return null;
                    case 'd':
                        if (name is [_, 'a', 'r', 'k', 'o', 'l', 'i', _, 'e', 'g', 'r', 'e', 'e', 'n'])
                        {
                            return CssValueKeyword.Darkolivegreen;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'w':
                if (name is ['c', 'o', 'r', 'n', 'f', 'l', 'o', _, 'e', 'r', 'b', 'l', 'u', 'e'])
                {
                    return CssValueKeyword.Cornflowerblue;
                }

                return null;
            case 'x':
                switch (name[0])
                {
                    case 'e':
                        if (name is [_, 'x', 't', 'r', 'a', '-', 'e', _, 'p', 'a', 'n', 'd', 'e', 'd'])
                        {
                            return CssValueKeyword.ExtraExpanded;
                        }

                        return null;
                    case 'u':
                        if (name is [_, 'l', 't', 'r', 'a', '-', 'e', _, 'p', 'a', 'n', 'd', 'e', 'd'])
                        {
                            return CssValueKeyword.UltraExpanded;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'z':
                if (name is ['f', 'u', 'l', 'l', '-', 's', 'i', _, 'e', '-', 'k', 'a', 'n', 'a'])
                {
                    return CssValueKeyword.FullSizeKana;
                }

                return null;
            default:
                return null;
        }
    }

    private static CssValueKeyword? FindWithLength15(ReadOnlySpan<char> name)
    {
        switch (name[0])
        {
            case '-':
                switch (name[8])
                {
                    case 'c':
                        if (name is [_, 'w', 'e', 'b', 'k', 'i', 't', '-', _, 'o', 'n', 't', 'r', 'o', 'l'])
                        {
                            return CssValueKeyword.WebkitControl;
                        }

                        return null;
                    case 'i':
                        if (name is [_, 'w', 'e', 'b', 'k', 'i', 't', '-', _, 's', 'o', 'l', 'a', 't', 'e'])
                        {
                            return CssValueKeyword.WebkitIsolate;
                        }

                        return null;
                    case 'z':
                        if (name is [_, 'w', 'e', 'b', 'k', 'i', 't', '-', _, 'o', 'o', 'm', '-', 'i', 'n'])
                        {
                            return CssValueKeyword.WebkitZoomIn;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'a':
                switch (name[1])
                {
                    case 'c':
                        if (name is [_, _, 'c', 'e', 'n', 't', 'c', 'o', 'l', 'o', 'r', 't', 'e', 'x', 't'])
                        {
                            return CssValueKeyword.Accentcolortext;
                        }

                        return null;
                    case 'l':
                        if (name is [_, _, 'l', '-', 'p', 'e', 't', 'i', 't', 'e', '-', 'c', 'a', 'p', 's'])
                        {
                            return CssValueKeyword.AllPetiteCaps;
                        }

                        return null;
                    case 'n':
                        if (name is [_, _, 'c', 'h', 'o', 'r', 's', '-', 'v', 'i', 's', 'i', 'b', 'l', 'e'])
                        {
                            return CssValueKeyword.AnchorsVisible;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'b':
                if (name is [_, 'u', 't', 't', 'o', 'n', 'h', 'i', 'g', 'h', 'l', 'i', 'g', 'h', 't'])
                {
                    return CssValueKeyword.Buttonhighlight;
                }

                return null;
            case 'c':
                if (name is [_, 'o', 'l', 'u', 'm', 'n', '-', 'o', 'v', 'e', 'r', '-', 'r', 'o', 'w'])
                {
                    return CssValueKeyword.ColumnOverRow;
                }

                return null;
            case 'd':
                switch (name[1])
                {
                    case 'e':
                        if (name is [_, _, 's', 't', 'i', 'n', 'a', 't', 'i', 'o', 'n', '-', 'o', 'u', 't'])
                        {
                            return CssValueKeyword.DestinationOut;
                        }

                        return null;
                    case 'i':
                        if (name is [_, _, 's', 'c', 'l', 'o', 's', 'u', 'r', 'e', '-', 'o', 'p', 'e', 'n'])
                        {
                            return CssValueKeyword.DisclosureOpen;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'e':
                if (name is [_, 'x', 't', 'r', 'a', '-', 'c', 'o', 'n', 'd', 'e', 'n', 's', 'e', 'd'])
                {
                    return CssValueKeyword.ExtraCondensed;
                }

                return null;
            case 'f':
                if (name is [_, 'a', 'r', 't', 'h', 'e', 's', 't', '-', 'c', 'o', 'r', 'n', 'e', 'r'])
                {
                    return CssValueKeyword.FarthestCorner;
                }

                return null;
            case 'g':
                if (name is [_, 'r', 'i', 'd', '-', 'l', 'a', 'n', 'e', 's', '-', 'f', 'l', 'o', 'w'])
                {
                    return CssValueKeyword.GridLanesFlow;
                }

                return null;
            case 'h':
                if (name is [_, 'a', 'l', 'f', '-', 'b', 'o', 'r', 'd', 'e', 'r', '-', 'b', 'o', 'x'])
                {
                    return CssValueKeyword.HalfBorderBox;
                }

                return null;
            case 'i':
                switch (name[2])
                {
                    case 'a':
                        if (name is [_, 'n', _, 'c', 't', 'i', 'v', 'e', 'c', 'a', 'p', 't', 'i', 'o', 'n'])
                        {
                            return CssValueKeyword.Inactivecaption;
                        }

                        return null;
                    case 't':
                        if (name is [_, 'n', _, 'e', 'r', '-', 'c', 'h', 'a', 'r', 'a', 'c', 't', 'e', 'r'])
                        {
                            return CssValueKeyword.InterCharacter;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'l':
                if (name is [_, 'i', 'n', 'e', 'a', 'r', '-', 'g', 'r', 'a', 'd', 'i', 'e', 'n', 't'])
                {
                    return CssValueKeyword.LinearGradient;
                }

                return null;
            case 'm':
                switch (name[7])
                {
                    case 'i':
                        if (name is [_, 'e', 'd', 'i', 'u', 'm', 'v', _, 'o', 'l', 'e', 't', 'r', 'e', 'd'])
                        {
                            return CssValueKeyword.Mediumvioletred;
                        }

                        return null;
                    case 'l':
                        if (name is [_, 'e', 'd', 'i', 'u', 'm', 's', _, 'a', 't', 'e', 'b', 'l', 'u', 'e'])
                        {
                            return CssValueKeyword.Mediumslateblue;
                        }

                        return null;
                    case 'o':
                        if (name is [_, 'o', 's', 't', '-', 'b', 'l', _, 'c', 'k', '-', 's', 'i', 'z', 'e'])
                        {
                            return CssValueKeyword.MostBlockSize;
                        }

                        return null;
                    case 't':
                        if (name is [_, 'e', 'n', 'u', 'l', 'i', 's', _, '-', 'b', 'u', 't', 't', 'o', 'n'])
                        {
                            return CssValueKeyword.MenulistButton;
                        }

                        return null;
                    case 'u':
                        if (name is [_, 'e', 'd', 'i', 'u', 'm', 't', _, 'r', 'q', 'u', 'o', 'i', 's', 'e'])
                        {
                            return CssValueKeyword.Mediumturquoise;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'o':
                if (name is [_, 'p', 't', 'i', 'm', 'i', 'z', 'e', 'q', 'u', 'a', 'l', 'i', 't', 'y'])
                {
                    return CssValueKeyword.Optimizequality;
                }

                return null;
            case 'p':
                if (name is [_, 'r', 'e', 's', 'e', 'r', 'v', 'e', '-', 'b', 'r', 'e', 'a', 'k', 's'])
                {
                    return CssValueKeyword.PreserveBreaks;
                }

                return null;
            case 'r':
                switch (name[1])
                {
                    case 'a':
                        if (name is [_, _, 'd', 'i', 'a', 'l', '-', 'g', 'r', 'a', 'd', 'i', 'e', 'n', 't'])
                        {
                            return CssValueKeyword.RadialGradient;
                        }

                        return null;
                    case 'e':
                        if (name is [_, _, 'f', 'e', 'r', 'r', 'e', 'r', '-', 'p', 'o', 'l', 'i', 'c', 'y'])
                        {
                            return CssValueKeyword.ReferrerPolicy;
                        }

                        return null;
                    case 'o':
                        if (name is [_, _, 'w', '-', 'o', 'v', 'e', 'r', '-', 'c', 'o', 'l', 'u', 'm', 'n'])
                        {
                            return CssValueKeyword.RowOverColumn;
                        }

                        return null;
                    default:
                        return null;
                }
            case 's':
                switch (name[10])
                {
                    case 'e':
                        switch (name[1])
                        {
                            case 'e':
                                if (name is [_, _, 'l', 'f', '-', 'i', 'n', 'l', 'i', 'n', _, '-', 'e', 'n', 'd'])
                                {
                                    return CssValueKeyword.SelfInlineEnd;
                                }

                                return null;
                            case 'p':
                                if (name is [_, _, 'a', 'n', '-', 'i', 'n', 'l', 'i', 'n', _, '-', 'e', 'n', 'd'])
                                {
                                    return CssValueKeyword.SpanInlineEnd;
                                }

                                return null;
                            default:
                                return null;
                        }
                    case 'i':
                        if (name is [_, 'c', 'r', 'o', 'l', 'l', '-', 'p', 'o', 's', _, 't', 'i', 'o', 'n'])
                        {
                            return CssValueKeyword.ScrollPosition;
                        }

                        return null;
                    case 's':
                        if (name is [_, 'p', 'a', 'n', '-', 's', 'e', 'l', 'f', '-', _, 't', 'a', 'r', 't'])
                        {
                            return CssValueKeyword.SpanSelfStart;
                        }

                        return null;
                    case 't':
                        if (name is [_, 'l', 'i', 'd', 'e', 'r', '-', 'v', 'e', 'r', _, 'i', 'c', 'a', 'l'])
                        {
                            return CssValueKeyword.SliderVertical;
                        }

                        return null;
                    case 'x':
                        if (name is [_, 'p', 'a', 'n', '-', 's', 'e', 'l', 'f', '-', _, '-', 'e', 'n', 'd'])
                        {
                            return CssValueKeyword.SpanSelfXEnd;
                        }

                        return null;
                    case 'y':
                        if (name is [_, 'p', 'a', 'n', '-', 's', 'e', 'l', 'f', '-', _, '-', 'e', 'n', 'd'])
                        {
                            return CssValueKeyword.SpanSelfYEnd;
                        }

                        return null;
                    default:
                        return null;
                }
            case 't':
                switch (name[1])
                {
                    case 'a':
                        if (name is [_, _, 'b', 'l', 'e', '-', 'r', 'o', 'w', '-', 'g', 'r', 'o', 'u', 'p'])
                        {
                            return CssValueKeyword.TableRowGroup;
                        }

                        return null;
                    case 'e':
                        if (name is [_, _, 'x', 't', '-', 'a', 'f', 't', 'e', 'r', '-', 'e', 'd', 'g', 'e'])
                        {
                            return CssValueKeyword.TextAfterEdge;
                        }

                        return null;
                    case 'h':
                        if (name is [_, _, 'r', 'e', 'e', 'd', 'h', 'i', 'g', 'h', 'l', 'i', 'g', 'h', 't'])
                        {
                            return CssValueKeyword.Threedhighlight;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'u':
                switch (name[1])
                {
                    case 'l':
                        if (name is [_, _, 't', 'r', 'a', '-', 'c', 'o', 'n', 'd', 'e', 'n', 's', 'e', 'd'])
                        {
                            return CssValueKeyword.UltraCondensed;
                        }

                        return null;
                    case 's':
                        if (name is [_, _, 'e', '-', 'c', 'r', 'e', 'd', 'e', 'n', 't', 'i', 'a', 'l', 's'])
                        {
                            return CssValueKeyword.UseCredentials;
                        }

                        return null;
                    default:
                        return null;
                }
            default:
                return null;
        }
    }

    private static CssValueKeyword? FindWithLength16(ReadOnlySpan<char> name)
    {
        switch (name[11])
        {
            case '-':
                switch (name[12])
                {
                    case 'a':
                        if (name is ['d', 'e', 's', 't', 'i', 'n', 'a', 't', 'i', 'o', 'n', _, _, 't', 'o', 'p'])
                        {
                            return CssValueKeyword.DestinationAtop;
                        }

                        return null;
                    case 'e':
                        if (name is ['t', 'e', 'x', 't', '-', 'b', 'e', 'f', 'o', 'r', 'e', _, _, 'd', 'g', 'e'])
                        {
                            return CssValueKeyword.TextBeforeEdge;
                        }

                        return null;
                    case 'o':
                        if (name is ['d', 'e', 's', 't', 'i', 'n', 'a', 't', 'i', 'o', 'n', _, _, 'v', 'e', 'r'])
                        {
                            return CssValueKeyword.DestinationOver;
                        }

                        return null;
                    case 's':
                        if (name is ['m', 'o', 's', 't', '-', 'i', 'n', 'l', 'i', 'n', 'e', _, _, 'i', 'z', 'e'])
                        {
                            return CssValueKeyword.MostInlineSize;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'a':
                if (name is ['m', 'e', 'd', 'i', 'u', 'm', 'a', 'q', 'u', 'a', 'm', _, 'r', 'i', 'n', 'e'])
                {
                    return CssValueKeyword.Mediumaquamarine;
                }

                return null;
            case 'b':
                if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', 'g', 'r', 'a', _, 'b', 'i', 'n', 'g'])
                {
                    return CssValueKeyword.WebkitGrabbing;
                }

                return null;
            case 'd':
                if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', 'g', 'r', 'a', _, 'i', 'e', 'n', 't'])
                {
                    return CssValueKeyword.WebkitGradient;
                }

                return null;
            case 'f':
                if (name is ['h', 'i', 's', 't', 'o', 'r', 'i', 'c', 'a', 'l', '-', _, 'o', 'r', 'm', 's'])
                {
                    return CssValueKeyword.HistoricalForms;
                }

                return null;
            case 'h':
                if (name is ['t', 'h', 'r', 'e', 'e', 'd', 'd', 'a', 'r', 'k', 's', _, 'a', 'd', 'o', 'w'])
                {
                    return CssValueKeyword.Threeddarkshadow;
                }

                return null;
            case 'm':
                switch (name[0])
                {
                    case '-':
                        if (name is [_, 'w', 'e', 'b', 'k', 'i', 't', '-', 'z', 'o', 'o', _, '-', 'o', 'u', 't'])
                        {
                            return CssValueKeyword.WebkitZoomOut;
                        }

                        return null;
                    case 's':
                        if (name is [_, 'e', 'l', 'e', 'c', 't', 'e', 'd', 'i', 't', 'e', _, 't', 'e', 'x', 't'])
                        {
                            return CssValueKeyword.Selecteditemtext;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'o':
                if (name is ['g', 'r', 'i', 'd', '-', 'l', 'a', 'n', 'e', 's', '-', _, 'r', 'd', 'e', 'r'])
                {
                    return CssValueKeyword.GridLanesOrder;
                }

                return null;
            case 'r':
                if (name is ['i', 's', 'o', 'l', 'a', 't', 'e', '-', 'o', 'v', 'e', _, 'r', 'i', 'd', 'e'])
                {
                    return CssValueKeyword.IsolateOverride;
                }

                return null;
            case 's':
                switch (name[1])
                {
                    case 'e':
                        if (name is ['s', _, 'l', 'f', '-', 'b', 'l', 'o', 'c', 'k', '-', _, 't', 'a', 'r', 't'])
                        {
                            return CssValueKeyword.SelfBlockStart;
                        }

                        return null;
                    case 'p':
                        if (name is ['s', _, 'a', 'n', '-', 'b', 'l', 'o', 'c', 'k', '-', _, 't', 'a', 'r', 't'])
                        {
                            return CssValueKeyword.SpanBlockStart;
                        }

                        return null;
                    default:
                        return null;
                }
            case 't':
                switch (name[0])
                {
                    case 'c':
                        if (name is [_, 'o', 'm', 'm', 'o', 'n', '-', 'l', 'i', 'g', 'a', _, 'u', 'r', 'e', 's'])
                        {
                            return CssValueKeyword.CommonLigatures;
                        }

                        return null;
                    case 'g':
                        if (name is [_, 'r', 'i', 'd', '-', 'l', 'a', 'n', 'e', 's', '-', _, 'r', 'a', 'c', 'k'])
                        {
                            return CssValueKeyword.GridLanesTrack;
                        }

                        return null;
                    default:
                        return null;
                }
            default:
                return null;
        }
    }

    private static CssValueKeyword? FindWithLength17(ReadOnlySpan<char> name)
    {
        switch (name[9])
        {
            case '-':
                switch (name[10])
                {
                    case 'r':
                        if (name is ['a', 'l', 't', 'e', 'r', 'n', 'a', 't', 'e', _, _, 'e', 'v', 'e', 'r', 's', 'e'])
                        {
                            return CssValueKeyword.AlternateReverse;
                        }

                        return null;
                    case 'v':
                        if (name is ['c', 'h', 'a', 'r', 'a', 'c', 't', 'e', 'r', _, _, 'a', 'r', 'i', 'a', 'n', 't'])
                        {
                            return CssValueKeyword.CharacterVariant;
                        }

                        return null;
                    case 'x':
                        if (name is ['s', 'p', 'a', 'n', '-', 's', 'e', 'l', 'f', _, _, '-', 's', 't', 'a', 'r', 't'])
                        {
                            return CssValueKeyword.SpanSelfXStart;
                        }

                        return null;
                    case 'y':
                        if (name is ['s', 'p', 'a', 'n', '-', 's', 'e', 'l', 'f', _, _, '-', 's', 't', 'a', 'r', 't'])
                        {
                            return CssValueKeyword.SpanSelfYStart;
                        }

                        return null;
                    default:
                        return null;
                }
            case '3':
                if (name is ['d', 'i', 's', 'p', 'l', 'a', 'y', '-', 'p', _, '-', 'l', 'i', 'n', 'e', 'a', 'r'])
                {
                    return CssValueKeyword.DisplayP3Linear;
                }

                return null;
            case 'e':
                if (name is ['d', 'i', 's', 'c', 'l', 'o', 's', 'u', 'r', _, '-', 'c', 'l', 'o', 's', 'e', 'd'])
                {
                    return CssValueKeyword.DisclosureClosed;
                }

                return null;
            case 'g':
                if (name is ['f', 'e', 'a', 't', 'u', 'r', 'e', 's', '-', _, 'r', 'a', 'p', 'h', 'i', 't', 'e'])
                {
                    return CssValueKeyword.FeaturesGraphite;
                }

                return null;
            case 'h':
                if (name is ['t', 'h', 'r', 'e', 'e', 'd', 'l', 'i', 'g', _, 't', 's', 'h', 'a', 'd', 'o', 'w'])
                {
                    return CssValueKeyword.Threedlightshadow;
                }

                return null;
            case 'i':
                switch (name[0])
                {
                    case 'i':
                        if (name is [_, 'n', 'l', 'i', 'n', 'e', '-', 'g', 'r', _, 'd', '-', 'l', 'a', 'n', 'e', 's'])
                        {
                            return CssValueKeyword.InlineGridLanes;
                        }

                        return null;
                    case 'm':
                        if (name is [_, 'e', 'd', 'i', 'u', 'm', 's', 'p', 'r', _, 'n', 'g', 'g', 'r', 'e', 'e', 'n'])
                        {
                            return CssValueKeyword.Mediumspringgreen;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'l':
                if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', 'p', _, 'a', 'i', 'n', 't', 'e', 'x', 't'])
                {
                    return CssValueKeyword.WebkitPlaintext;
                }

                return null;
            case 'm':
                if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', 'i', _, 'a', 'g', 'e', '-', 's', 'e', 't'])
                {
                    return CssValueKeyword.WebkitImageSet;
                }

                return null;
            case 'n':
                switch (name[1])
                {
                    case 'e':
                        if (name is ['s', _, 'l', 'f', '-', 'i', 'n', 'l', 'i', _, 'e', '-', 's', 't', 'a', 'r', 't'])
                        {
                            return CssValueKeyword.SelfInlineStart;
                        }

                        return null;
                    case 'p':
                        if (name is ['s', _, 'a', 'n', '-', 'i', 'n', 'l', 'i', _, 'e', '-', 's', 't', 'a', 'r', 't'])
                        {
                            return CssValueKeyword.SpanInlineStart;
                        }

                        return null;
                    case 'r':
                        if (name is ['p', _, 'o', 'p', 'o', 'r', 't', 'i', 'o', _, 'a', 'l', '-', 'n', 'u', 'm', 's'])
                        {
                            return CssValueKeyword.ProportionalNums;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'o':
                switch (name[0])
                {
                    case 'e':
                        if (name is [_, 'm', 'b', 'e', 'd', 'd', 'e', 'd', '-', _, 'p', 'e', 'n', 't', 'y', 'p', 'e'])
                        {
                            return CssValueKeyword.EmbeddedOpentype;
                        }

                        return null;
                    case 'f':
                        if (name is [_, 'e', 'a', 't', 'u', 'r', 'e', 's', '-', _, 'p', 'e', 'n', 't', 'y', 'p', 'e'])
                        {
                            return CssValueKeyword.FeaturesOpentype;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'r':
                if (name is ['s', 't', 'a', 'c', 'k', 'e', 'd', '-', 'f', _, 'a', 'c', 't', 'i', 'o', 'n', 's'])
                {
                    return CssValueKeyword.StackedFractions;
                }

                return null;
            case 't':
                if (name is ['a', 'f', 't', 'e', 'r', '-', 'w', 'h', 'i', _, 'e', '-', 's', 'p', 'a', 'c', 'e'])
                {
                    return CssValueKeyword.AfterWhiteSpace;
                }

                return null;
            case 'x':
                if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', 'x', _, 'x', '-', 'l', 'a', 'r', 'g', 'e'])
                {
                    return CssValueKeyword.WebkitXxxLarge;
                }

                return null;
            default:
                return null;
        }
    }

    private static CssValueKeyword? FindWithLength18(ReadOnlySpan<char> name)
    {
        switch (name[9])
        {
            case '-':
                if (name is ['c', 'o', 'n', 't', 'a', 'i', 'n', 'e', 'r', _, 'p', 'r', 'o', 'g', 'r', 'e', 's', 's'])
                {
                    return CssValueKeyword.ContainerProgress;
                }

                return null;
            case 'c':
                if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', 'a', _, 't', 'i', 'v', 'e', 'l', 'i', 'n', 'k'])
                {
                    return CssValueKeyword.WebkitActivelink;
                }

                return null;
            case 'd':
                if (name is ['t', 'a', 'b', 'l', 'e', '-', 'h', 'e', 'a', _, 'e', 'r', '-', 'g', 'r', 'o', 'u', 'p'])
                {
                    return CssValueKeyword.TableHeaderGroup;
                }

                return null;
            case 'e':
                if (name is ['o', 'p', 't', 'i', 'm', 'i', 'z', 'e', 'l', _, 'g', 'i', 'b', 'i', 'l', 'i', 't', 'y'])
                {
                    return CssValueKeyword.Optimizelegibility;
                }

                return null;
            case 'f':
                if (name is ['d', 'i', 'a', 'g', 'o', 'n', 'a', 'l', '-', _, 'r', 'a', 'c', 't', 'i', 'o', 'n', 's'])
                {
                    return CssValueKeyword.DiagonalFractions;
                }

                return null;
            case 'l':
                if (name is ['c', 'o', 'n', 't', 'e', 'n', 't', '-', 'b', _, 'o', 'c', 'k', '-', 's', 'i', 'z', 'e'])
                {
                    return CssValueKeyword.ContentBlockSize;
                }

                return null;
            case 'n':
                switch (name[1])
                {
                    case 'i':
                        if (name is ['p', _, 'c', 't', 'u', 'r', 'e', '-', 'i', _, '-', 'p', 'i', 'c', 't', 'u', 'r', 'e'])
                        {
                            return CssValueKeyword.PictureInPicture;
                        }

                        return null;
                    case 'o':
                        if (name is ['n', _, 'n', '-', 's', 'c', 'a', 'l', 'i', _, 'g', '-', 's', 't', 'r', 'o', 'k', 'e'])
                        {
                            return CssValueKeyword.NonScalingStroke;
                        }

                        return null;
                    case 'r':
                        if (name is ['p', _, 'o', 'p', 'o', 'r', 't', 'i', 'o', _, 'a', 'l', '-', 'w', 'i', 'd', 't', 'h'])
                        {
                            return CssValueKeyword.ProportionalWidth;
                        }

                        return null;
                    case 'w':
                        if (name is ['-', _, 'e', 'b', 'k', 'i', 't', '-', 'i', _, 'l', 'i', 'n', 'e', '-', 'b', 'o', 'x'])
                        {
                            return CssValueKeyword.WebkitInlineBox;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'p':
                if (name is ['g', 'e', 'o', 'm', 'e', 't', 'r', 'i', 'c', _, 'r', 'e', 'c', 'i', 's', 'i', 'o', 'n'])
                {
                    return CssValueKeyword.Geometricprecision;
                }

                return null;
            case 'r':
                if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', 'c', _, 'o', 's', 's', '-', 'f', 'a', 'd', 'e'])
                {
                    return CssValueKeyword.WebkitCrossFade;
                }

                return null;
            case 't':
                if (name is ['t', 'a', 'b', 'l', 'e', '-', 'f', 'o', 'o', _, 'e', 'r', '-', 'g', 'r', 'o', 'u', 'p'])
                {
                    return CssValueKeyword.TableFooterGroup;
                }

                return null;
            case 'u':
                if (name is ['t', 'a', 'b', 'l', 'e', '-', 'c', 'o', 'l', _, 'm', 'n', '-', 'g', 'r', 'o', 'u', 'p'])
                {
                    return CssValueKeyword.TableColumnGroup;
                }

                return null;
            default:
                return null;
        }
    }

    private static CssValueKeyword? FindWithLength19(ReadOnlySpan<char> name)
    {
        switch (name[0])
        {
            case '-':
                switch (name[10])
                {
                    case 'l':
                        if (name is [_, 'w', 'e', 'b', 'k', 'i', 't', '-', 'i', 'n', _, 'i', 'n', 'e', '-', 'f', 'l', 'e', 'x'])
                        {
                            return CssValueKeyword.WebkitInlineFlex;
                        }

                        return null;
                    case 'n':
                        if (name is [_, 'w', 'e', 'b', 'k', 'i', 't', '-', 'm', 'i', _, '-', 'c', 'o', 'n', 't', 'e', 'n', 't'])
                        {
                            return CssValueKeyword.WebkitMinContent;
                        }

                        return null;
                    case 't':
                        if (name is [_, 'w', 'e', 'b', 'k', 'i', 't', '-', 'f', 'i', _, '-', 'c', 'o', 'n', 't', 'e', 'n', 't'])
                        {
                            return CssValueKeyword.WebkitFitContent;
                        }

                        return null;
                    case 'x':
                        if (name is [_, 'w', 'e', 'b', 'k', 'i', 't', '-', 'm', 'a', _, '-', 'c', 'o', 'n', 't', 'e', 'n', 't'])
                        {
                            return CssValueKeyword.WebkitMaxContent;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'c':
                if (name is [_, 'o', 'n', 't', 'e', 'n', 't', '-', 'i', 'n', 'l', 'i', 'n', 'e', '-', 's', 'i', 'z', 'e'])
                {
                    return CssValueKeyword.ContentInlineSize;
                }

                return null;
            case 'i':
                if (name is [_, 'n', 'a', 'c', 't', 'i', 'v', 'e', 'c', 'a', 'p', 't', 'i', 'o', 'n', 't', 'e', 'x', 't'])
                {
                    return CssValueKeyword.Inactivecaptiontext;
                }

                return null;
            case 'l':
                if (name is [_, 'i', 't', 'e', 'r', 'a', 'l', '-', 'p', 'u', 'n', 'c', 't', 'u', 'a', 't', 'i', 'o', 'n'])
                {
                    return CssValueKeyword.LiteralPunctuation;
                }

                return null;
            case 'n':
                if (name is [_, 'o', '-', 'c', 'o', 'm', 'm', 'o', 'n', '-', 'l', 'i', 'g', 'a', 't', 'u', 'r', 'e', 's'])
                {
                    return CssValueKeyword.NoCommonLigatures;
                }

                return null;
            case 's':
                if (name is [_, 'p', 'a', 'n', '-', 's', 'e', 'l', 'f', '-', 'b', 'l', 'o', 'c', 'k', '-', 'e', 'n', 'd'])
                {
                    return CssValueKeyword.SpanSelfBlockEnd;
                }

                return null;
            default:
                return null;
        }
    }

    private static CssValueKeyword? FindWithLength20(ReadOnlySpan<char> name)
    {
        switch (name[11])
        {
            case 'c':
                if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', 'm', 'a', 't', _, 'h', '-', 'p', 'a', 'r', 'e', 'n', 't'])
                {
                    return CssValueKeyword.WebkitMatchParent;
                }

                return null;
            case 'i':
                if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', 'm', 'i', 'n', _, '-', 'c', 'o', 'n', 't', 'r', 'o', 'l'])
                {
                    return CssValueKeyword.WebkitMiniControl;
                }

                return null;
            case 'l':
                if (name is ['h', 'i', 's', 't', 'o', 'r', 'i', 'c', 'a', 'l', '-', _, 'i', 'g', 'a', 't', 'u', 'r', 'e', 's'])
                {
                    return CssValueKeyword.HistoricalLigatures;
                }

                return null;
            case 'n':
                if (name is ['s', 'p', 'a', 'n', '-', 's', 'e', 'l', 'f', '-', 'i', _, 'l', 'i', 'n', 'e', '-', 'e', 'n', 'd'])
                {
                    return CssValueKeyword.SpanSelfInlineEnd;
                }

                return null;
            case 'r':
                if (name is ['l', 'i', 'g', 'h', 't', 'g', 'o', 'l', 'd', 'e', 'n', _, 'o', 'd', 'y', 'e', 'l', 'l', 'o', 'w'])
                {
                    return CssValueKeyword.Lightgoldenrodyellow;
                }

                return null;
            case 't':
                if (name is ['s', 'u', 'b', 'p', 'i', 'x', 'e', 'l', '-', 'a', 'n', _, 'i', 'a', 'l', 'i', 'a', 's', 'e', 'd'])
                {
                    return CssValueKeyword.SubpixelAntialiased;
                }

                return null;
            default:
                return null;
        }
    }

    private static CssValueKeyword? FindWithLength21(ReadOnlySpan<char> name)
    {
        switch (name[0])
        {
            case '-':
                if (name is [_, 'w', 'e', 'b', 'k', 'i', 't', '-', 's', 'm', 'a', 'l', 'l', '-', 'c', 'o', 'n', 't', 'r', 'o', 'l'])
                {
                    return CssValueKeyword.WebkitSmallControl;
                }

                return null;
            case 'p':
                if (name is [_, 'r', 'e', 's', 'e', 'r', 'v', 'e', '-', 'p', 'a', 'r', 'e', 'n', 't', '-', 'c', 'o', 'l', 'o', 'r'])
                {
                    return CssValueKeyword.PreserveParentColor;
                }

                return null;
            case 's':
                if (name is [_, 'p', 'a', 'n', '-', 's', 'e', 'l', 'f', '-', 'b', 'l', 'o', 'c', 'k', '-', 's', 't', 'a', 'r', 't'])
                {
                    return CssValueKeyword.SpanSelfBlockStart;
                }

                return null;
            default:
                return null;
        }
    }

    private static CssValueKeyword? FindWithLength22(ReadOnlySpan<char> name)
    {
        switch (name[0])
        {
            case '-':
                if (name is [_, 'w', 'e', 'b', 'k', 'i', 't', '-', 'f', 'i', 'l', 'l', '-', 'a', 'v', 'a', 'i', 'l', 'a', 'b', 'l', 'e'])
                {
                    return CssValueKeyword.WebkitFillAvailable;
                }

                return null;
            case 's':
                if (name is [_, 'p', 'a', 'n', '-', 's', 'e', 'l', 'f', '-', 'i', 'n', 'l', 'i', 'n', 'e', '-', 's', 't', 'a', 'r', 't'])
                {
                    return CssValueKeyword.SpanSelfInlineStart;
                }

                return null;
            default:
                return null;
        }
    }

    private static CssValueKeyword? FindWithLength23(ReadOnlySpan<char> name)
    {
        switch (name[10])
        {
            case 'a':
                if (name is ['d', 'i', 's', 'c', 'r', 'e', 't', 'i', 'o', 'n', _, 'r', 'y', '-', 'l', 'i', 'g', 'a', 't', 'u', 'r', 'e', 's'])
                {
                    return CssValueKeyword.DiscretionaryLigatures;
                }

                return null;
            case 'c':
                if (name is ['n', 'o', '-', 'h', 'i', 's', 't', 'o', 'r', 'i', _, 'a', 'l', '-', 'l', 'i', 'g', 'a', 't', 'u', 'r', 'e', 's'])
                {
                    return CssValueKeyword.NoHistoricalLigatures;
                }

                return null;
            case 'd':
                if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', 'r', 'a', _, 'i', 'a', 'l', '-', 'g', 'r', 'a', 'd', 'i', 'e', 'n', 't'])
                {
                    return CssValueKeyword.WebkitRadialGradient;
                }

                return null;
            case 'n':
                switch (name[0])
                {
                    case '-':
                        if (name is [_, 'w', 'e', 'b', 'k', 'i', 't', '-', 'l', 'i', _, 'e', 'a', 'r', '-', 'g', 'r', 'a', 'd', 'i', 'e', 'n', 't'])
                        {
                            return CssValueKeyword.WebkitLinearGradient;
                        }

                        return null;
                    case 'd':
                        if (name is [_, 'y', 'n', 'a', 'm', 'i', 'c', '-', 'r', 'a', _, 'g', 'e', '-', 'l', 'i', 'm', 'i', 't', '-', 'm', 'i', 'x'])
                        {
                            return CssValueKeyword.DynamicRangeLimitMix;
                        }

                        return null;
                    default:
                        return null;
                }
            case 's':
                if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', 'b', 'a', _, 'e', 'l', 'i', 'n', 'e', '-', 'm', 'i', 'd', 'd', 'l', 'e'])
                {
                    return CssValueKeyword.WebkitBaselineMiddle;
                }

                return null;
            case 't':
                if (name is ['w', 'i', 'n', 'd', 'o', 'w', '-', 'c', 'o', 'n', _, 'r', 'o', 'l', 's', '-', 'o', 'v', 'e', 'r', 'l', 'a', 'y'])
                {
                    return CssValueKeyword.WindowControlsOverlay;
                }

                return null;
            default:
                return null;
        }
    }

    private static CssValueKeyword? FindWithLength24(ReadOnlySpan<char> name)
    {
        switch (name[8])
        {
            case 'f':
                if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', _, 'o', 'c', 'u', 's', '-', 'r', 'i', 'n', 'g', '-', 'c', 'o', 'l', 'o', 'r'])
                {
                    return CssValueKeyword.WebkitFocusRingColor;
                }

                return null;
            case 'g':
                if (name is ['r', 'e', 'p', 'e', 'a', 't', 'i', 'n', _, '-', 'c', 'o', 'n', 'i', 'c', '-', 'g', 'r', 'a', 'd', 'i', 'e', 'n', 't'])
                {
                    return CssValueKeyword.RepeatingConicGradient;
                }

                return null;
            case 'h':
                if (name is ['o', 'r', 'i', 'g', 'i', 'n', '-', 'w', _, 'e', 'n', '-', 'c', 'r', 'o', 's', 's', '-', 'o', 'r', 'i', 'g', 'i', 'n'])
                {
                    return CssValueKeyword.OriginWhenCrossOrigin;
                }

                return null;
            case 'i':
                if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', _, 's', 'o', 'l', 'a', 't', 'e', '-', 'o', 'v', 'e', 'r', 'r', 'i', 'd', 'e'])
                {
                    return CssValueKeyword.WebkitIsolateOverride;
                }

                return null;
            default:
                return null;
        }
    }

    private static CssValueKeyword? FindWithLength25(ReadOnlySpan<char> name)
    {
        switch (name[10])
        {
            case '-':
                if (name is ['r', 'e', 'a', 'd', '-', 'w', 'r', 'i', 't', 'e', _, 'p', 'l', 'a', 'i', 'n', 't', 'e', 'x', 't', '-', 'o', 'n', 'l', 'y'])
                {
                    return CssValueKeyword.ReadWritePlaintextOnly;
                }

                return null;
            case 'l':
                if (name is ['r', 'e', 'p', 'e', 'a', 't', 'i', 'n', 'g', '-', _, 'i', 'n', 'e', 'a', 'r', '-', 'g', 'r', 'a', 'd', 'i', 'e', 'n', 't'])
                {
                    return CssValueKeyword.RepeatingLinearGradient;
                }

                return null;
            case 'r':
                if (name is ['r', 'e', 'p', 'e', 'a', 't', 'i', 'n', 'g', '-', _, 'a', 'd', 'i', 'a', 'l', '-', 'g', 'r', 'a', 'd', 'i', 'e', 'n', 't'])
                {
                    return CssValueKeyword.RepeatingRadialGradient;
                }

                return null;
            case 't':
                if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', 'o', 'p', _, 'i', 'm', 'i', 'z', 'e', '-', 'c', 'o', 'n', 't', 'r', 'a', 's', 't'])
                {
                    return CssValueKeyword.WebkitOptimizeContrast;
                }

                return null;
            default:
                return null;
        }
    }

    private static CssValueKeyword? FindWithLength26(ReadOnlySpan<char> name)
    {
        switch (name[3])
        {
            case 'd':
                if (name is ['n', 'o', '-', _, 'i', 's', 'c', 'r', 'e', 't', 'i', 'o', 'n', 'a', 'r', 'y', '-', 'l', 'i', 'g', 'a', 't', 'u', 'r', 'e', 's'])
                {
                    return CssValueKeyword.NoDiscretionaryLigatures;
                }

                return null;
            case 'r':
                if (name is ['n', 'o', '-', _, 'e', 'f', 'e', 'r', 'r', 'e', 'r', '-', 'w', 'h', 'e', 'n', '-', 'd', 'o', 'w', 'n', 'g', 'r', 'a', 'd', 'e'])
                {
                    return CssValueKeyword.NoReferrerWhenDowngrade;
                }

                return null;
            default:
                return null;
        }
    }

    private static CssValueKeyword? FindWithLength28(ReadOnlySpan<char> name)
    {
        if (name is ['s', 'i', 'n', 'g', 'l', 'e', '-', 'a', 'x', 'i', 's', '-', 's', 'c', 'r', 'o', 'l', 'l', '-', 'c', 'o', 'n', 't', 'a', 'i', 'n', 'e', 'r'])
        {
            return CssValueKeyword.SingleAxisScrollContainer;
        }

        return null;
    }

    private static CssValueKeyword? FindWithLength31(ReadOnlySpan<char> name)
    {
        if (name is ['s', 't', 'r', 'i', 'c', 't', '-', 'o', 'r', 'i', 'g', 'i', 'n', '-', 'w', 'h', 'e', 'n', '-', 'c', 'r', 'o', 's', 's', '-', 'o', 'r', 'i', 'g', 'i', 'n'])
        {
            return CssValueKeyword.StrictOriginWhenCrossOrigin;
        }

        return null;
    }

    private static CssValueKeyword? FindWithLength33(ReadOnlySpan<char> name)
    {
        switch (name[18])
        {
            case 'l':
                if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', 'r', 'e', 'p', 'e', 'a', 't', 'i', 'n', 'g', '-', _, 'i', 'n', 'e', 'a', 'r', '-', 'g', 'r', 'a', 'd', 'i', 'e', 'n', 't'])
                {
                    return CssValueKeyword.WebkitRepeatingLinearGradient;
                }

                return null;
            case 'r':
                if (name is ['-', 'w', 'e', 'b', 'k', 'i', 't', '-', 'r', 'e', 'p', 'e', 'a', 't', 'i', 'n', 'g', '-', _, 'a', 'd', 'i', 'a', 'l', '-', 'g', 'r', 'a', 'd', 'i', 'e', 'n', 't'])
                {
                    return CssValueKeyword.WebkitRepeatingRadialGradient;
                }

                return null;
            default:
                return null;
        }
    }

    private static CssValueKeyword? FindWithLength34(ReadOnlySpan<char> name)
    {
        if (name is ['a', 'n', 'c', 'h', 'o', 'r', '-', 'p', 'o', 's', 'i', 't', 'i', 'o', 'n', '-', 'f', 'o', 'l', 'l', 'o', 'w', 's', '-', 't', 'r', 'a', 'n', 's', 'f', 'o', 'r', 'm', 's'])
        {
            return CssValueKeyword.AnchorPositionFollowsTransforms;
        }

        return null;
    }
}
