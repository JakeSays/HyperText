using HyperText.Fuzzer.Styles;

namespace HyperText.Fuzzer;

// The languages of the fuzzer for HyperText itself
internal static class HtmlFuzzer
{
    // Messages, which are parsed as XML as well
    public static readonly InputKind Html = new("html", static directories => new MessageCaseFactory(new SeedSource(directories)));

    // Style sheets and "style" attributes
    public static readonly InputKind Css = new("css", static directories => new StyleCaseFactory(new StyleSeedSource(directories)));

    public static readonly FuzzerDescription Description = new(
        "html-fuzzer",
        """
        Changes HTML messages or style sheets at random, and checks that the library creates a valid result in time.
        The seeds are all .eml and .html files in the seed directories, or built-in messages if there are none. For style sheets, .css files count too.
        """,
        [Html, Css]);
}
