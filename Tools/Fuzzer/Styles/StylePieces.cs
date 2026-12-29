using System.Collections.Immutable;

namespace Std.Html.Fuzzer.Styles;

// Texts that have special rules in the tokenizer or the parsers of CSS. Each character stands for one byte.
internal static class StylePieces
{
    private static readonly ImmutableArray<string> All =
    [
        // Blocks and everything that ends something.
        "{", "}", "(", ")", "[", "]", ";", ",", ":", "!", "!important", "/", "&", "*", "|", "||", ">", "+", "~", "@", "#", ".", "%", "=", "<", "$", "^",
        "{}", "{};", "()", "[]", ";;", "}}", "))", "/**/", "/*", "*/", "<!--", "-->",

        // Strings, identifiers and escape sequences.
        "\"", "'", "\"a\"", "'a\\'b'", "\"\\\n\"", "\\", "\\0", "\\26 ", "\\110000", "\\D800", "\\\n", "\\}", "--", "--a", "--\\0", "-", "-\\-", "_", "a\\.b", "\\31 a", "\0", "\n", "\r\n", "\f", "\t", " ",
        "\u00C3\u00A9", "\u00F0\u009F\u0098\u0080", "\u00EF\u00BB\u00BF", "\u00ED\u00A0\u0080", "\u00FF",

        // Addresses.
        "url(", "url(a)", "url(a b)", "url('a')", "url(\"a\" b)", "url(\\))", "src('a')", "url(a crossorigin(anonymous))", "url('a' integrity('b'))",

        // Numbers.
        "0", "-0", "+1", ".5", "1.", "1e3", "1e-9", "1e999", "-1e999", "2147483648", "4294967296", "0.0000001", "1px", "1E3PX", "1e3em", "10%", "1n", "2n+1", "2n -1", "-n- 1", "n", "90deg", "1s", "1ms", "2dppx",
        "1fr", "1cqw", "1lh", "1q", "U+0-7F", "u+??????", "U+26-2", "infinity", "NaN", "pi", "e",

        // Words and functions that nearly every value supports.
        "inherit", "initial", "unset", "revert", "revert-layer", "none", "auto", "normal", "var(--a)", "var(--a,)", "var(--a, 1px)", "env(safe-area-inset-top, 1px)", "attr(b)", "attr(b px, 2px)",
        "attr(b type(<length>), 3px)", "attr(b raw-string)", "if(style(--a: 1): 2px; else: 3px)", "if(media(width > 1px): red)", "--f(1, 2)", "--f({1, 2})", "inherit(--a)", "ident('a' 1)",

        // Calculations.
        "calc(", "calc(1px + 2%)", "calc(1px+2%)", "calc(1 / 0)", "calc(-1 * infinity)", "calc(NaN * 1px)", "min(1px, 2em)", "max(", "clamp(none, 1px, 2px)", "round(up, 5px, 2px)", "mod(5, 0)", "rem(-5px, 3px)", "sin(1rad)",
        "atan2(1px, 2px)", "pow(2, 1000)", "sqrt(-1)", "hypot(3px, 4px)", "log(8, 2)", "exp(1)", "abs(-1px)", "sign(1em)", "progress(1px, 0px, 2px)", "calc-size(auto, size * 2)", "sibling-index()", "sibling-count()",
        "random(1px, 2px)", "random(--a element-shared, 0, 1, by 0.1)", "anchor(top, 1px)", "anchor(--a right)", "anchor-size(width)", "tan(90deg)",

        // Colors.
        "red", "transparent", "currentcolor", "#fff", "#ffff", "#1234567", "#12345678", "ffffff", "canvas", "rgb(1, 2, 3)", "rgb(1 2 3 / 50%)", "rgba(1,2,3,.5)", "hsl(120deg 50% 50%)", "hwb(1turn 0% 0%)", "lab(50% 40 -20)",
        "lch(50% none 20)", "oklab(0.5 0.1 0.1)", "oklch(from red l c h)", "color(display-p3 1 0 0)", "color(from red srgb r g calc(b * 2))", "color-mix(in oklch longer hue, red 20%, blue)", "light-dark(red, blue)", "contrast-color(red)",

        // Images and other complex values.
        "linear-gradient(to left top, red, 10%, blue 20% 30%)", "repeating-radial-gradient(circle closest-side at 10px 20%, red, blue)", "conic-gradient(from 90deg at center in hsl, red 0deg 90deg, blue)",
        "-webkit-gradient(linear, left top, right bottom, from(red), color-stop(50%, blue), to(green))", "-webkit-linear-gradient(top, red, blue)", "image-set('a' 1x, url(b) 2x type('image/png'))",
        "-webkit-cross-fade(url(a), url(b), 50%)", "cubic-bezier(0.1, 2, 0.5, -1)", "steps(3, jump-none)", "linear(0, 0.5 25% 75%, 1)", "translate3d(1px, 2%, 3em)", "matrix(1, 0, 0, 1, 2, 3)", "rotate3d(1, 0, 0, 10deg)",
        "blur(2px)", "drop-shadow(1px 1px red)", "circle(farthest-side at right 10px top)", "polygon(evenodd, 0 0, 1px 2%, 3px 4px)", "path('M0 0L1 1z')", "shape(from 0 0, line to 1px 2px, arc by 1px 2px of 3px, close)",
        "inset(1px 2% round 3px / 4px)", "xywh(1px 2px 3px 4px)", "ray(45deg closest-side contain at 1px 2px)", "superellipse(2)", "repeat(2, [a] 1fr [b])", "repeat(auto-fill, minmax(10px, 1fr))", "fit-content(20%)",
        "minmax(min-content, max-content)", "span 2 a", "'a b' '. c'", "[a b]", "counter(a, upper-roman)", "counters(a, '.', disc)", "symbols(cyclic '*' '+')", "scroll(root inline)", "view(block 1px 2px)", "blur(", "format('woff2')",
        "tech(variations)", "local(a b)", "\"wght\" 400", "palette-mix(in lab, light, dark)",

        // Selectors.
        "a", ".b", "#c", "[d]", "[d=e i]", "[d|='e' s]", "*|*", "n|a", "|a", ":hover", "::before", ":before", "::-webkit-foo", ":is(", ":is(a, !)", ":where()", ":not(a b, .c)", ":has(> a, + b)", ":nth-child(2n + 1 of .a, b)",
        ":nth-child(even)", ":nth-of-type(-n+3)", ":lang('de', \"*-CH\")", ":dir(rtl)", ":host(a)", ":host-context(.b)", "::slotted(a)", "::part(a b)", "::highlight(a)", "::cue(b)", "::picker(select)", "::view-transition-group(a.b)",
        ":state(a)", ":unknown", "::unknown", ":active-view-transition-type(a, b)", ":heading(1, 2)", "::scroll-button(left)", "::column::scroll-marker",

        // Rules.
        "@media print", "@media not all and (min-width: 1px)", "@media (1px < width <= 2em) or (color)", "@media screen, (", "@supports (color: red)", "@supports not (a: b)", "@supports selector(a > b)", "@supports font-tech(color-COLRv1)",
        "@container a (width > 1px)", "@container style(--a: b) and scroll-state(stuck: top)", "@layer a.b", "@layer a, b;", "@layer", "@import url(a) layer(b) supports(color: red) print;", "@import 'a';", "@namespace n url(b);",
        "@namespace 'c';", "@charset 'utf-8';", "@font-face", "@keyframes a", "@-webkit-keyframes 'b'", "from, 50%", "entry 10%", "@page a:first", "@top-left-corner", "@property --a", "@counter-style a", "@font-palette-values --b",
        "@font-feature-values a, 'b'", "@swash", "@position-try --c", "@view-transition", "@starting-style", "@scope (a) to (b)", "@scope", "@function --f(--a <length>: 1px, --b type(<color> | none)) returns <length>", "@unknown",
    ];

    // The parts are blocks, declarations and lists.
    public static InputFormat Format { get; } = new(All, "{([;,", "})];,");
}
