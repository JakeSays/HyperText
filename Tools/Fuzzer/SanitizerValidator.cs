using System;
using System.Buffers;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using HyperText.Dom;
using HyperText.Parsing;

namespace HyperText.Fuzzer;

// Checks that a tree only contains what the rules of a sanitizer keep. This class uses the published rules, not the code
// of the sanitizer itself.
internal sealed class SanitizerValidator
{
    private const string JavaScriptScheme = "javascript:";
    private const string DataAttributePrefix = "data-";

    // Browsers skip these in front of an address.
    private static readonly SearchValues<char> SkippedCharacters = SearchValues.Create([.. Enumerable.Range(0, ' ' + 1).Select(code => (char)code)]);

    private readonly HtmlSanitizerConfiguration _rules;
    private readonly Dictionary<ElementName, SanitizerElement>? _allowedElements;
    private readonly HashSet<ElementName>? _removedElements;
    private readonly HashSet<ElementName> _replacedElements;
    private readonly HashSet<AttributeName>? _allowedAttributes;
    private readonly HashSet<AttributeName>? _removedAttributes;

    // For the configuration of a sanitizer, which specifies everything.
    public SanitizerValidator(HtmlSanitizerConfiguration rules)
    {
        _rules = rules;
        _allowedElements = rules.AllowedElements?.ToDictionary(element => element.Name);
        _removedElements = rules.RemovedElements?.ToHashSet();
        _replacedElements = rules.ReplacedElements!.ToHashSet();
        _allowedAttributes = rules.AllowedAttributes?.ToHashSet();
        _removedAttributes = rules.RemovedAttributes?.ToHashSet();
    }

    // Returns null if the node can be in the tree.
    public string? FindProblem(Node node)
    {
        // Browsers do not sanitize what is next to the <html> element.
        var isOutside = node.Parent is Document;
        return node switch
        {
            Element element => FindElementProblem(element),
            Comment when !isOutside && _rules.KeepsComments is not true => "The sanitizer kept a comment.",
            ProcessingInstruction instruction when !isOutside && !IsInstructionKept(instruction.Target) => $"The sanitizer kept the processing instruction '{instruction.Target}'.",
            _ => null,
        };
    }

    private bool IsInstructionKept(string target)
    {
        return _rules.AllowedInstructions?.Contains(target) ?? !_rules.RemovedInstructions!.Contains(target);
    }

    private string? FindElementProblem(Element element)
    {
        var rule = _allowedElements?.GetValueOrDefault(element.Name);
        var isRemoved = _removedElements?.Contains(element.Name) ?? rule is null;
        if (isRemoved || _replacedElements.Contains(element.Name))
        {
            return $"The sanitizer kept the element '{element.Name}'.";
        }

        foreach (var attribute in element.Attributes.Entries)
        {
            if (!IsAttributeKept(attribute.Name, rule))
            {
                return $"The sanitizer kept the attribute '{attribute.Name}' of '{element.Name}'.";
            }
        }

        var address = element.Tag is HtmlTag.A
            ? element.GetAttribute(HtmlAttribute.Href)
            : null;
        return _rules.KeepsJavaScriptAddresses is not true && IsJavaScriptAddress(address)
            ? "The sanitizer kept a script in a link."
            : null;
    }

    private bool IsAttributeKept(AttributeName name, SanitizerElement? rule)
    {
        if (rule?.RemovedAttributes?.Contains(name) is true)
        {
            return false;
        }

        if (rule?.AllowedAttributes?.Contains(name) is true)
        {
            return true;
        }

        if (_allowedAttributes is not null)
        {
            var isData = name.Namespace is MarkupNamespace.None && name.LocalName.StartsWith(DataAttributePrefix, StringComparison.Ordinal);
            return _allowedAttributes.Contains(name) || (isData && _rules.KeepsDataAttributes is true);
        }

        // If the general list contains the removed attributes, a list of allowed ones can only belong to the element.
        return rule?.AllowedAttributes is null && !_removedAttributes!.Contains(name);
    }

    private static bool IsJavaScriptAddress(string? address)
    {
        if (address is null)
        {
            return false;
        }

        var text = string.Concat(address.Split('\t', '\n', '\r'));
        var start = text.AsSpan().IndexOfAnyExcept(SkippedCharacters);
        return start >= 0 && text.AsSpan(start).StartsWith(JavaScriptScheme, StringComparison.OrdinalIgnoreCase);
    }
}
