using HyperText.Dom.Elements;

namespace HyperText.Dom.Forms;

/// <summary>
/// A live collection of the fields that belong to a form, wherever they are in the document.
/// </summary>
public sealed class FormControlsCollection : ElementCollection
{
    private readonly FormElement _form;

    internal FormControlsCollection(FormElement form)
        : base(new TreeSequence(form, element => IsIncluded(form, element)))
    {
        _form = form;
    }

    /// <summary>
    /// Finds all fields with an id or a name, such as the radio buttons of a group.
    /// </summary>
    /// <param name="name">The id or name.</param>
    /// <returns>A live list, which can be empty.</returns>
    public RadioNodeList FindGroupByName(string name)
    {
        return CollectionCache.GetCollection(_form, new CollectionKey(CollectionKind.RadioNodes, name), () =>
        {
            return new RadioNodeList(new TreeSequence(_form, element => IsIncluded(_form, element) && HasName(element, name)));
        });
    }

    // Image buttons are left out for historical reasons.
    private static bool IsIncluded(FormElement form, Element element)
    {
        return element.IsFormField && element is not InputElement { FieldKind: FieldKind.Image } && element.FormOwner == form;
    }
}
