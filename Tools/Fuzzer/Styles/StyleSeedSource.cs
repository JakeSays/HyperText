using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Text;
using System.Threading;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Parsing;

namespace HyperText.Fuzzer.Styles;

// Loads style sheets from files, or from the elements and attributes of messages.
internal sealed class StyleSeedSource
{
    private const string StyleSheetExtension = ".css";

    private static readonly string[] BuiltInStyleSheets =
    [
        """
        /* A typical newsletter */
        @import url("https://example.com/font.css") screen;
        @import 'print.css' layer(base.print) supports(display: grid) print and (min-width: 10cm);
        @namespace svg url(http://www.w3.org/2000/svg);
        <!--
        @media only screen and (max-width:600px), print { table[class=body] .container { width: 100% !important; padding: 0 !important } u ~ div .x { display: none !important } }
        @media (prefers-color-scheme: dark) { .dark { background-color: #1a1a1a !important; color: #fff } }
        -->
        body, td, p { margin: 0; padding: 0 0 10px; font: italic bold 12px/1.5 "Segoe UI", Arial, sans-serif; mso-line-height-rule: exactly; -webkit-text-size-adjust: 100% }
        a:link, a:visited { color: #0563C1; text-decoration: underline dotted red 2px }
        a[href^="http"]:not(.button):hover > span::after { content: "\2192" counter(item, upper-roman) attr(title); background: url(a.png) right 10px bottom 5px / cover no-repeat fixed, linear-gradient(to right, red, blue 50%) }
        .button { border: 1px solid rgba(0, 0, 0, .2); border-radius: 4px 5px / 10%; box-shadow: inset 0 1px 2px #000, 0 0 5px 3px hsl(120deg 50% 50% / 0.5) }
        img { width: expression(this.width > 600 ? 600 : true); filter: alpha(opacity=50); *zoom: 1; _height: 1% }
        """,
        """
        @layer reset, base.theme;
        @layer base { :root { --main: #abc; --gap: calc(1rem + 2vw); --list: a, b; --empty:; --block: { a: b } } }
        .card { color: var(--main, red); margin: var(--gap) auto; container: card / inline-size;
            & > .title:is(h1, h2):nth-child(2n + 1 of .a) { width: min(100%, 20em); &:hover { opacity: 0.5 } }
            @media (width >= 600px) { display: grid; grid: [start] "a b" 1fr [mid] "c c" minmax(10px, auto) [end] / repeat(2, 1fr) }
            @container card (inline-size > 30em) and (not style(--main: red)) { transform: translate(10px, 5%) rotate(45deg) scale(1.2) }
            top: 1px;
        }
        @supports (display: grid) and (not (display: inline-grid)) or selector(:has(> a)) { .grid { grid-area: 1 / 2 / span 3 / a 2; gap: 1em 2% } }
        @scope (.start) to (.end, .stop) { :scope { color: red } img { object-fit: cover; object-position: right 10% top } }
        @starting-style { .new { opacity: 0; translate: 0 10px } }
        @function --double(--x <length>: 1px, --y type(<number> | none)) returns <length> { --z: 2; @media print { result: 0px } result: calc(var(--x) * var(--z)) }
        @property --size { syntax: "<length>+ | auto"; inherits: false; initial-value: 1px 2px }
        """,
        """
        @font-face { font-family: "My Font"; src: local(Arial), url(a.woff2) format("woff2") tech(variations, color-COLRv1); font-weight: 100 900; unicode-range: U+0-7F, U+4??; font-display: swap; size-adjust: 90% }
        @font-feature-values My Font, "Other" { @styleset { nice: 1 2; bold: 12 } @swash { x: 1 } }
        @font-palette-values --dark { font-family: "My Font"; base-palette: 1; override-colors: 0 red, 1 color(display-p3 0 1 0) }
        @counter-style stars { system: additive; additive-symbols: 10 "**", 1 "*"; prefix: "("; suffix: ") "; range: 1 100, 200 infinite; pad: 3 "0"; negative: "-" "!"; fallback: disc; speak-as: auto }
        @keyframes fade { from { opacity: 0; animation-timing-function: cubic-bezier(.1, .2, .3, 1) } 50%, 70.5% { opacity: .5 } to { opacity: 1 } entry 10% { left: 0 } }
        @-webkit-keyframes "old" { 0% { -webkit-transform: none } }
        @page chapter:first { size: A4 landscape; margin: 2cm; @top-left { content: "Page " counter(page) } @bottom-right-corner { color: red } }
        @position-try --below { position-area: bottom span-all; margin: 1px }
        @view-transition { navigation: auto; types: slide, fade }
        .a { animation: 3s ease-in 1s 2 reverse both paused fade, 1s linear(0, .5 20% 30%, 1) old; animation-timeline: view(inline 10% auto), --t; transition: opacity 1s allow-discrete, all .5s steps(3, jump-both) 1s }
        .b { clip-path: polygon(nonzero, 0 0, 100% 0, 50% calc(100% - 10px)) border-box; shape-outside: circle(50% at 10px 20%); offset: path("M0 0 C 1 1, 2 2, 3 3 a1 1 0 01 5 5z") 50% auto / center; mask: url(#m) alpha, none }
        .c { color: color-mix(in oklch longer hue, red 20%, rgb(from blue r g calc(b / 2))); background-image: image-set("a.png" 1x, url(b.avif) type("image/avif") 2x); filter: blur(2px) drop-shadow(1px 1px 2px red) }
        .d { inset: anchor(--x bottom, 1px) anchor-size(width) auto; position-try: most-width --below flip-block, flip-inline; width: calc-size(auto, round(up, size, 10px)); height: random(--k element-shared, 1px, 10px, by 2px) }
        .e { font-variant: small-caps oldstyle-nums stylistic(a) east-asian; font-feature-settings: "liga" off, "ss01" 2; quotes: "\201C" "\201D"; list-style: square inside url(b); text-emphasis: open sesame blue; will-change: top, contents }
        svg|a, *|b, ::slotted(.x), ::part(a b), :host(.y) > p, ::highlight(z), :lang("de", "*-CH"), [svg|c="d" i], .\31 a\.b, #\0000e9 { all: unset }
        """,
    ];

    private readonly List<string> _paths;

    public int FileCount => _paths.Count;

    public StyleSeedSource(ImmutableArray<string> directories)
    {
        _paths = Seed.FindFiles(directories, StyleSheetExtension);
    }

    public byte[] Load(Random random)
    {
        var styles = _paths.Count == 0
            ? null
            : ReadStyles(_paths[random.Next(_paths.Count)]);
        return styles ?? Encoding.UTF8.GetBytes(BuiltInStyleSheets[random.Next(BuiltInStyleSheets.Length)]);
    }

    // The result is null for a file that lacks styles.
    private static byte[]? ReadStyles(string path)
    {
        if (Path.GetExtension(path) is StyleSheetExtension)
        {
            return File.ReadAllBytes(path);
        }

        if (Seed.Read(path) is not { } seed)
        {
            return null;
        }

        var markup = HtmlDecoder.Decode(seed.Bytes, seed.Charset).Text;
        var document = new HtmlParser(new HtmlParserOptions()).ParseDocument(markup, CancellationToken.None).Document;
        var styles = new StringBuilder();
        foreach (var node in document.Descendants)
        {
            if (node is StyleElement sheet)
            {
                styles.Append(sheet.TextContent).Append('\n');
            }

            if (node is Element element && element.GetAttribute("style") is { } attribute)
            {
                styles.Append("a{").Append(attribute).Append("}\n");
            }
        }

        return styles.Length == 0
            ? null
            : Encoding.UTF8.GetBytes(styles.ToString());
    }
}
