using HyperText.Dom.Events;
using HyperText.Dom.Forms;

namespace HyperText.Dom.Elements;

// What form fields have in common with other elements, such as options and progress bars.
public partial class HtmlElement
{
    // Whether the element or something around it is disabled.
    internal bool IsActuallyDisabled
    {
        get
        {
            switch (this)
            {
                case ButtonElement or InputElement or SelectElement or TextAreaElement or FieldSetElement:
                    return HasAttribute(HtmlAttribute.Disabled) || IsInDisabledGroup();
                case OptionGroupElement:
                    return HasAttribute(HtmlAttribute.Disabled);
                case OptionElement option:
                    return HasAttribute(HtmlAttribute.Disabled) || option.FindGroup() is { IsDisabled: true };
                default:
                    return IsCustomField && (HasAttribute(HtmlAttribute.Disabled) || IsInDisabledGroup());
            }
        }
    }

    // The elements that a label can belong to.
    internal bool IsLabelable => this is ButtonElement or MeterElement or OutputElement or ProgressElement or SelectElement or TextAreaElement
        or InputElement { FieldKind: not FieldKind.Hidden }
        || IsCustomField;

    // Fields in a list of suggestions are neither checked nor submitted.
    internal bool IsInDataList
    {
        get
        {
            var ancestor = Parent;
            while (ancestor is not null and not DataListElement)
            {
                ancestor = ancestor.Parent;
            }

            return ancestor is not null;
        }
    }

    // Notifies the listeners that the value is wrong. The result is true if one of them handled
    // that already.
    internal bool SendInvalidEvent()
    {
        var options = new EventOptions
        {
            IsCancelable = true,
        };
        return !DispatchTrustedEvent(new Event("invalid", options));
    }

    // The URI in an attribute of a form or a button. If this is missing, the form goes to the
    // document itself.
    private protected string GetSubmissionUri(HtmlAttribute attribute)
    {
        return string.IsNullOrEmpty(GetAttribute(attribute))
            ? Document.Uri
            : GetUri(attribute);
    }

    internal NodeList GetLabels()
    {
        return CollectionCache.GetCollection(
            this,
            new CollectionKey(CollectionKind.Labels),
            () => new NodeList(new TreeSequence(this, element => element is LabelElement label && label.Control == this)));
    }

    // A field in the title of a disabled group still works.
    private bool IsInDisabledGroup()
    {
        Node child = this;
        while (child.Parent is { } parent)
        {
            if (parent is FieldSetElement { IsDisabled: true } group && group.FindChild(HtmlTag.Legend) != child)
            {
                return true;
            }

            child = parent;
        }

        return false;
    }
}
