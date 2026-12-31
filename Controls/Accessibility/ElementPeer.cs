using System;
using System.Collections.Generic;
using System.Globalization;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Input;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Dom.Forms;
using HyperText.Style.Selectors;
using InputElement = HyperText.Dom.Elements.InputElement;

namespace HyperText.Controls.Accessibility;

// Supplies an element of the message to a screen reader. The object stays the same as long as the
// element exists, although every layout creates a new tree.
internal sealed class ElementPeer
    : ControlAutomationPeer,
      IInvokeProvider,
      IToggleProvider,
      IExpandCollapseProvider,
      ISelectionItemProvider,
      IRangeValueProvider,
      IValueProvider
{
    private const double SmallStep = 1;
    private const double LargeStep = 10;

    private readonly HtmlControlPeer _message;
    private readonly AutomationPeer _parent;

    // Null until a program needs the children
    private List<ElementPeer>? _children;

    // What programs know about the element
    private string? _name;
    private PeerState _state;

    public AccessibleElement Item { get; private set; }

    ToggleState IToggleProvider.ToggleState => FieldStates.FindToggleState(Item.Element!);

    ExpandCollapseState IExpandCollapseProvider.ExpandCollapseState => FindExpandState() ?? ExpandCollapseState.LeafNode;

    bool IExpandCollapseProvider.ShowsMenu => false;

    bool ISelectionItemProvider.IsSelected => IsSelected(Item);

    ISelectionProvider? ISelectionItemProvider.SelectionContainer => null;

    bool IRangeValueProvider.IsReadOnly => !CanChangeValue;

    double IRangeValueProvider.Minimum => FieldStates.FindMinimum(Item.Element!);

    double IRangeValueProvider.Maximum => FieldStates.FindMaximum(Item.Element!);

    double IRangeValueProvider.Value => FieldStates.FindNumber(Item.Element!);

    double IRangeValueProvider.LargeChange => LargeStep;

    double IRangeValueProvider.SmallChange => SmallStep;

    bool IValueProvider.IsReadOnly => !CanChangeValue;

    string? IValueProvider.Value => Item.Role is ElementRole.Link
        ? _message.GetUri(Item.Element!)
        : FieldStates.FindValue(Item.Element!);

    // Whether the element is a form field that the user can work with.
    private bool CanUse => Item.Element is { } element && _message.CanUseField(element);

    // Nobody can protect a slider with the attribute "readonly".
    private bool CanChangeValue => CanUse
        && Item.Element is TextFieldElement textField
        && (textField is InputElement { FieldKind: FieldKind.Range } || !textField.HasAttribute(HtmlAttribute.Readonly));

    public ElementPeer(HtmlControlPeer message, AutomationPeer parent, PeerOwner owner, AccessibleElement item)
        : base(owner)
    {
        _message = message;
        _parent = parent;
        Item = item;
        _state = CreateState();
        owner.PeerCount++;
    }

    // The same element after a new layout. Programs only get to know about differences that they
    // can have noticed.
    public void Update(AccessibleElement item)
    {
        Item = item;
        ReportState();
        if (_name is { } previousName)
        {
            _name = null;
            var name = GetName();
            if (name != previousName)
            {
                RaisePropertyChangedEvent(AutomationElementIdentifiers.NameProperty, previousName, name);
            }
        }

        if (_children is { } children)
        {
            var newChildren = _message.UpdateChildren(this, children, item.Children);
            if (newChildren is not null)
            {
                _children = newChildren;
                InvalidateChildren();
            }
        }
    }

    // The element is not in the message anymore.
    public void Release()
    {
        foreach (var child in _children ?? [])
        {
            child.Release();
        }

        _message.ReleaseOwner((PeerOwner)Owner);
    }

    void IInvokeProvider.Invoke()
    {
        _message.Activate(Item.Target!.Value);
    }

    void IExpandCollapseProvider.Expand()
    {
        if (FindExpandState() is ExpandCollapseState.Collapsed)
        {
            ToggleExpansion();
        }
    }

    void IExpandCollapseProvider.Collapse()
    {
        if (FindExpandState() is ExpandCollapseState.Expanded)
        {
            ToggleExpansion();
        }
    }

    void ISelectionItemProvider.Select()
    {
        if (Item is { Role: ElementRole.Tab, Part: { } tab })
        {
            _message.Activate(tab);
        }
        else if (Item.Element is OptionElement option)
        {
            _message.ChooseOption(option, OptionAction.Choose);
        }
        else if (Item.Element is InputElement { IsChecked: false } && CanUse)
        {
            _message.Activate(Item.Target!.Value);
        }
    }

    void IToggleProvider.Toggle()
    {
        if (CanUse)
        {
            _message.Activate(Item.Target!.Value);
        }
    }

    void ISelectionItemProvider.AddToSelection()
    {
        if (Item.Element is OptionElement option)
        {
            _message.ChooseOption(option, OptionAction.Add);
        }
    }

    void ISelectionItemProvider.RemoveFromSelection()
    {
        if (Item.Element is OptionElement option)
        {
            _message.ChooseOption(option, OptionAction.Remove);
        }
    }

    void IRangeValueProvider.SetValue(double value)
    {
        if (CanChangeValue)
        {
            _message.ChangeValue(Item.Element!, value.ToString(CultureInfo.InvariantCulture));
        }
    }

    void IValueProvider.SetValue(string? value)
    {
        if (CanChangeValue)
        {
            _message.ChangeValue(Item.Element!, value ?? "");
        }
    }

    protected override void BringIntoViewCore()
    {
        _message.ShowElement(Item);
    }

    protected override IReadOnlyList<AutomationPeer> GetChildrenCore()
    {
        return _children ??= _message.CreateChildren(this, Item.Children);
    }

    protected override AutomationPeer? GetParentCore()
    {
        return _parent;
    }

    protected override AutomationPeer? GetLabeledByCore()
    {
        return null;
    }

    protected override string GetNameCore()
    {
        return _name ??= _message.FindName(Item);
    }

    protected override string? GetHelpTextCore()
    {
        return _message.FindDescription(Item);
    }

    protected override string? GetPlaceholderTextCore()
    {
        return Item.Element is TextFieldElement field
            ? field.GetAttribute(HtmlAttribute.Placeholder)
            : null;
    }

    protected override AutomationControlType GetAutomationControlTypeCore()
    {
        return ControlTypes.Find(Item.Role);
    }

    protected override string GetLocalizedControlTypeCore()
    {
        if (Item.Role is ElementRole.Quote)
        {
            return _message.Labels.Quote;
        }

        return Item.Role is ElementRole.Row
            ? _message.Labels.Row
            : base.GetLocalizedControlTypeCore();
    }

    protected override string GetClassNameCore()
    {
        if (!OperatingSystem.IsLinux())
        {
            return Item.Element?.Name.LocalName ?? Item.Part?.Name ?? "text";
        }

        // On Linux, a screen reader speaks this if the name is empty. Quotes and rows do not have a
        // type of their own there.
        return Item.Role is ElementRole.Quote or ElementRole.Row
            ? GetLocalizedControlTypeCore()
            : "";
    }

    protected override string? GetAutomationIdCore()
    {
        return Item.Element?.Id is { Length: > 0 } id
            ? id
            : null;
    }

    protected override AutomationLandmarkType? GetLandmarkTypeCore()
    {
        return Item.Landmark;
    }

    protected override int GetHeadingLevelCore()
    {
        return Item.Level;
    }

    protected override Rect GetBoundingRectangleCore()
    {
        return _message.FindWindowBounds(Item);
    }

    protected override bool IsOffscreenCore()
    {
        return !_message.IsVisible(Item);
    }

    protected override bool HasKeyboardFocusCore()
    {
        return Item.Target is { } target && _message.HasFocus(target);
    }

    protected override bool IsKeyboardFocusableCore()
    {
        return Item is { Role: not ElementRole.TabList and not ElementRole.Group, Target: { } target } && _message.CanFocus(target);
    }

    protected override void SetFocusCore()
    {
        if (IsKeyboardFocusable())
        {
            _message.ChangeFocus(Item.Target!.Value);
        }
    }

    // The host decides whether the user can fill out forms.
    protected override bool IsEnabledCore()
    {
        switch (Item.Role)
        {
            case ElementRole.Button when Item.Part is not null:
                return (Item.PartState & PartState.Disabled) == 0;
            case ElementRole.Summary:
                // The editor always displays details in their current state.
                return IsKeyboardFocusableCore();
            case ElementRole.Button:
            case ElementRole.CheckBox:
            case ElementRole.RadioButton:
            case ElementRole.TextField:
            case ElementRole.ComboBox:
            case ElementRole.ListBox:
            case ElementRole.Option:
            case ElementRole.Slider:
            case ElementRole.SpinButton:
                return CanUse;
            case ElementRole.Document:
            case ElementRole.Text:
            case ElementRole.Heading:
            case ElementRole.Link:
            case ElementRole.Image:
            case ElementRole.List:
            case ElementRole.ListItem:
            case ElementRole.Table:
            case ElementRole.Row:
            case ElementRole.Cell:
            case ElementRole.HeaderCell:
            case ElementRole.Quote:
            case ElementRole.Group:
            case ElementRole.Separator:
            case ElementRole.ProgressBar:
            case ElementRole.TabList:
            case ElementRole.Tab:
                return true;
            default:
                throw new InvalidOperationException($"The role {Item.Role} is not defined.");
        }
    }

    protected override bool ShowContextMenuCore()
    {
        SetFocusCore();
        var arguments = new ContextRequestedEventArgs();
        Owner.RaiseEvent(arguments);
        return arguments.Handled;
    }

    protected override object? GetProviderCore(Type providerType)
    {
        return HasProvider(providerType)
            ? this
            : null;
    }

    private static bool IsSelected(AccessibleElement item)
    {
        return item.Part is null
            ? item.Element is { } element && FieldStates.IsSelected(element)
            : (item.PartState & PartState.Current) != 0;
    }

    // The state of a list that the user can open, or of an element "details". The result is null if
    // nothing can expand.
    private ExpandCollapseState? FindExpandState()
    {
        if (Item.Element is not { } element)
        {
            return null;
        }

        if (element is SelectElement { DisplaySize: 1 } && CanUse)
        {
            return _message.IsListOpen(element)
                ? ExpandCollapseState.Expanded
                : ExpandCollapseState.Collapsed;
        }

        return FieldStates.FindExpandState(element);
    }

    private void ToggleExpansion()
    {
        if (Item.Element is SelectElement list)
        {
            _message.ToggleList(list);
        }
        else
        {
            _message.ToggleDetails(Item.Element!);
        }
    }

    private PeerState CreateState()
    {
        ToggleState? toggleState = HasProvider(typeof(IToggleProvider))
            ? FieldStates.FindToggleState(Item.Element!)
            : null;
        var value = Item.Role is ElementRole.TextField or ElementRole.ComboBox
            ? FieldStates.FindValue(Item.Element)
            : null;
        double? number = HasProvider(typeof(IRangeValueProvider))
            ? FieldStates.FindNumber(Item.Element!)
            : null;
        var isSelected = HasProvider(typeof(ISelectionItemProvider)) && IsSelected(Item);
        return new PeerState(isSelected, toggleState, FindExpandState(), value, number);
    }

    // Reports to other programs what has changed since the last update.
    private void ReportState()
    {
        var previous = _state;
        _state = CreateState();
        if (_state.IsSelected != previous.IsSelected)
        {
            RaisePropertyChangedEvent(SelectionItemPatternIdentifiers.IsSelectedProperty, previous.IsSelected, _state.IsSelected);
        }

        if (_state.ToggleState != previous.ToggleState)
        {
            RaisePropertyChangedEvent(TogglePatternIdentifiers.ToggleStateProperty, previous.ToggleState, _state.ToggleState);
        }

        if (_state.ExpandState != previous.ExpandState)
        {
            RaisePropertyChangedEvent(ExpandCollapsePatternIdentifiers.ExpandCollapseStateProperty, previous.ExpandState, _state.ExpandState);
        }

        if (_state.Value != previous.Value)
        {
            RaisePropertyChangedEvent(ValuePatternIdentifiers.ValueProperty, previous.Value, _state.Value);
        }

        if (_state.Number != previous.Number)
        {
            RaisePropertyChangedEvent(RangeValuePatternIdentifiers.ValueProperty, previous.Number, _state.Number);
        }
    }

    private bool HasProvider(Type type)
    {
        if (Item.Part is not null)
        {
            return type == typeof(IInvokeProvider)
                ? Item.Role is ElementRole.Button or ElementRole.Link or ElementRole.Tab
                : type == typeof(ISelectionItemProvider) && Item.Role is ElementRole.Tab;
        }

        if (Item.Element is not { } element)
        {
            return false;
        }

        if (type == typeof(IInvokeProvider))
        {
            return Item.Role is ElementRole.Link || (Item.Role is ElementRole.Button && CanUse);
        }

        if (type == typeof(IToggleProvider))
        {
            return Item.Role is ElementRole.CheckBox or ElementRole.RadioButton;
        }

        if (type == typeof(ISelectionItemProvider))
        {
            return Item.Role is ElementRole.RadioButton or ElementRole.Option;
        }

        if (type == typeof(IExpandCollapseProvider))
        {
            return FindExpandState() is not null;
        }

        if (type == typeof(IRangeValueProvider))
        {
            return Item.Role is ElementRole.ProgressBar or ElementRole.Slider or ElementRole.SpinButton;
        }

        // On Windows, the value of a link is its URI. On Linux, Avalonia would announce the URI as
        // the text.
        return type == typeof(IValueProvider)
            && (Item.Role is ElementRole.TextField or ElementRole.ComboBox || (Item.Role is ElementRole.Link && OperatingSystem.IsWindows()));
    }
}
