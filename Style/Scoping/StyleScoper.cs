using System.Collections.Generic;
using System.Collections.Immutable;
using System.Text;
using Std.Html.Css;
using Std.Html.Css.Properties;
using Std.Html.Css.Rules;
using Std.Html.Css.Selectors;
using Std.Html.Css.Syntax;
using Std.Html.Dom;
using Std.Html.Style.Attributes;

namespace Std.Html.Style.Scoping;

// Writes the style sheets of a document for another one, in which they only apply inside of a certain element. The output contains
// nothing but valid rules, because a text that only another program understands could affect the rest of the other document.
internal sealed class StyleScoper
{
    // Style sheets can import each other in a circle.
    private const int MaximumImportDepth = 32;

    private const char BlockStart = '{';
    private const char BlockEnd = '}';

    private readonly StyleEngine _engine;
    private readonly StringBuilder _output = new();
    private readonly StyleTextCopier _copier;

    // This is null for selectors that already have their class.
    private readonly SelectorScoper? _selectors;

    private int _importDepth;

    // The class is null if the rules already belong to a certain element.
    public StyleScoper(StyleEngine engine, string? className)
    {
        _engine = engine;
        _copier = new StyleTextCopier(engine.Document, _output, FindRootFontSize(engine));
        _selectors = className is null
            ? null
            : new SelectorScoper(engine.Document, className);
    }

    // The result can be empty.
    public string Write(CssStyleSheet sheet)
    {
        _output.Clear();
        WriteRules(sheet.Rules, sheet);
        return FinishText();
    }

    // Only declarations, for the outermost elements or for an attribute
    public string WriteAttribute(string text)
    {
        _output.Clear();
        _copier.Copy(text, new CssSourceRange(0, text.Length), null, true);
        return FinishText().Trim();
    }

    // The effect of old attributes of the body, such as "bgcolor", which other elements do not have. The rule has to come first.
    public string WriteBodyAttributes(Element body)
    {
        const string BodySelector = "body";
        if (LegacyAttributes.CreateBlock(body) is not { } block || _selectors is null)
        {
            return "";
        }

        _output.Clear();
        _selectors.AppendTo(_output, CssSelectorParser.Parse(BodySelector, CssParserContext.Default, new CssNamespaces())!);
        _output.Append(' ').Append(BlockStart).Append(CssDeclarationWriter.Write([.. block.Declarations])).Append(BlockEnd).Append('\n');
        return FinishText();
    }

    // Another size than the usual one changes all lengths with the unit "rem".
    private static double? FindRootFontSize(StyleEngine engine)
    {
        if (engine.Document.DocumentElement is not { } root)
        {
            return null;
        }

        var style = engine.GetStyle(root).Style;
        var size = style.Font.FontSize / style.EffectiveZoom;
        return size == engine.Environment.FontSize
            ? null
            : size;
    }

    // Nothing in the text can end the element "style".
    private string FinishText()
    {
        return _output.Replace("</", "<\\/").ToString();
    }

    private void WriteRules(ImmutableArray<CssRule> rules, CssStyleSheet sheet)
    {
        foreach (var rule in rules)
        {
            Write(rule, sheet);
        }
    }

    private void Write(CssRule rule, CssStyleSheet sheet)
    {
        switch (rule)
        {
            case CssStyleRule style:
                WriteSelectors(style.Selectors);
                _output.Append(' ');

                // Nested rules belong to the element of the outer one.
                Copy(new CssSourceRange(FindBlock(sheet.Text, style.Selectors.Selectors[^1].Range.End), rule.Range.End), sheet, true);
                break;
            case CssScopeRule { Start: { } start } scope:
                // The rules in it already apply to a part of the document only.
                _output.Append("@scope (");
                WriteSelectors(start);
                _output.Append(") ");
                if (scope.End is { } end)
                {
                    _output.Append("to (").Append(end).Append(") ");
                }

                Copy(new CssSourceRange(FindBlock(sheet.Text, rule.Range.Start), rule.Range.End), sheet, true);
                break;
            case CssScopeRule:
                // The scope would be the element around the style sheet, which is another one in the other document.
                return;
            case CssGroupRule group:
                var blockStart = FindBlock(sheet.Text, rule.Range.Start);
                Copy(new CssSourceRange(rule.Range.Start, blockStart), sheet, false);
                _output.Append(BlockStart).Append('\n');
                WriteRules(group.Rules, sheet);
                _output.Append(BlockEnd);
                break;
            case CssImportRule import:
                WriteImport(import);
                return;
            case CssNamespaceRule when _importDepth > 0:
            case CssPageRule:
            case CssDescriptorRule { Kind: CssRuleKind.ViewTransition }:
                // These would affect the whole other document, or are only possible at the start of a style sheet.
                return;
            default:
                Copy(rule.Range, sheet, rule is not CssNamespaceRule);
                break;
        }

        _output.Append('\n');
    }

    private void WriteSelectors(CssSelectorList selectors)
    {
        if (_selectors is null)
        {
            selectors.AppendTo(_output);
        }
        else
        {
            _selectors.AppendTo(_output, selectors);
        }
    }

    private void Copy(CssSourceRange range, CssStyleSheet sheet, bool hasDeclarations)
    {
        _copier.Copy(sheet.Text, range, sheet.BaseAddress, hasDeclarations);
    }

    // The place of the bracket that starts the block of a rule
    private static int FindBlock(string source, int start)
    {
        var tokenizer = new CssTokenizer(source, start);
        CssToken token;
        do
        {
            token = tokenizer.ReadToken();
        }
        while (token.Kind is not (CssTokenKind.LeftBrace or CssTokenKind.EndOfFile));
        return tokenizer.TokenStart;
    }

    // The rules of the other file replace the reference.
    private void WriteImport(CssImportRule import)
    {
        if (_importDepth >= MaximumImportDepth
            || StyleAddresses.Resolve(_engine.Document, import.Address) is not { } address
            || _engine.ExternalSheets.Find(address) is not { } sheet)
        {
            return;
        }

        var blocks = new List<string>();
        if (!import.Media.Queries.IsEmpty)
        {
            blocks.Add($"@media {import.Media}");
        }

        if (import.Condition is { } condition)
        {
            blocks.Add($"@supports ({condition})");
        }

        if (import.Layer is { } layer)
        {
            blocks.Add($"@layer {layer}".TrimEnd());
        }

        blocks.ForEach(block => _output.Append(block).Append(' ').Append(BlockStart).Append('\n'));
        _importDepth++;
        WriteRules(sheet.Rules, sheet);
        _importDepth--;
        _output.Append(BlockEnd, blocks.Count).Append('\n');
    }
}
