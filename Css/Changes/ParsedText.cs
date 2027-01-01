using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using HyperText.Css.Rules;
using HyperText.Css.Syntax;

namespace HyperText.Css.Changes;

// The text of a style sheet or of a single rule with everything that the parser found in it. It
// never changes, and each change of the text results in a new object.
internal sealed class ParsedText
{
    // In the order of the text
    private readonly List<CssDeclarationSource> _declarations;

    public string Text { get; }

    public ImmutableArray<CssRule> Rules { get; }

    public CssNamespaces Namespaces { get; }

    // The parser for changes of the text
    public CssStyleSheetParser Parser { get; }

    // All blocks in the text have an end.
    public ParsedText(string text, CssStyleSheet sheet, List<CssDeclarationSource> declarations, CssStyleSheetParser parser)
    {
        Text = text;
        Rules = sheet.Rules;
        Namespaces = sheet.Namespaces;
        Parser = parser;
        _declarations = declarations;
    }

    public ImmutableArray<ParsedRule> FindRules()
    {
        return [.. Rules.Select(rule => new ParsedRule(this, rule))];
    }

    // The place of a rule from its first to its last token. For a group of declarations behind a
    // nested rule, the parser also includes the white space around them.
    public CssSourceRange FindRange(CssRule rule)
    {
        if (!RuleStructure.IsDeclarations(rule))
        {
            return rule.Range;
        }

        var declarations = FindDeclarations(rule);
        var end = TextScanner.FindContentEnd(Text, declarations[^1].Range);
        return new CssSourceRange(declarations[0].Range.Start, TextScanner.FindSemicolonEnd(Text, end) ?? end);
    }

    public ReadOnlySpan<char> GetText(CssRule rule)
    {
        var range = FindRange(rule);
        return Text.AsSpan(range.Start, range.End - range.Start);
    }

    // The declarations directly in the block of a rule. Those of the rules in it do not count.
    public List<CssDeclarationSource> FindDeclarations(CssRule rule)
    {
        var declarations = new List<CssDeclarationSource>();
        var children = RuleStructure.FindChildren(rule);
        var childIndex = 0;
        for (var i = FindFirstDeclaration(rule.Range.Start); i < _declarations.Count; i++)
        {
            var start = _declarations[i].Range.Start;
            if (start >= rule.Range.End)
            {
                break;
            }

            while (childIndex < children.Length && children[childIndex].Range.End <= start)
            {
                childIndex++;
            }

            if (childIndex == children.Length || start < children[childIndex].Range.Start)
            {
                declarations.Add(_declarations[i]);
            }
        }

        return declarations;
    }

    // The index of the first declaration that starts at this place or after it
    private int FindFirstDeclaration(int position)
    {
        var low = 0;
        var high = _declarations.Count;
        while (low < high)
        {
            var middle = low + ((high - low) / 2);
            if (_declarations[middle].Range.Start < position)
            {
                low = middle + 1;
            }
            else
            {
                high = middle;
            }
        }

        return low;
    }
}
