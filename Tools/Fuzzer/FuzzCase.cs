using Std.Html.Dom;
using Std.Html.Parsing;

namespace Std.Html.Fuzzer;

internal sealed class FuzzCase
{
    public int Number { get; }

    public byte[] Bytes { get; }

    public string? Charset { get; }

    // For the second run, in which the message is parsed as a fragment.
    public Element ContextElement { get; }

    public HtmlParserOptions ParserOptions { get; }

    // The rules of the sanitizer in the options, or null if there is none.
    public HtmlSanitizerConfiguration? SanitizerRules { get; }

    public FuzzCase(int number, byte[] bytes, string? charset, Element contextElement, HtmlParserOptions parserOptions, HtmlSanitizerConfiguration? sanitizerRules)
    {
        Number = number;
        Bytes = bytes;
        Charset = charset;
        ContextElement = contextElement;
        ParserOptions = parserOptions;
        SanitizerRules = sanitizerRules;
    }
}
