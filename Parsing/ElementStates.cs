using System.Collections.Generic;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Dom.Forms;

namespace HyperText.Parsing;

// The elements whose state depends on others. The parser skips the usual notices for new nodes, so
// it brings these states in order after the last token.
internal sealed class ElementStates
{
    private readonly List<InputElement> _checkedButtons = [];
    private readonly List<DetailsElement> _openDetails = [];
    private readonly List<SelectElement> _selects = [];

    public void Add(Element element)
    {
        switch (element)
        {
            case InputElement { FieldKind: FieldKind.RadioButton, IsChecked: true } button:
                _checkedButtons.Add(button);
                break;
            case DetailsElement { IsOpen: true } details:
                _openDetails.Add(details);
                break;
            case SelectElement select:
                _selects.Add(select);
                break;
        }
    }

    public void Finish()
    {
        if (_checkedButtons.Count > 0)
        {
            RadioGroups.Separate(_checkedButtons);
        }

        // Of the details with the same name, only the first one stays open. The attribute
        // disappears for the others.
        foreach (var details in DetailsElement.FindSurplus(_openDetails))
        {
            details.Attributes = details.Attributes.Remove(HtmlAttributeNames.Open);
        }

        foreach (var select in _selects)
        {
            select.ForgetSelection();
        }
    }
}
