using System;
using System.Collections.Immutable;
using System.Linq;
using HyperText.Css.Changes;
using HyperText.Css.Rules;

namespace HyperText.Css.ObjectModel;

/// <summary>
/// Something that contains rules: a style sheet, or a rule such as <c>@media</c>.
/// </summary>
/// <remarks>
/// The text of the style sheet always stays valid. A change that would damage it or affect other
/// rules does not happen, and the method reports that with its result.
/// </remarks>
public abstract class RuleContainer
{
    // Only exists after the first use, because most applications need a small part of the rules.
    private ImmutableArray<StyleSheetRule> _rules;

    /// <summary>
    /// The rules directly in this container, in the order of the text. Rules that the parser does
    /// not understand are not in the list, but stay in the text.
    /// </summary>
    /// <remarks>
    /// The same rule is always the same object, also after other rules changed. The array itself
    /// does not change, so it is safe to remove rules in a loop over it.
    /// </remarks>
    public ImmutableArray<StyleSheetRule> Rules
    {
        get
        {
            Refresh();
            if (_rules.IsDefault)
            {
                _rules = [.. FindChildren().Select(rule => new StyleSheetRule(this, rule))];
            }

            return _rules;
        }
    }

    // Whether rules are possible in it.
    private protected abstract bool CanContainRules { get; }

    private protected RuleContainer()
    {
    }

    /// <summary>Adds a rule at the end.</summary>
    /// <param name="text">The rule, for example <c>p { color: red }</c>.</param>
    /// <returns>
    /// The rule, or null if the text is not a single valid rule or not possible in this container.
    /// </returns>
    public StyleSheetRule? AddRule(string text)
    {
        return InsertRule(Rules.Length, text);
    }

    /// <summary>Adds a rule between others.</summary>
    /// <param name="index">The place in <see cref="Rules" />.</param>
    /// <param name="text">
    /// The rule, for example <c>p { color: red }</c>. In a rule with a selector, it can also
    /// consist of declarations only, unless the place is directly beside other declarations.
    /// </param>
    /// <returns>
    /// The rule, or null if the text is not a single valid rule or not possible at this place. For
    /// example, <c>@import</c> must be in front of other rules.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// The index is negative or larger than the number of rules.
    /// </exception>
    public StyleSheetRule? InsertRule(int index, string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(index, Rules.Length);
        return CanContainRules && Insert(index, text)
            ? Rules[index]
            : null;
    }

    /// <summary>Removes a rule with everything in it. A comment in front of it stays.</summary>
    /// <remarks>
    /// If declarations follow the rule, they can become a part of those in front of it. The rule
    /// for them then disappears as well.
    /// </remarks>
    /// <param name="rule">One of the <see cref="Rules" />.</param>
    /// <returns>
    /// False if the rule is not in this container, or if other rules need it. The latter is the
    /// case for <c>@namespace</c> if a selector uses its prefix.
    /// </returns>
    public bool RemoveRule(StyleSheetRule rule)
    {
        ArgumentNullException.ThrowIfNull(rule);
        var index = Rules.IndexOf(rule);
        return index >= 0 && Remove(index);
    }

    // The style sheet that contains this now, or null after a removal
    internal abstract StyleSheet? FindStyleSheet();

    // Applies the changes that somebody else made in the document.
    internal abstract void Refresh();

    private protected abstract ImmutableArray<ParsedRule> FindChildren();

    // The result is false if the text is not a single rule, or if it is not possible at this
    // place.
    private protected abstract bool Insert(int index, string text);

    private protected abstract bool Remove(int index);

    // Connects the objects with the rules that were parsed for a change. The start is the place of
    // the first of these rules after the change, and the node belongs to this container before the
    // change. If the change is null, somebody else changed the text, and all rules are new.
    private protected void UpdateRules(ImmutableArray<ParsedRule> parsedRules, int start, CssRule? oldNode, StructureChange? change)
    {
        if (_rules.IsDefault)
        {
            return;
        }

        var part = change is { } knownChange
            ? knownChange.GetPart(oldNode)
            : RuleStructure.FindChange([.. _rules.Select(static rule => rule.LastState)], parsedRules);
        for (var i = 0; i < part.RemovedCount; i++)
        {
            _rules[part.Index + i].Detach();
        }

        if (part.RemovedCount > 0 || part.AddedCount > 0)
        {
            var addedRules = parsedRules
                .Slice(part.Index - start, part.AddedCount)
                .Select(rule => new StyleSheetRule(this, rule));
            _rules = _rules.RemoveRange(part.Index, part.RemovedCount).InsertRange(part.Index, addedRules);
        }

        for (var i = 0; i < parsedRules.Length; i++)
        {
            var index = start + i;
            var isAdded = index >= part.Index && index < part.Index + part.AddedCount;
            if (!isAdded)
            {
                _rules[index].Update(parsedRules[i], change);
            }
        }
    }
}
