using System;
using System.Collections.Immutable;
using System.Linq;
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
        return CanContainRules && InsertedText.CompleteRule(text) is { } rule && Insert(index, rule)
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

    // Reads the text again if somebody else changed it.
    internal abstract void Refresh();

    private protected abstract ImmutableArray<ParsedRule> FindChildren();

    // The text is a single rule with all of its ends. The result is false if the rule is not
    // possible at this place.
    private protected abstract bool Insert(int index, string rule);

    private protected abstract bool Remove(int index);

    // Connects the rules with a new text. The objects of all rules stay that the change does not
    // affect. If the change is null, somebody else changed the text.
    private protected void UpdateRules(ImmutableArray<ParsedRule> oldRules, ImmutableArray<ParsedRule> newRules, CssRule? oldNode, StructureChange? change)
    {
        if (_rules.IsDefault)
        {
            return;
        }

        var part = change is { } knownChange
            ? knownChange.GetPart(oldNode)
            : RuleStructure.FindChange(oldRules, newRules);
        var rules = _rules;
        ReplaceRules(part, newRules.Slice(part.Index, part.AddedCount));
        for (var i = 0; i < rules.Length; i++)
        {
            if (i < part.Index)
            {
                rules[i].Update(newRules[i], change);
            }
            else if (i >= part.Index + part.RemovedCount)
            {
                rules[i].Update(newRules[i - part.RemovedCount + part.AddedCount], change);
            }
        }
    }

    // Removes and creates objects. All others stay as they are.
    private protected void ReplaceRules(StructureChange change, ImmutableArray<ParsedRule> addedRules)
    {
        if (_rules.IsDefault || (change.RemovedCount == 0 && change.AddedCount == 0))
        {
            return;
        }

        for (var i = 0; i < change.RemovedCount; i++)
        {
            _rules[change.Index + i].Detach();
        }

        var addedObjects = addedRules.Select(rule => new StyleSheetRule(this, rule));
        _rules = _rules.RemoveRange(change.Index, change.RemovedCount).InsertRange(change.Index, addedObjects);
    }
}
