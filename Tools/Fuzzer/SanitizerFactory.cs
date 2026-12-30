using System;
using System.Linq;
using HyperText.Dom;
using HyperText.Parsing;

namespace HyperText.Fuzzer;

// Creates sanitizers with random rules.
internal static class SanitizerFactory
{
    private const int MaximumChangeCount = 40;

    private static readonly ElementName[] Elements =
    [
        .. Enum.GetValues<HtmlTag>().Where(tag => tag is not HtmlTag.Unknown).Select(tag => new Document().CreateElement(tag).Name),
        ElementName.Create(MarkupNamespace.Html, "o:p"),
        ElementName.Create(MarkupNamespace.Svg, "a"),
        ElementName.Create(MarkupNamespace.Svg, "foreignObject"),
        ElementName.Create(MarkupNamespace.Svg, "svg"),
        ElementName.Create(MarkupNamespace.MathMl, "math"),
        ElementName.Create(MarkupNamespace.MathMl, "mi"),
    ];

    // The tags that occur in most messages and change the structure of the tree.
    private static readonly ElementName[] FrequentElements =
    [
        .. new[] { "b", "body", "div", "font", "head", "html", "p", "span", "table", "tbody", "td", "template", "tr" }.Select(name => ElementName.Create(MarkupNamespace.Html, name)),
    ];

    private static readonly AttributeName[] Attributes =
    [
        .. new[] { "class", "data-x", "for", "form", "href", "id", "shadowrootmode", "src", "style", "width" }.Select(name => AttributeName.Create(MarkupNamespace.None, name)),
        AttributeName.Create(MarkupNamespace.XLink, "href"),
    ];

    private static readonly string[] InstructionTargets = ["end", "marker", "start", "xml"];

    public static HtmlSanitizer Create(Random random)
    {
        var sanitizer = random.Next(2) == 0
            ? new HtmlSanitizer()
            : HtmlSanitizer.Create(new HtmlSanitizerConfiguration(), random.Next(2) == 0)!;
        var changeCount = random.Next(MaximumChangeCount);
        for (var i = 0; i < changeCount; i++)
        {
            Change(sanitizer, random);
        }

        return sanitizer;
    }

    private static void Change(HtmlSanitizer sanitizer, Random random)
    {
        var element = random.Next(2) == 0
            ? Elements[random.Next(Elements.Length)]
            : FrequentElements[random.Next(FrequentElements.Length)];
        var attribute = Attributes[random.Next(Attributes.Length)];
        var target = InstructionTargets[random.Next(InstructionTargets.Length)];
        var flag = random.Next(2) == 0;
        Action[] changes =
        [
            () => sanitizer.AllowElement(element),
            () => sanitizer.AllowElement(new SanitizerElement(element, [attribute], null)),
            () => sanitizer.AllowElement(new SanitizerElement(element, null, [attribute])),
            () => sanitizer.RemoveElement(element),
            () => sanitizer.ReplaceElement(element),
            () => sanitizer.ReplaceElement(element),
            () => sanitizer.AllowAttribute(attribute),
            () => sanitizer.RemoveAttribute(attribute),
            () => sanitizer.AllowInstruction(target),
            () => sanitizer.RemoveInstruction(target),
            () => sanitizer.SetKeepsComments(flag),
            () => sanitizer.SetKeepsDataAttributes(flag),
            () => sanitizer.SetKeepsJavaScriptAddresses(flag),
            () => sanitizer.RemoveUnsafe(),
        ];
        changes[random.Next(changes.Length)]();
    }
}
