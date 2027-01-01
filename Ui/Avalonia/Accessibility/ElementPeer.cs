using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Input;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Ui.Common.Accessibility;

namespace HyperText.Ui.Avalonia.Accessibility;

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
    private readonly AccessibleDocument _document;
    private readonly AutomationPeer _parent;

    // Null until a program needs the children
    private List<ElementPeer>? _children;

    // What programs know about the element
    private string? _name;
    private ElementState _state;

    public AccessibleElement Item { get; private set; }

    ToggleState IToggleProvider.ToggleState => ControlTypes.Convert(FieldStates.FindCheckState(Item.Element!));

    ExpandCollapseState IExpandCollapseProvider.ExpandCollapseState => ControlTypes.ConvertExpansion(_document.IsExpanded(Item));

    bool IExpandCollapseProvider.ShowsMenu => false;

    bool ISelectionItemProvider.IsSelected => _document.IsSelected(Item);

    ISelectionProvider? ISelectionItemProvider.SelectionContainer => null;

    bool IRangeValueProvider.IsReadOnly => !_document.CanChangeValue(Item);

    double IRangeValueProvider.Minimum => FieldStates.FindMinimum(Item.Element!);

    double IRangeValueProvider.Maximum => FieldStates.FindMaximum(Item.Element!);

    double IRangeValueProvider.Value => FieldStates.FindNumber(Item.Element!);

    double IRangeValueProvider.LargeChange => LargeStep;

    double IRangeValueProvider.SmallChange => SmallStep;

    bool IValueProvider.IsReadOnly => !_document.CanChangeValue(Item);

    string? IValueProvider.Value => _document.FindValue(Item);

    public ElementPeer(HtmlControlPeer message, AutomationPeer parent, PeerOwner owner, AccessibleElement item)
        : base(owner)
    {
        _message = message;
        _document = message.Document;
        _parent = parent;
        Item = item;
        _state = _document.CreateState(item);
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
        _document.Activate(Item);
    }

    void IExpandCollapseProvider.Expand()
    {
        _document.Expand(Item, true);
    }

    void IExpandCollapseProvider.Collapse()
    {
        _document.Expand(Item, false);
    }

    void IToggleProvider.Toggle()
    {
        _document.Toggle(Item);
    }

    void ISelectionItemProvider.Select()
    {
        _document.Select(Item);
    }

    void ISelectionItemProvider.AddToSelection()
    {
        _document.ChangeOption(Item, true);
    }

    void ISelectionItemProvider.RemoveFromSelection()
    {
        _document.ChangeOption(Item, false);
    }

    void IRangeValueProvider.SetValue(double value)
    {
        _document.ChangeNumber(Item, value);
    }

    void IValueProvider.SetValue(string? value)
    {
        _document.ChangeValue(Item, value ?? "");
    }

    protected override void BringIntoViewCore()
    {
        _document.Show(Item);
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
        return _name ??= _document.FindName(Item);
    }

    protected override string? GetHelpTextCore()
    {
        return _document.FindDescription(Item);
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
            return _document.Labels.Quote;
        }

        return Item.Role is ElementRole.Row
            ? _document.Labels.Row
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
        return Item.Landmark is { } landmark
            ? ControlTypes.Convert(landmark)
            : null;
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
        return _message.HasFocus(Item);
    }

    protected override bool IsKeyboardFocusableCore()
    {
        return _document.CanFocus(Item);
    }

    protected override void SetFocusCore()
    {
        _document.Focus(Item);
    }

    protected override bool IsEnabledCore()
    {
        return _document.IsEnabled(Item);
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
        return FindFunction(providerType) is { } function && _document.Supports(Item, function)
            ? this
            : null;
    }

    // Reports to other programs what has changed since the last update.
    private void ReportState()
    {
        var previous = _state;
        _state = _document.CreateState(Item);
        if (_state.IsSelected != previous.IsSelected)
        {
            RaisePropertyChangedEvent(SelectionItemPatternIdentifiers.IsSelectedProperty, previous.IsSelected, _state.IsSelected);
        }

        if (_state.CheckState is { } checkState && previous.CheckState is { } previousCheckState && checkState != previousCheckState)
        {
            RaisePropertyChangedEvent(TogglePatternIdentifiers.ToggleStateProperty, ControlTypes.Convert(previousCheckState), ControlTypes.Convert(checkState));
        }

        if (_state.IsExpanded != previous.IsExpanded)
        {
            RaisePropertyChangedEvent(
                ExpandCollapsePatternIdentifiers.ExpandCollapseStateProperty,
                ControlTypes.ConvertExpansion(previous.IsExpanded),
                ControlTypes.ConvertExpansion(_state.IsExpanded));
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

    // The function that an interface stands for, or null if the element never has it
    private ElementFunction? FindFunction(Type type)
    {
        if (type == typeof(IInvokeProvider))
        {
            return ElementFunction.Invoke;
        }

        if (type == typeof(IToggleProvider))
        {
            return ElementFunction.Toggle;
        }

        if (type == typeof(ISelectionItemProvider))
        {
            return ElementFunction.Select;
        }

        if (type == typeof(IExpandCollapseProvider))
        {
            return ElementFunction.Expand;
        }

        if (type == typeof(IRangeValueProvider))
        {
            return ElementFunction.AdjustNumber;
        }

        // On Windows, the value of a link is its URI. On Linux, Avalonia would announce the URI as
        // the text.
        return type == typeof(IValueProvider) && (Item.Role is not ElementRole.Link || OperatingSystem.IsWindows())
            ? ElementFunction.ReadValue
            : null;
    }
}
