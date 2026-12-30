using System;
using System.Collections.Immutable;
using HyperText.Css.Rules;
using HyperText.Css.Syntax;

namespace HyperText.Fuzzer.Styles;

// Checks the places and the nesting of rules. An instance is for a single style sheet.
internal sealed class RuleValidator
{
    private readonly int _textLength;
    private readonly int _depthLimit;

    // The level of the deepest rule. Those at the top have the level 1.
    public int MaximumDepth { get; private set; }

    public RuleValidator(int textLength, int depthLimit)
    {
        _textLength = textLength;
        _depthLimit = depthLimit;
    }

    // Returns the first problem, or null for a valid style sheet.
    public string? FindProblem(ImmutableArray<CssRule> rules)
    {
        return CheckRules(rules, new CssSourceRange(0, _textLength), 1);
    }

    private string? CheckRules(ImmutableArray<CssRule> rules, CssSourceRange outerRange, int depth)
    {
        // The limit counts the blocks around a rule.
        if (!rules.IsEmpty && depth > _depthLimit + 1)
        {
            return $"Rules are nested {depth} levels deep, but the limit is {_depthLimit}.";
        }

        var position = outerRange.Start;
        foreach (var rule in rules)
        {
            MaximumDepth = Math.Max(MaximumDepth, depth);
            var range = rule.Range;
            if (range.Start < position || range.End < range.Start || range.End > outerRange.End)
            {
                return $"A {rule.GetType().Name} is at {range.Start} to {range.End}, but has to be between {position} and {outerRange.End}.";
            }

            position = range.End;
            if (rule is CssGroupRule group && CheckRules(group.Rules, range, depth + 1) is { } problem)
            {
                return problem;
            }
        }

        return null;
    }
}
