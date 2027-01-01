using System;
using System.Collections.Immutable;
using HyperText.Css.Changes;

namespace HyperText.Css.ObjectModel;

/// <summary>
/// A rule of a style sheet, for example <c>p { color: red }</c> or <c>@media print { … }</c>.
/// </summary>
/// <remarks>
/// After the removal of a rule, its object still contains the last state, but every further change
/// reports that it is not possible.
/// </remarks>
public sealed class StyleSheetRule : RuleContainer
{
    private RuleContainer? _parent;
    private ParsedRule _current;

    /// <summary>The kind of the rule.</summary>
    public StyleSheetRuleKind Kind => Current.Kind;

    /// <summary>
    /// The style sheet, or a rule such as <c>@media</c> around this one. It is null after the
    /// removal of the rule.
    /// </summary>
    public RuleContainer? Parent
    {
        get
        {
            Refresh();
            return _parent;
        }
    }

    /// <summary>
    /// The style sheet that contains the rule, or null after the removal of the rule.
    /// </summary>
    public StyleSheet? StyleSheet
    {
        get
        {
            Refresh();
            return FindStyleSheet();
        }
    }

    /// <summary>
    /// The text in front of the block: the selector of a rule for elements, the condition of
    /// <c>@media</c>, the name of <c>@keyframes</c> and so on. It is empty if the rule does not
    /// have one.
    /// </summary>
    /// <remarks>
    /// The text has the form that browsers use, with single spaces and nothing in place of
    /// comments. For example, <c>h1,h2</c> becomes <c>h1, h2</c>.
    /// </remarks>
    public string Prelude => PreludeText.Create(Current);

    /// <summary>
    /// The declarations directly in the rule, or null for rules that cannot have any, such as
    /// <c>@media</c>, <c>@import</c> and <c>@font-feature-values</c>.
    /// </summary>
    public DeclarationBlock? Style { get; }

    // The state after the last change that this object knows. The document can contain a newer one.
    internal ParsedRule LastState => _current;

    internal ParsedRule Current
    {
        get
        {
            Refresh();
            return _current;
        }
    }

    private protected override bool CanContainRules => RuleStructure.IsContainer(Current.Node);

    internal StyleSheetRule(RuleContainer parent, ParsedRule rule)
    {
        _parent = parent;
        _current = rule;
        Style = RuleStructure.FindBlockKind(rule.Node) is { } blockKind
            ? new DeclarationBlock(new RuleBlock(this, blockKind))
            : null;
    }

    /// <summary>Changes the text in front of the block, for example the selector.</summary>
    /// <param name="text">The new text, for example <c>h1, h2</c>.</param>
    /// <returns>False if the text is not valid for this kind of rule.</returns>
    public bool SetPrelude(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return PreludeText.CreateChange(Current, text) is { } edits && Change(edits, default);
    }

    /// <summary>
    /// Returns the text of the rule as it is in the style sheet, with comments and all rules in it.
    /// </summary>
    /// <returns>The CSS.</returns>
    public override string ToString()
    {
        return Current.Text.ToString();
    }

    internal override StyleSheet? FindStyleSheet()
    {
        return _parent?.FindStyleSheet();
    }

    internal override void Refresh()
    {
        _parent?.Refresh();
    }

    internal void Update(ParsedRule rule, StructureChange? change)
    {
        var oldNode = _current.Node;
        _current = rule;
        UpdateRules(rule.FindChildren(), 0, oldNode, change);
    }

    // The rules in this one stay connected with it.
    internal void Detach()
    {
        _parent = null;
    }

    // Changes the declarations in the block. A rule that only consists of declarations disappears
    // with the last one.
    internal bool ChangeDeclarations(TextEdits edits, bool isEmpty)
    {
        if (!isEmpty || !RuleStructure.IsDeclarations(_current.Node) || _parent is not StyleSheetRule parent)
        {
            return Change(edits, default);
        }

        return Change(edits, new StructureChange(parent._current.Node, parent.Rules.IndexOf(this), 1, 0));
    }

    private protected override ImmutableArray<ParsedRule> FindChildren()
    {
        return _current.FindChildren();
    }

    private protected override bool Insert(int index, string text)
    {
        return new RuleEditor(_current).CreateInsertion(index, text) is { } edits
            && Change(edits, new StructureChange(_current.Node, index, 0, 1));
    }

    private protected override bool Remove(int index)
    {
        var removedCount = RuleStructure.JoinsNext(_current.Node, index)
            ? 2
            : 1;
        return Change(new RuleEditor(_current).CreateRemoval(index), new StructureChange(_current.Node, index, removedCount, 0));
    }

    // The edits are for the text of the outermost rule around this one.
    private bool Change(TextEdits edits, StructureChange change)
    {
        var outermost = this;
        while (outermost._parent is StyleSheetRule parent)
        {
            outermost = parent;
        }

        return outermost._parent is StyleSheet styleSheet && styleSheet.ChangeRule(outermost, edits, change);
    }
}
