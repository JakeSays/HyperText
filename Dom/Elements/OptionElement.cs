using System.Text;

namespace HyperText.Dom.Elements;

public sealed partial class OptionElement
{
    // Null as long as the attribute decides.
    private bool? _isSelected;

    // Whether code or the user changed the state. Then the attribute does not have an effect
    // anymore.
    private bool _isStateDirty;

    /// <summary>The form that the list belongs to, or null.</summary>
    public FormElement? Form => FindSelect()?.Form;

    /// <summary>The <c>label</c> attribute. If this is missing, the value is the text.</summary>
    public string Label
    {
        get => GetAttribute(HtmlAttribute.Label) ?? Text;
        set => SetAttribute(HtmlAttribute.Label, value);
    }

    /// <summary>
    /// What a form submits for this option: the <c>value</c> attribute or, if this is missing, the
    /// text.
    /// </summary>
    public string Value
    {
        get => GetAttribute(HtmlAttribute.Value) ?? Text;
        set => SetAttribute(HtmlAttribute.Value, value);
    }

    /// <summary>The text. Scripts and unnecessary white space do not count.</summary>
    public string Text
    {
        get
        {
            var text = new StringBuilder();
            var node = FirstChild;
            while (node is not null)
            {
                if (node is Text item)
                {
                    text.Append(item.Data);
                }

                node = IsScript(node)
                    ? node.GetNextSkippingChildren(this)
                    : node.GetNext(this);
            }

            return AsciiWhiteSpace.Collapse(text.ToString());
        }

        set => TextContent = value;
    }

    /// <summary>The position in the list, or 0 if the option does not belong to one.</summary>
    public int Index
    {
        get
        {
            if (FindSelect()?.Options is { } options)
            {
                for (var i = 0; options[i] is { } option; i++)
                {
                    if (option == this)
                    {
                        return i;
                    }
                }
            }

            return 0;
        }
    }

    /// <summary>
    /// Whether the option is chosen. In a list that allows one choice, choosing an option ends the
    /// choice of the others.
    /// </summary>
    public bool IsSelected
    {
        get
        {
            FindSelect()?.PrepareSelection();
            return HasSelectedState;
        }

        set
        {
            var select = FindSelect();
            select?.PrepareSelection();
            _isSelected = value;
            _isStateDirty = true;
            if (select is not null)
            {
                select.UpdateAfterChoice(this);
                select.UpdateSelectedContents();
            }
        }
    }

    // The state of this option alone. The list can still have to choose between several ones.
    internal bool HasSelectedState => _isSelected ?? HasAttribute(HtmlAttribute.Selected);

    internal SelectElement? FindSelect()
    {
        return SelectElement.FindAround(Parent);
    }

    // The group in the list that the option belongs to, or null.
    internal OptionGroupElement? FindGroup()
    {
        for (var ancestor = Parent; ancestor is not (null or SelectElement or OptionElement or DataListElement or HorizontalRuleElement); ancestor = ancestor.Parent)
        {
            if (ancestor is OptionGroupElement group)
            {
                return group;
            }
        }

        return null;
    }

    // The next methods are for the list, which notifies the observers of the change itself.

    internal void Deselect()
    {
        _isSelected = false;
    }

    internal void SelectByDefault()
    {
        _isSelected = true;
    }

    internal void SelectAlone()
    {
        _isSelected = true;
        _isStateDirty = true;
    }

    internal void ResetState()
    {
        _isSelected = null;
        _isStateDirty = false;
    }

    private protected override void UpdateAfterAttributeChange(AttributeName name, string? oldValue)
    {
        base.UpdateAfterAttributeChange(name, oldValue);
        if (name.Attribute is not HtmlAttribute.Selected || _isStateDirty || HasAttribute(HtmlAttribute.Selected) == oldValue is not null)
        {
            return;
        }

        var select = FindSelect();
        select?.PrepareSelection();
        _isSelected = null;
        select?.UpdateAfterChoice(this);
    }

    private static bool IsScript(Node node)
    {
        return node is Element { Name: { LocalName: "script", Namespace: MarkupNamespace.Html or MarkupNamespace.Svg } };
    }
}
