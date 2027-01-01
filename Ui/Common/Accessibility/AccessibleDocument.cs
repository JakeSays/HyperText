using System;
using System.Collections.Generic;
using System.Globalization;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Dom.Forms;
using HyperText.Layout.Boxes;
using HyperText.Layout.Scrolling;
using HyperText.Style;
using HyperText.Style.Selectors;
using HyperText.Ui.Common.Geometry;
using HyperText.Ui.Common.Html;

namespace HyperText.Ui.Common.Accessibility;

// The document as a screen reader uses it. The toolkit creates an object of its own for each
// element, and this class contains all of the rules for them.
internal sealed class AccessibleDocument
{
    private readonly HtmlController _controller;

    // The elements after the last update, or null until a program needs them
    private AccessibleTree? _tree;

    // Creates the elements when a program needs them for the first time. The result is null until
    // the control has a document.
    public AccessibleTree? Tree => _tree ??= _controller.CreateAccessibleTree();

    public List<AccessibleElement> Children => Tree?.Root.Children ?? [];

    public SpokenLabels Labels => _controller.SpokenLabels;

    public bool IsEditable => _controller.IsEditable;

    // The title of the document, or a word that stands for any document
    public string Name => _controller.Document?.Title is { Length: > 0 } title
        ? title
        : Labels.Message;

    // The whole text
    public string Text => Tree is { } tree
        ? tree.GetLines(tree.Root.Content.Characters)
        : "";

    public AccessibleDocument(HtmlController controller)
    {
        _controller = controller;
    }

    // The page has changed, so the current elements are not valid anymore.
    public void Update()
    {
        _tree = null;
    }

    public void ReplaceText(string text)
    {
        _controller.ReplaceText(text);
    }

    public string FindName(AccessibleElement item)
    {
        var name = Tree is { } tree
            ? AccessibleNames.FindName(tree, item)
            : "";
        if (name.Length > 0)
        {
            return name;
        }

        if (item is { Role: ElementRole.Button, Part: { } part })
        {
            return Labels.GetScrollName(ScrollControl.FindSide(part));
        }

        // A user can at least guess the meaning of a link from its URI.
        return item is { Role: ElementRole.Link, Element: { } link }
            ? HtmlController.GetLinkUri(link)
            : "";
    }

    public string? FindDescription(AccessibleElement item)
    {
        return Tree is { } tree
            ? AccessibleNames.FindDescription(tree, item)
            : null;
    }

    // The URI of a link, or the text of a field
    public string? FindValue(AccessibleElement item)
    {
        return item is { Role: ElementRole.Link, Element: { } link }
            ? HtmlController.GetLinkUri(link)
            : FieldStates.FindValue(item.Element);
    }

    // The place in the control, or null if the element is not on the page
    public ViewRect? FindBounds(AccessibleElement item)
    {
        return Tree?.FindArea(item) is { } area
            ? _controller.FindBounds(area)
            : null;
    }

    // Finds the elements that lead to another one, as indexes into the lists of children. The
    // result is null if it is not on the page.
    public List<int>? FindPath(StyleTarget target)
    {
        var path = new List<int>();
        return Tree is { } tree && FindPath(tree.Root, target, path)
            ? path
            : null;
    }

    // Scrolls until the user can see an element.
    public void Show(AccessibleElement item)
    {
        if (Tree?.FindArea(item) is { } area)
        {
            _controller.ShowPageArea(FindSurroundingNode(item), area);
        }
    }

    // Whether the element is the current one of the document. The control does not need the focus
    // for this.
    public bool IsCurrent(AccessibleElement item)
    {
        return item.Target is { } target && _controller.FocusedTarget == target;
    }

    public bool CanFocus(AccessibleElement item)
    {
        return item is { Role: not ElementRole.TabList and not ElementRole.Group, Target: { } target } && _controller.CanFocus(target);
    }

    public void Focus(AccessibleElement item)
    {
        if (CanFocus(item))
        {
            _controller.FocusTarget(item.Target!.Value);
        }
    }

    // The host decides whether the user can fill out forms.
    public bool IsEnabled(AccessibleElement item)
    {
        switch (item.Role)
        {
            case ElementRole.Button when item.Part is not null:
                return (item.PartState & PartState.Disabled) == 0;
            case ElementRole.Summary:
                // The editor always displays details in their current state.
                return CanFocus(item);
            case ElementRole.Button:
            case ElementRole.CheckBox:
            case ElementRole.RadioButton:
            case ElementRole.TextField:
            case ElementRole.ComboBox:
            case ElementRole.ListBox:
            case ElementRole.Option:
            case ElementRole.Slider:
            case ElementRole.SpinButton:
                return CanUse(item);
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
                throw new InvalidOperationException($"The role {item.Role} is not defined.");
        }
    }

    public bool Supports(AccessibleElement item, ElementFunction function)
    {
        if (item.Part is not null)
        {
            return SupportsForPart(item.Role, function);
        }

        if (item.Element is null)
        {
            return false;
        }

        switch (function)
        {
            case ElementFunction.Invoke:
                return item.Role is ElementRole.Link || (item.Role is ElementRole.Button && CanUse(item));
            case ElementFunction.Toggle:
                return item.Role is ElementRole.CheckBox or ElementRole.RadioButton;
            case ElementFunction.Select:
                return item.Role is ElementRole.RadioButton or ElementRole.Option;
            case ElementFunction.Expand:
                return IsExpanded(item) is not null;
            case ElementFunction.AdjustNumber:
                return item.Role is ElementRole.ProgressBar or ElementRole.Slider or ElementRole.SpinButton;
            case ElementFunction.ReadValue:
                return item.Role is ElementRole.TextField or ElementRole.ComboBox or ElementRole.Link;
            default:
                throw new ArgumentOutOfRangeException(nameof(function), function, "The function is not defined.");
        }
    }

    public bool IsSelected(AccessibleElement item)
    {
        return item.Part is null
            ? item.Element is { } element && FieldStates.IsSelected(element)
            : (item.PartState & PartState.Current) != 0;
    }

    // Whether a list that the user can open or an element "details" is open. The result is null if
    // nothing can expand.
    public bool? IsExpanded(AccessibleElement item)
    {
        if (item.Element is not { } element)
        {
            return null;
        }

        return element is SelectElement { DisplaySize: 1 } && CanUse(item)
            ? _controller.IsListOpen(element)
            : FieldStates.IsExpanded(element);
    }

    // Nobody can protect a slider with the attribute "readonly".
    public bool CanChangeValue(AccessibleElement item)
    {
        return CanUse(item)
            && item.Element is TextFieldElement field
            && (field is InputElement { FieldKind: FieldKind.Range } || !field.HasAttribute(HtmlAttribute.Readonly));
    }

    public ElementState CreateState(AccessibleElement item)
    {
        CheckState? checkState = Supports(item, ElementFunction.Toggle)
            ? FieldStates.FindCheckState(item.Element!)
            : null;
        var value = item.Role is ElementRole.TextField or ElementRole.ComboBox
            ? FieldStates.FindValue(item.Element)
            : null;
        double? number = Supports(item, ElementFunction.AdjustNumber)
            ? FieldStates.FindNumber(item.Element!)
            : null;
        var isSelected = Supports(item, ElementFunction.Select) && IsSelected(item);
        return new ElementState(isSelected, checkState, IsExpanded(item), value, number);
    }

    // Does what a click on the element does.
    public void Activate(AccessibleElement item)
    {
        _controller.ActivateTarget(item.Target!.Value);
    }

    public void Toggle(AccessibleElement item)
    {
        if (CanUse(item))
        {
            Activate(item);
        }
    }

    // Chooses a single element. The others of the same group are not chosen anymore.
    public void Select(AccessibleElement item)
    {
        if (item is { Role: ElementRole.Tab, Part: not null })
        {
            Activate(item);
        }
        else if (item.Element is OptionElement option)
        {
            _controller.ChooseOption(option, OptionAction.Choose);
        }
        else if (item.Element is InputElement { IsChecked: false })
        {
            Toggle(item);
        }
    }

    // Changes an option in a list with several choices. The others stay as they are.
    public void ChangeOption(AccessibleElement item, bool isSelected)
    {
        if (item.Element is OptionElement option)
        {
            var action = isSelected
                ? OptionAction.Add
                : OptionAction.Remove;
            _controller.ChooseOption(option, action);
        }
    }

    // Does nothing if the element already has the state, or cannot expand.
    public void Expand(AccessibleElement item, bool isExpanded)
    {
        if (IsExpanded(item) != !isExpanded)
        {
            return;
        }

        if (item.Element is SelectElement list)
        {
            _controller.ToggleList(list);
        }
        else
        {
            _controller.ToggleDetails(item.Element!);
        }
    }

    public void ChangeValue(AccessibleElement item, string value)
    {
        if (CanChangeValue(item))
        {
            _controller.ChangeFieldValue(item.Element!, value);
        }
    }

    public void ChangeNumber(AccessibleElement item, double number)
    {
        ChangeValue(item, number.ToString(CultureInfo.InvariantCulture));
    }

    private static bool SupportsForPart(ElementRole role, ElementFunction function)
    {
        switch (function)
        {
            case ElementFunction.Invoke:
                return role is ElementRole.Button or ElementRole.Link or ElementRole.Tab;
            case ElementFunction.Select:
                return role is ElementRole.Tab;
            case ElementFunction.Toggle:
            case ElementFunction.Expand:
            case ElementFunction.AdjustNumber:
            case ElementFunction.ReadValue:
                return false;
            default:
                throw new ArgumentOutOfRangeException(nameof(function), function, "The function is not defined.");
        }
    }

    // The box or text that an element moves with
    private static LayoutNode? FindSurroundingNode(AccessibleElement item)
    {
        if (item.Box is not null)
        {
            return ScrollContainers.FindContainingNode(item.Box);
        }

        return item.Pieces is [var piece, ..]
            ? piece.Node
            : null;
    }

    private static bool FindPath(AccessibleElement parent, StyleTarget target, List<int> path)
    {
        for (var i = 0; i < parent.Children.Count; i++)
        {
            path.Add(i);
            if (parent.Children[i].Target == target || FindPath(parent.Children[i], target, path))
            {
                return true;
            }

            path.RemoveAt(path.Count - 1);
        }

        return false;
    }

    // Whether the element is a form field or an option that the user can work with.
    private bool CanUse(AccessibleElement item)
    {
        return item.Element switch
        {
            null => false,
            OptionElement option => !option.IsActuallyDisabled && option.FindSelect() is { } select && _controller.CanUseField(select),
            _ => _controller.CanUseField(item.Element),
        };
    }
}
