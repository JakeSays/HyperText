using System;
using System.Collections.Generic;
using HyperText.Css.Changes;
using HyperText.Css.ObjectModel;
using HyperText.Css.Rules;
using HyperText.Css.Syntax;

namespace HyperText.Css;

/// <summary>Parses style sheets.</summary>
/// <remarks>
/// <para>
/// The result is an object model whose rules and declarations an application can read and change.
/// The style sheets of a document do not need this class: they are available through the property
/// <c>StyleSheet</c> of a <c>&lt;style&gt;</c> element.
/// </para>
/// <para>An instance can be used by several threads at the same time.</para>
/// </remarks>
public sealed class CssStyleSheetParser
{
    private readonly CssParserContext _context;

    // The URI of the file that contains the CSS, or null if the CSS is not in a file of its own.
    internal string? BaseUri => _context.BaseUri;

    /// <summary>Creates a parser.</summary>
    /// <param name="options">The limits, or null for the default of each.</param>
    public CssStyleSheetParser(CssParserOptions? options = null)
        : this(new CssParserContext(true, false, options ?? CssParserOptions.Default))
    {
    }

    internal CssStyleSheetParser(CssParserContext context)
    {
        _context = context;
    }

    /// <summary>Parses a style sheet that does not belong to a document.</summary>
    /// <param name="text">The CSS.</param>
    /// <returns>
    /// The style sheet. CSS does not have errors that make a whole style sheet invalid. Parts that
    /// are not valid stay in the text, but not in the rules.
    /// </returns>
    public StyleSheet Parse(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return Parse(text, null);
    }

    // The style sheet and the text in the source follow each other's changes.
    internal StyleSheet Parse(string text, SheetSource? source)
    {
        return new StyleSheet(new SheetEditor(ParseText(text), text, source));
    }

    // Everything that is still open at the end of the text gets its end.
    internal ParsedText ParseText(string text)
    {
        return ParseCompleteText(CssUnfinishedText.Complete(text, true), null);
    }

    // Parses a single rule for a style sheet that already has these namespaces. The result is null
    // if the text is anything else than one valid rule.
    internal ParsedRule? ParseRule(string text, CssNamespaces namespaces)
    {
        var content = ParseCompleteText(text, namespaces);
        return content.Rules is [var rule] && rule.Range.Start == 0 && rule.Range.End == text.Length
            ? new ParsedRule(content, rule)
            : null;
    }

    // Parses the content of a block or of a "style" attribute. Which declarations are possible
    // depends on the kind of the rule.
    internal List<CssDeclarationSource> ParseDeclarations(string text, CssRuleKind kind)
    {
        var declarations = new List<CssDeclarationSource>();
        new CssRuleParser(text, _context, declarations).ReadDeclarations(kind);
        return declarations;
    }

    // The result is null if the text is anything else than one valid declaration.
    internal CssDeclarationSource? ParseDeclaration(string text, CssRuleKind kind)
    {
        return ParseDeclarations(text, kind) is [{ Range.Start: 0 } declaration] && TextScanner.FindSpaceEnd(text, declaration.Range.End) == text.Length
            ? declaration
            : null;
    }

    private ParsedText ParseCompleteText(string text, CssNamespaces? namespaces)
    {
        var declarations = new List<CssDeclarationSource>();
        var sheet = new CssRuleParser(text, _context, declarations, namespaces).ReadStyleSheet();
        return new ParsedText(text, sheet, declarations, this);
    }
}
