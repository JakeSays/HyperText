using System;
using HyperText.Dom;
using HyperText.Parsing;

namespace HyperText.Fuzzer;

// Creates cases for the parsers of HTML and XML.
internal sealed class MessageCaseFactory : CaseFactory
{
    private const int MaximumMutationCount = 12;

    // One in this many cases differs from what is usual.
    private const int UnusualCharsetRatio = 4;
    private const int SmallLimitRatio = 8;
    private const int MaximumSmallLimit = 200;
    private const int SanitizerRatio = 3;

    private static readonly HtmlParserOptions UsualOptions = new();

    private static readonly Mutation[] Mutations = Enum.GetValues<Mutation>();

    // Null stands for a message that does not declare one.
    private static readonly string?[] Charsets =
    [
        null, "", "utf-8", "us-ascii", "iso-8859-1", "iso-8859-8-i", "koi8-r", "gb2312", "gb18030", "big5", "euc-jp", "iso-2022-jp", "shift_jis", "euc-kr",
        "utf-16", "utf-16be", "iso-2022-kr", "x-user-defined", "unknown-8bit",
    ];

    private static readonly HtmlTag[] ContextTags =
    [
        HtmlTag.Div, HtmlTag.Body, HtmlTag.Html, HtmlTag.Head, HtmlTag.Table, HtmlTag.Tbody, HtmlTag.Tr, HtmlTag.Td, HtmlTag.Colgroup, HtmlTag.Caption,
        HtmlTag.Select, HtmlTag.Template, HtmlTag.Frameset, HtmlTag.Form, HtmlTag.Title, HtmlTag.Textarea, HtmlTag.Style, HtmlTag.Script, HtmlTag.Noscript, HtmlTag.Plaintext,
    ];

    private static readonly string[] SvgContextNames = ["svg", "foreignObject", "title", "path"];

    private readonly SeedSource _seeds;

    public override int SeedFileCount => _seeds.FileCount;

    public MessageCaseFactory(SeedSource seeds)
    {
        _seeds = seeds;
    }

    public override FuzzCase Create(int number)
    {
        var random = new Random(number);
        var seed = _seeds.Load(random);
        var mutator = new InputMutator(random, MarkupPieces.Format, seed.Bytes);
        var mutationCount = random.Next(1, MaximumMutationCount + 1);
        for (var i = 0; i < mutationCount; i++)
        {
            var mutation = Mutations[random.Next(Mutations.Length)];
            var otherSeed = mutation is Mutation.Splice
                ? _seeds.Load(random)
                : seed;
            mutator.Apply(mutation, otherSeed.Bytes);
        }

        var charset = random.Next(UnusualCharsetRatio) == 0
            ? Charsets[random.Next(Charsets.Length)]
            : seed.Charset;
        var context = CreateContext(random);
        var hasSmallLimits = random.Next(SmallLimitRatio) == 0;
        var maximumNodeCount = hasSmallLimits
            ? random.Next(1, MaximumSmallLimit)
            : UsualOptions.MaximumNodeCount;
        var maximumOpenElementCount = hasSmallLimits
            ? random.Next(1, MaximumSmallLimit)
            : UsualOptions.MaximumOpenElementCount;
        var maximumTreeDepth = hasSmallLimits
            ? random.Next(1, MaximumSmallLimit)
            : UsualOptions.MaximumTreeDepth;
        var sanitizer = random.Next(SanitizerRatio) == 0
            ? SanitizerFactory.Create(random)
            : null;
        var options = new HtmlParserOptions(maximumNodeCount, maximumOpenElementCount, maximumTreeDepth, sanitizer: sanitizer);
        return new MessageCase(number, mutator.ToArray(), charset, context, options, sanitizer?.GetConfiguration());
    }

    private static Element CreateContext(Random random)
    {
        var document = new Document();
        var index = random.Next(ContextTags.Length + SvgContextNames.Length);
        if (index < ContextTags.Length)
        {
            return document.CreateElement(ContextTags[index]);
        }

        var name = document.GetElementName(MarkupNamespace.Svg, SvgContextNames[index - ContextTags.Length]);
        return document.CreateElement(name);
    }
}
