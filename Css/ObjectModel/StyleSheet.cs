using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using HyperText.Css.Rules;
using HyperText.Css.Syntax;
using HyperText.Dom;

namespace HyperText.Css.ObjectModel;

/// <summary>A style sheet whose rules an application can read and change.</summary>
/// <remarks>
/// <para>
/// There are three ways to get one: the property <c>StyleSheet</c> of a <c>&lt;style&gt;</c>
/// element, the method <c>FindStyleSheets</c> of the classes for styles and rendering, and
/// <see cref="Parse" /> for a text of the application.
/// </para>
/// <para>
/// Each change only affects a small part of the text. Comments, the format and rules that the
/// parser does not understand stay as they are. In a document, the new text is directly in the
/// <c>&lt;style&gt;</c> element, so it is also there when the application saves the document. If
/// the application changes the text of the element instead, the rules follow that.
/// </para>
/// <para>Like the document, a style sheet is for a single thread.</para>
/// </remarks>
public sealed class StyleSheet : RuleContainer
{
    private readonly SheetSource? _source;

    // In the order of the text
    private List<SheetRule> _sheetRules = [];

    // The text with the ends of all blocks. Everything that an application adds has to be after the
    // end of the last block, and not in it.
    private string _text = "";

    // The text in the document or from the application. Usually, both are the same.
    private string _originalText = "";

    private CssNamespaces _namespaces = new();

    // Whether the text can contain a rule such as "@import" at a wrong place, which would become
    // valid after the removal of others.
    private bool _hasIgnoredRules;

    /// <summary>
    /// The URI of the file, or null for a <c>&lt;style&gt;</c> element and for a text of the
    /// application.
    /// </summary>
    public string? Uri => Context.BaseUri;

    /// <summary>
    /// The <c>&lt;style&gt;</c> element that contains the style sheet, or the <c>&lt;link&gt;</c>
    /// element that refers to it. It is null for a style sheet that another one imports, and for a
    /// text of the application.
    /// </summary>
    public Element? OwnerElement => _source?.Element;

    internal CssParserContext Context { get; }

    private protected override bool CanContainRules => true;

    internal StyleSheet(string text, CssParserContext context, SheetSource? source)
    {
        Context = context;
        _source = source;
        Read(text, null);
    }

    /// <summary>Reads a style sheet that does not belong to a document.</summary>
    /// <param name="text">The CSS.</param>
    /// <param name="options">The limits of the parser, or null for the default of each.</param>
    /// <returns>
    /// The style sheet. CSS does not have errors that make a whole style sheet invalid.
    /// </returns>
    public static StyleSheet Parse(string text, CssParserOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(text);
        return new StyleSheet(text, new CssParserContext(true, false, options ?? CssParserOptions.Default), null);
    }

    /// <summary>Returns the text of the style sheet with all changes.</summary>
    /// <returns>The CSS.</returns>
    public override string ToString()
    {
        Refresh();
        return _originalText;
    }

    internal override StyleSheet FindStyleSheet()
    {
        return this;
    }

    internal override void Refresh()
    {
        if (_source?.FindOtherText(_originalText) is { } text)
        {
            Read(text, null);
        }
    }

    // Changes a rule directly in this style sheet, or something in it. The places of the changes
    // are those in the text that the rule has as its source. The result is false if the new text
    // has other rules than those that the change describes. Then everything stays as it is.
    internal bool ChangeRule(StyleSheetRule rule, TextEdits edits, StructureChange change)
    {
        if (_source is { IsElementContent: true })
        {
            edits.ProtectEndTags();
        }

        var index = Rules.IndexOf(rule);
        var oldRule = _sheetRules[index].Rule;
        var range = _sheetRules[index].Range;
        var text = edits.Apply(oldRule.Source.Text, oldRule.Node.Range);
        if (RuleStructure.DependsOnOrder(oldRule.Node))
        {
            return ChangeAll(range, text, change);
        }

        if (ParseRule(text) is not { } newRule || !RuleStructure.Matches(oldRule, newRule, change))
        {
            return false;
        }

        _sheetRules[index] = new SheetRule(newRule, range.Start);
        ReplaceText(range, text, index + 1);
        rule.Update(newRule, change);
        _source?.ChangeText(_text);
        return true;
    }

    private protected override ImmutableArray<ParsedRule> FindChildren()
    {
        return [.. _sheetRules.Select(static sheetRule => sheetRule.Rule)];
    }

    private protected override bool Insert(int index, string rule)
    {
        var usedRule = _source is { IsElementContent: true }
            ? InsertedText.ProtectEndTag(rule)
            : rule;
        var insertion = CreateEditor().FindInsertion(index);
        var change = new StructureChange(null, index, 0, 1);

        // The parser would add the namespace to those of the style sheet.
        if (InsertedText.IsNamespace(usedRule))
        {
            return ChangeAll(insertion.Range, insertion.CreateText(usedRule), change);
        }

        if (ParseRule(usedRule) is not { } newRule)
        {
            return false;
        }

        if (RuleStructure.DependsOnOrder(newRule.Node))
        {
            return ChangeAll(insertion.Range, insertion.CreateText(usedRule), change);
        }

        // These rules must be in front of all others.
        if (_sheetRules.FindIndex(index, static sheetRule => sheetRule.Rule.Node is CssImportRule or CssNamespaceRule) >= 0)
        {
            return false;
        }

        _sheetRules.Insert(index, new SheetRule(newRule, insertion.Range.Start + insertion.Before.Length));
        ReplaceText(insertion.Range, insertion.CreateText(usedRule), index + 1);
        ReplaceRules(change, [newRule]);
        _source?.ChangeText(_text);
        return true;
    }

    private protected override bool Remove(int index)
    {
        var range = CreateEditor().FindRemoval(index);
        var change = new StructureChange(null, index, 1, 0);
        if (_hasIgnoredRules || RuleStructure.DependsOnOrder(_sheetRules[index].Rule.Node))
        {
            return ChangeAll(range, "", change);
        }

        _sheetRules.RemoveAt(index);
        ReplaceText(range, "", index);
        ReplaceRules(change, []);
        _source?.ChangeText(_text);
        return true;
    }

    private RuleEditor CreateEditor()
    {
        return new RuleEditor(_text, null, _sheetRules.Count, index => _sheetRules[index].Range);
    }

    // The result is null if the text is anything else than one valid rule.
    private ParsedRule? ParseRule(string text)
    {
        var parsed = ParsedText.Parse(text, Context, _namespaces);
        return parsed.Rules is [var rule] && rule.Range.Start == 0 && rule.Range.End == text.Length
            ? new ParsedRule(parsed, rule)
            : null;
    }

    // Replaces a part of the text, and moves all rules behind it. The first of them has this index.
    private void ReplaceText(CssSourceRange range, string text, int nextIndex)
    {
        _text = string.Concat(_text.AsSpan(0, range.Start), text, _text.AsSpan(range.End));
        _originalText = _text;
        var distance = text.Length - (range.End - range.Start);
        for (var i = nextIndex; i < _sheetRules.Count; i++)
        {
            _sheetRules[i] = _sheetRules[i].Move(distance);
        }
    }

    // Reads the whole text again. This is only necessary for rules that have an influence on
    // others.
    private bool ChangeAll(CssSourceRange range, string text, StructureChange change)
    {
        var newText = string.Concat(_text.AsSpan(0, range.Start), text, _text.AsSpan(range.End));
        if (!Read(newText, change))
        {
            return false;
        }

        _source?.ChangeText(_text);
        return true;
    }

    // If the change is null, somebody else changed the text, and every result is possible.
    private bool Read(string text, StructureChange? change)
    {
        var parsed = ParsedText.Parse(CssUnfinishedText.Complete(text, true), Context);
        var oldRules = FindChildren();
        var newRules = parsed.Rules.Select(rule => new ParsedRule(parsed, rule)).ToImmutableArray();
        if (change is { } knownChange && !RuleStructure.Matches(oldRules, newRules, null, knownChange))
        {
            return false;
        }

        _text = parsed.Text;
        _originalText = text;
        _namespaces = parsed.Namespaces;
        _sheetRules = [.. newRules.Select(static rule => new SheetRule(rule, rule.Node.Range.Start))];
        _hasIgnoredRules = HasIgnoredRules();

        // The document notifies its observers of a new text later, and those can already use the
        // rules.
        UpdateRules(oldRules, newRules, null, change);
        return true;
    }

    // Whether a rule with a name can be between the others. Most style sheets only have white space
    // and comments there.
    private bool HasIgnoredRules()
    {
        var position = 0;
        foreach (var sheetRule in _sheetRules)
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
