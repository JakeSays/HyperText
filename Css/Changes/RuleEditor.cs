using System;
using HyperText.Css.Syntax;

namespace HyperText.Css.Changes;

// Finds the places in the text for adding and removing rules of a container. A new rule gets the
// space that the other ones have.
internal sealed class RuleEditor
{
    private const string LineBreak = "\n";
    private const string Space = " ";

    private readonly string _text;

    // The rule around the others, or null for the style sheet itself
    private readonly ParsedRule? _container;

    private readonly int _count;

    // Returns the place of the rule with this index.
    private readonly Func<int, CssSourceRange> _findRange;

    // For the rules directly in a style sheet
    public RuleEditor(string text, int count, Func<int, CssSourceRange> findRange)
    {
        _text = text;
        _count = count;
        _findRange = findRange;
    }

    // For the rules in another one, such as "@media"
    public RuleEditor(ParsedRule container)
    {
        var children = RuleStructure.FindChildren(container.Node);
        _text = container.Source.Text;
        _container = container;
        _count = children.Length;
        _findRange = index => container.Source.FindRange(children[index]);
    }

    // The result is null if the text is anything else than a single rule.
    public TextEdits? CreateInsertion(int index, string text)
    {
        if (InsertedText.CompleteRule(text) is not { } rule)
        {
            return null;
        }

        var insertion = FindInsertion(index);
        var edits = new TextEdits();
        edits.Replace(insertion.Range, insertion.CreateText(rule));
        return edits;
    }

    public TextEdits CreateRemoval(int index)
    {
        var edits = new TextEdits();
        edits.Remove(FindRemoval(index));
        return edits;
    }

    public RuleInsertion FindInsertion(int index)
    {
        if (index > 0)
        {
            // A comment in front of the next rule belongs to that one.
            var end = _findRange(index - 1).End;
            return new RuleInsertion(end, $"{CreateEnd(end)}{FindSpace(index)}", "");
        }

        if (_count > 0)
        {
            return new RuleInsertion(_findRange(0).Start, "", FindSpace(1));
        }

        if (_container is { } container && container.Source.FindDeclarations(container.Node) is { Count: > 0 } declarations)
        {
            var last = declarations[^1].Range;
            var contentEnd = TextScanner.FindContentEnd(_text, last);
            var end = TextScanner.FindSemicolonEnd(_text, contentEnd) ?? contentEnd;
            var space = TextScanner.GetSpaceBefore(_text, last.Start) is { Length: > 0 } usedSpace
                ? usedSpace
                : Space;
            return new RuleInsertion(end, $"{CreateEnd(end)}{space}", "");
        }

        return FindFirstInsertion();
    }

    // The place of a rule with the space in front of it, or behind it if there is none
    public CssSourceRange FindRemoval(int index)
    {
        var range = _findRange(index);
        var start = TextScanner.FindSpaceStart(_text, range.Start);
        var end = start == range.Start
            ? TextScanner.FindSpaceEnd(_text, range.End)
            : range.End;
        return new CssSourceRange(start, end);
    }

    // The last declaration in front of a rule needs a semicolon.
    private string CreateEnd(int position)
    {
        return _text[position - 1] is '}' or ';'
            ? ""
            : ";";
    }

    // The space in front of a rule at this index
    private string FindSpace(int index)
    {
        if (index < _count && FindSpaceBefore(index) is { Length: > 0 } nextSpace)
        {
            return nextSpace;
        }

        // The space in front of the first rule can also be the indentation of the whole style
        // sheet.
        var space = FindSpaceBefore(index - 1);
        if (TextScanner.HasLineBreak(space) || (space.Length > 0 && index > 1))
        {
            return space;
        }

        return _container is null
            ? LineBreak
            : Space;
    }

    private string FindSpaceBefore(int index)
    {
        return TextScanner.GetSpaceBefore(_text, _findRange(index).Start);
    }

    // The place for the first rule: after all comments, but before anything that the parser does
    // not understand
    private RuleInsertion FindFirstInsertion()
    {
        var block = new CssSourceRange(0, _text.Length);
        var space = LineBreak;
        if (_container is { } container)
        {
            block = RuleLayout.Create(_text, container.Node).Block!.Value;
            if (TextScanner.IsBlank(_text, block))
            {
                return BlankBlock.CreateInsertion(_text, block);
            }

            space = TextScanner.HasLineBreak(_text[block.Start..block.End])
                ? BlankBlock.CreateLineStart(_text, block)
                : Space;
        }
        else if (TextScanner.IsBlank(_text, block))
        {
            var firstSpace = _text.Length > 0
                ? LineBreak
                : "";
            return new RuleInsertion(0, firstSpace, "");
        }

        var start = TextScanner.FindContentStart(_text, block, out var hasContent);
        return hasContent
            ? new RuleInsertion(start, "", space)
            : new RuleInsertion(start, space, "");
    }
}
