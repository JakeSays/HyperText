using System;
using HyperText.Dom.CustomElements;
using HyperText.Dom.Forms;

namespace HyperText.Dom.Elements;

// The options and the choice of the user.
//
// In a list that allows one choice, "_selected" is that option, and all others are off. The first
// use finds it, because the parser does not report the options that it adds. In a list with several
// choices, only the options themselves have a state.
public sealed partial class SelectElement
{
    private const int DefaultListSize = 4;

    // Browsers ignore a larger value of "length", which would fill the memory.
    private const int MaximumOptionCount = 100_000;

    private OptionElement? _selected;
    private bool _isSelectionKnown;
    private bool _isContentUpdateQueued;

    /// <summary>
    /// What a program can choose for the user, such as <c>country</c>. This is an empty string if
    /// the <c>autocomplete</c> attribute is missing or not valid.
    /// </summary>
    public string Autocomplete
    {
        get => AutofillRules.Normalize(GetAttribute(HtmlAttribute.Autocomplete), false);
        set => SetAttribute(HtmlAttribute.Autocomplete, value);
    }

    /// <summary>The kind of list: <c>select-one</c> or <c>select-multiple</c>.</summary>
    public string Type => IsMultiple
        ? "select-multiple"
        : "select-one";

    /// <summary>A live collection of the options, which can be inside of groups.</summary>
    public OptionsCollection Options => CollectionCache.GetCollection(this, new CollectionKey(CollectionKind.Options), () => new OptionsCollection(this));

    /// <summary>A live collection of the options that are chosen.</summary>
    public ElementCollection SelectedOptions => CollectionCache.GetCollection(
        this,
        new CollectionKey(CollectionKind.SelectedOptions),
        () => new ElementCollection(new OptionSequence(this, option => option.IsSelected)));

    /// <summary>
    /// The number of options. A larger number adds empty options at the end, and a smaller one
    /// removes the last options.
    /// </summary>
    public int Count
    {
        get => Options.Count;
        set
        {
            var count = Options.Count;
            if (value > MaximumOptionCount && value > count)
            {
                return;
            }

            using var operation = ChangeOperation.Begin();
            for (; count < value; count++)
            {
                AppendChild(Create<OptionElement>(HtmlTag.Option));
            }

            for (; count > int.Max(value, 0); count--)
            {
                Options[count - 1]?.Remove();
            }
        }
    }

    /// <summary>
    /// The position of the first option that is chosen, or -1. A new value chooses this option
    /// alone, or none if there is no option at this position.
    /// </summary>
    public int SelectedIndex
    {
        get => SelectedOptions[0] is OptionElement option
            ? option.Index
            : -1;
        set => Choose(Options[value]);
    }

    /// <summary>
    /// The value of the first option that is chosen, or an empty string. A new value chooses the
    /// first option that has it, or none.
    /// </summary>
    public string Value
    {
        get => (SelectedOptions[0] as OptionElement)?.Value ?? "";
        set
        {
            var index = 0;
            while (Options[index] is { } option && option.Value != value)
            {
                index++;
            }

            Choose(Options[index]);
        }
    }

    /// <summary>A live list of the labels.</summary>
    public NodeList Labels => GetLabels();

    // How many options are visible at once. One means that the list only opens when the user clicks
    // it.
    internal int DisplaySize
    {
        get
        {
            var defaultSize = IsMultiple
                ? DefaultListSize
                : 1;
            var size = GetNonNegativeInteger(HtmlAttribute.Size, defaultSize);
            return int.Max(size, 1);
        }
    }

    // If the first option is empty, it only describes what to choose.
    internal OptionElement? PlaceholderOption => IsRequired && !IsMultiple && DisplaySize == 1 && Options[0] is { Value: "" } first && first.Parent == this
        ? first
        : null;

    internal SelectElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
        document.HasSelects = true;
    }

    /// <summary>Returns an option by its position, or replaces it.</summary>
    /// <param name="index">
    /// The position, starting at 0. Setting an option behind the end adds empty ones in front of
    /// it.
    /// </param>
    /// <returns>
    /// The option, or null if the position is outside of the list. Setting null removes the option.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// The new option would be at a negative position.
    /// </exception>
    public OptionElement? this[int index]
    {
        get => Options[index];
        set
        {
            if (value is null)
            {
                RemoveAt(index);
                return;
            }

            ArgumentOutOfRangeException.ThrowIfNegative(index);
            ArgumentOutOfRangeException.ThrowIfGreaterThan(index, MaximumOptionCount);
            if (Options[index] is { } existing)
            {
                existing.ReplaceWith(value);
                return;
            }

            Count = index;
            AppendChild(value);
        }
    }

    /// <summary>Finds the first option with an id or a name.</summary>
    /// <param name="name">The id or name.</param>
    /// <returns>The option, or null if the name does not occur.</returns>
    public OptionElement? FindByName(string name)
    {
        return (OptionElement?)Options.FindByName(name);
    }

    /// <summary>Adds an option or a group of options.</summary>
    /// <param name="item">The <c>option</c> or <c>optgroup</c> element.</param>
    /// <param name="before">The option or group after the new one, or null for the end.</param>
    /// <exception cref="ArgumentException">The item is another element.</exception>
    /// <exception cref="DomException">
    /// The item cannot be there, or the other one is not in the list.
    /// </exception>
    public void Add(HtmlElement item, HtmlElement? before = null)
    {
        if (item is not (OptionElement or OptionGroupElement))
        {
            throw new ArgumentException("Only options and groups of options can be in the list.", nameof(item));
        }

        if (before is not null && !Contains(before))
        {
            throw new DomException(DomErrorKind.NotFound, "The other option is not in this list.");
        }

        if (item == before)
        {
            return;
        }

        var parent = before?.Parent ?? this;
        parent.InsertBefore(item, before);
    }

    /// <summary>Adds an option or a group of options.</summary>
    /// <param name="item">The <c>option</c> or <c>optgroup</c> element.</param>
    /// <param name="index">
    /// The position of the option after the new item. If there is none, the item goes to the end.
    /// </param>
    /// <exception cref="ArgumentException">The item is another element.</exception>
    /// <exception cref="DomException">The item cannot be there.</exception>
    public void Add(HtmlElement item, int index)
    {
        Add(item, Options[index]);
    }

    /// <summary>Removes an option. If there is none at the position, nothing happens.</summary>
    /// <param name="index">The position.</param>
    public void RemoveAt(int index)
    {
        Options[index]?.Remove();
    }

    // Finds the list that an option directly inside of this node would belong to.
    internal static SelectElement? FindAround(Node? node)
    {
        var isInGroup = false;
        while (node is not null)
        {
            switch (node)
            {
                case SelectElement select:
                    return select;
                case OptionElement or DataListElement or HorizontalRuleElement:
                    return null;
                case OptionGroupElement when isInGroup:
                    return null;
                case OptionGroupElement:
                    isInGroup = true;
                    break;
            }

            node = node.Parent;
        }

        return null;
    }

    // The options inside of these elements do not belong to the list. A group inside of a group is
    // one of them.
    internal static bool IsOptionBoundary(Node node, Node root)
    {
        if (node is not OptionGroupElement)
        {
            return node is OptionElement or SelectElement or DataListElement or HorizontalRuleElement;
        }

        var ancestor = node.Parent;
        while (ancestor is not null && ancestor != root && ancestor is not OptionGroupElement)
        {
            ancestor = ancestor.Parent;
        }

        return ancestor is OptionGroupElement;
    }

    // Makes sure that the options are in a valid state before anybody looks at them.
    internal void PrepareSelection()
    {
        if (!_isSelectionKnown)
        {
            FindSelection();
        }
    }

    // The parser does not report the options that it adds. After it has finished, the next use
    // looks at all of them.
    internal void ForgetSelection()
    {
        _isSelectionKnown = false;
        _selected = null;
    }

    // The user chose an option, or removed it from a list with several choices.
    internal void ChooseByUser(OptionElement option, bool isSelected)
    {
        option.IsSelected = isSelected;
        WasChangedByUser = true;
        ReportChangeByUser();
    }

    // The option itself has its new state already.
    internal void UpdateAfterChoice(OptionElement option)
    {
        PrepareSelection();
        if (!IsMultiple)
        {
            if (option.HasSelectedState)
            {
                if (_selected != option)
                {
                    _selected?.Deselect();
                    _selected = option;
                }
            }
            else if (_selected == option)
            {
                _selected = null;
                ChooseDefault();
            }
        }

        Document.CompleteStateChange(this);
    }

    internal void UpdateAfterInsertion(ReadOnlySpan<Node> nodes)
    {
        // A new option that is on wins, even if it is in front of the one that was on before.
        var inserted = FindLastSelected(nodes);
        var previous = _selected;
        PrepareSelection();
        if (IsMultiple)
        {
            return;
        }

        if (inserted is not null && inserted != _selected)
        {
            _selected?.Deselect();
            inserted.SelectByDefault();
            _selected = inserted;
        }

        ChooseDefault();
        if (_selected != previous)
        {
            Document.CompleteStateChange(this);
            QueueContentUpdate();
        }
        else if (SelectedContents.IsInside(nodes))
        {
            QueueContentUpdate();
        }
    }

    internal void UpdateAfterRemoval()
    {
        PrepareSelection();
        if (_selected is not null && _selected.FindSelect() != this)
        {
            _selected = null;
            ChooseDefault();
            Document.CompleteStateChange(this);
            QueueContentUpdate();
        }
    }

    // Shows the chosen option in the elements that stand for the closed list.
    internal void UpdateSelectedContents()
    {
        // The copies are inside of the list, and changing them must not request the next update.
        _isContentUpdateQueued = true;
        foreach (var target in SelectedContents.Find(this))
        {
            SelectedContents.Fill(target, SelectedOptions[0]);
        }

        _isContentUpdateQueued = false;
    }

    internal override void Reset()
    {
        foreach (var element in Options)
        {
            ((OptionElement)element).ResetState();
        }

        WasChangedByUser = false;
        FindSelection();
        Document.CompleteStateChange(this);
        UpdateSelectedContents();
    }

    private protected override ValidityProblems FindProblems()
    {
        if (!IsRequired)
        {
            return ValidityProblems.None;
        }

        var placeholder = PlaceholderOption;
        foreach (var option in SelectedOptions)
        {
            if (option != placeholder)
            {
                return ValidityProblems.None;
            }
        }

        return ValidityProblems.ValueMissing;
    }

    private protected override void UpdateAfterAttributeChange(AttributeName name, string? oldValue)
    {
        base.UpdateAfterAttributeChange(name, oldValue);
        if (name.Attribute is HtmlAttribute.Multiple or HtmlAttribute.Size)
        {
            FindSelection();
            QueueContentUpdate();
        }
    }

    private OptionElement? FindLastSelected(ReadOnlySpan<Node> nodes)
    {
        OptionElement? last = null;
        foreach (var node in nodes)
        {
            for (var item = node; item is not null; item = item.GetNext(node))
            {
                if (item is OptionElement { HasSelectedState: true } option && option.FindSelect() == this)
                {
                    last = option;
                }
            }
        }

        return last;
    }

    // Chooses a single option. Null means none at all, even in a list that usually has a choice.
    private void Choose(OptionElement? option)
    {
        PrepareSelection();
        foreach (var other in Options)
        {
            ((OptionElement)other).Deselect();
        }

        _selected = null;
        if (option is not null)
        {
            option.SelectAlone();
            if (!IsMultiple)
            {
                _selected = option;
            }
        }

        Document.CompleteStateChange(this);
        UpdateSelectedContents();
    }

    // Looks at the states of all options.
    private void FindSelection()
    {
        _isSelectionKnown = true;
        _selected = null;
        if (IsMultiple)
        {
            return;
        }

        foreach (var element in Options)
        {
            var option = (OptionElement)element;
            if (option.HasSelectedState)
            {
                _selected?.Deselect();
                _selected = option;
            }
        }

        ChooseDefault();
    }

    // A list that shows a single option always has a choice, unless code removed it.
    private void ChooseDefault()
    {
        if (_selected is not null || DisplaySize > 1)
        {
            return;
        }

        foreach (var element in Options)
        {
            var option = (OptionElement)element;
            if (!option.IsActuallyDisabled)
            {
                option.SelectByDefault();
                _selected = option;
                return;
            }
        }
    }

    // Changes of the tree inside of a change would confuse its observers, so the copies come later.
    private void QueueContentUpdate()
    {
        if (!_isContentUpdateQueued && SelectedContents.Find(this).Count > 0)
        {
            _isContentUpdateQueued = true;
            Document.Microtasks.Enqueue(UpdateSelectedContents);
        }
    }
}
