using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using HyperText.Css.Rules;
using HyperText.Css.Syntax;
using HyperText.Dom;

namespace HyperText.Css.Changes;

// The current text of a style sheet with the rules in it. All changes of the object model happen
// here. Each method for a change returns what is different now, or null if the change is not
// possible. Then everything stays as it is.
internal sealed class SheetEditor
{
    private readonly CssStyleSheetParser _parser;
    private readonly SheetSource? _source;

    // In the order of the text
    private List<SheetRule> _rules = [];

    // The text with the ends of all blocks. Everything that an application adds has to be after the
    // end of the last block, and not in it.
    private string _text = "";

    private CssNamespaces _namespaces = new();

    // Whether the text can contain a rule such as "@import" at a wrong place, which would become
    // valid after the removal of others.
    private bool _hasIgnoredRules;

    public string? Uri => _parser.BaseUri;

    // The element that contains the style sheet or refers to it
    public Element? Element => _source?.Element;

    // The text in the document or from the application. Usually, it is the same as the one with the
    // ends of all blocks.
    public string OriginalText { get; private set; } = "";

    public ImmutableArray<ParsedRule> Rules => [.. _rules.Select(static sheetRule => sheetRule.Rule)];

    private bool IsElementContent => _source is { IsElementContent: true };

    public SheetEditor(ParsedText content, string originalText, SheetSource? source)
    {
        _parser = content.Parser;
        _source = source;
        ReplaceAll(content, originalText);
    }

    // Applies a change that somebody else made in the document. The result is false if there is
    // none.
    public bool Refresh()
    {
        if (_source?.FindOtherText(OriginalText) is not { } text)
        {
            return false;
        }

        ReplaceAll(_parser.ParseText(text), text);
        return true;
    }

    // Puts the current text into the document. This notifies observers of the application, which
    // can already use the new rules.
    public void UpdateSource()
    {
        _source?.ChangeText(_text);
    }

    // Changes a rule directly in the style sheet, or something in it. The places of the edits are
    // those in the text that the rule has as its source. The new text must not have other rules
    // than those that the change describes.
    public SheetChange? ChangeRule(int index, TextEdits edits, StructureChange change)
    {
        if (IsElementContent)
        {
            edits.ProtectEndTags();
        }

        var oldRule = _rules[index].Rule;
        var range = _rules[index].Range;
        var text = edits.Apply(oldRule.Source.Text, oldRule.Node.Range);
        if (RuleStructure.DependsOnOrder(oldRule.Node))
        {
            return ChangeAll(range, text, change);
        }

        if (_parser.ParseRule(text, _namespaces) is not { } newRule || !RuleStructure.Matches(oldRule, newRule, change))
        {
            return null;
        }

        _rules[index] = new SheetRule(newRule, range.Start);
        ReplaceText(range, text, index + 1);
        return new SheetChange(change, [newRule], index);
    }

    public SheetChange? InsertRule(int index, string text)
    {
        if (InsertedText.CompleteRule(text) is not { } rule)
        {
            return null;
        }

        if (IsElementContent)
        {
            rule = InsertedText.ProtectEndTag(rule);
        }

        var insertion = CreateRuleEditor().FindInsertion(index);
        var change = new StructureChange(null, index, 0, 1);

        // The parser would add the namespace to those of the style sheet.
        if (InsertedText.IsNamespace(rule))
        {
            return ChangeAll(insertion.Range, insertion.CreateText(rule), change);
        }

        if (_parser.ParseRule(rule, _namespaces) is not { } newRule)
        {
            return null;
        }

        if (RuleStructure.DependsOnOrder(newRule.Node))
        {
            return ChangeAll(insertion.Range, insertion.CreateText(rule), change);
        }

        // These rules must be in front of all others.
        if (_rules.FindIndex(index, static sheetRule => sheetRule.Rule.Node is CssImportRule or CssNamespaceRule) >= 0)
        {
            return null;
        }

        _rules.Insert(index, new SheetRule(newRule, insertion.Range.Start + insertion.Before.Length));
        ReplaceText(insertion.Range, insertion.CreateText(rule), index + 1);
        return new SheetChange(change, [newRule], index);
    }

    public SheetChange? RemoveRule(int index)
    {
        var range = CreateRuleEditor().FindRemoval(index);
        var change = new StructureChange(null, index, 1, 0);
        if (_hasIgnoredRules || RuleStructure.DependsOnOrder(_rules[index].Rule.Node))
        {
            return ChangeAll(range, "", change);
        }

        _rules.RemoveAt(index);
        ReplaceText(range, "", index);
        return new SheetChange(change, [], index);
    }

    private RuleEditor CreateRuleEditor()
    {
        return new RuleEditor(_text, _rules.Count, index => _rules[index].Range);
    }

    // Replaces a part of the text, and moves all rules behind it. The first of them has this index.
    private void ReplaceText(CssSourceRange range, string text, int nextIndex)
    {
        _text = string.Concat(_text.AsSpan(0, range.Start), text, _text.AsSpan(range.End));
        OriginalText = _text;
        var distance = text.Length - (range.End - range.Start);
        for (var i = nextIndex; i < _rules.Count; i++)
        {
            _rules[i] = _rules[i].Move(distance);
        }
    }

    // Parses the whole text again. This is only necessary for rules that have an influence on
    // others.
    private SheetChange? ChangeAll(CssSourceRange range, string text, StructureChange change)
    {
        var newText = string.Concat(_text.AsSpan(0, range.Start), text, _text.AsSpan(range.End));
        var content = _parser.ParseText(newText);
        var newRules = content.FindRules();
        if (!RuleStructure.Matches(Rules, newRules, null, change))
        {
            return null;
        }

        ReplaceAll(content, newText);
        return new SheetChange(change, newRules, 0);
    }

    private void ReplaceAll(ParsedText content, string originalText)
    {
        _text = content.Text;
        OriginalText = originalText;
        _namespaces = content.Namespaces;
        _rules = [.. content.FindRules().Select(static rule => new SheetRule(rule, rule.Node.Range.Start))];
        _hasIgnoredRules = HasIgnoredRules();
    }

    // Whether a rule with a name can be between the others. Most style sheets only have white space
    // and comments there.
    private bool HasIgnoredRules()
    {
        var position = 0;
        foreach (var sheetRule in _rules)
        {
            if (_text.AsSpan(position, sheetRule.Range.Start - position).Contains('@'))
            {
                return true;
            }

            position = sheetRule.Range.End;
        }

        return _text.AsSpan(position).Contains('@');
    }
}
