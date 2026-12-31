using System.Text;
using System.Threading;
using HyperText.Css;
using HyperText.Css.Rules;

namespace HyperText.Fuzzer.Styles;

// Parses the input as a style sheet and as an attribute "style", changes its rules, and checks the
// results.
internal sealed class StyleCase : FuzzCase
{
    private const int MaximumChangedLength = 4000;

    private readonly CssParserContext _context;

    // Whether to read the result a second time. It can have more functions inside of each other
    // than the input, so a small limit would remove some values from it.
    private readonly bool _checksText;

    public override string FileExtension => "css";

    public StyleCase(int number, byte[] bytes, CssParserContext context, bool checksText)
        : base(number, bytes)
    {
        _context = context;
        _checksText = checksText;
    }

    public override string Describe()
    {
        return $"""
            quirks mode: {_context.IsQuirksMode}
            HTML document: {_context.IsHtmlDocument}
            block depth limit: {_context.Options.MaximumBlockDepth}
            calculation depth limit: {_context.Options.MaximumMathDepth}
            """;
    }

    public override CaseResult Check(CancellationToken cancellationToken)
    {
        var text = Encoding.UTF8.GetString(Bytes);
        var sheet = CssStyleSheet.Parse(text, _context);
        var inlineStyle = new CssRuleParser(text, _context).ReadInlineStyle();
        var validator = new RuleValidator(text.Length, _context.Options.MaximumBlockDepth);
        var problem = validator.FindProblem(sheet.Rules);
        if (problem is null && _checksText)
        {
            // The text of a style sheet has to result in the same style sheet.
            var comparer = new StyleTextComparer(_context.Options.MaximumBlockDepth);
            var sheetText = StyleSheetWriter.Write(sheet.Rules);
            var inlineText = StyleSheetWriter.Write(inlineStyle);
            problem = comparer.FindProblem(sheetText, StyleSheetWriter.Write(CssStyleSheet.Parse(sheetText, _context).Rules))
                ?? comparer.FindProblem(inlineText, StyleSheetWriter.Write(new CssRuleParser(inlineText, _context).ReadInlineStyle()));
        }

        // Every change reads the text again, so a large one would need too much time.
        if (text.Length < MaximumChangedLength)
        {
            problem ??= new SheetChangeValidator(Number, _context, _checksText).FindProblem(text);
        }

        // The parser cannot stop by itself.
        if (problem is null && cancellationToken.IsCancellationRequested)
        {
            problem = "Parsing was not finished at the time limit.";
        }

        return new CaseResult(problem, validator.MaximumDepth);
    }
}
