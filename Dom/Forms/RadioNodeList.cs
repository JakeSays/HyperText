using HyperText.Dom.Elements;

namespace HyperText.Dom.Forms;

/// <summary>
/// A live list of form fields with the same name, usually a group of radio buttons.
/// </summary>
public sealed class RadioNodeList : NodeList
{
    /// <summary>
    /// The value of the radio button that is on, or an empty string. A new value turns on the first
    /// button that has it.
    /// </summary>
    public string Value
    {
        get
        {
            foreach (var node in this)
            {
                if (node is InputElement { FieldKind: FieldKind.RadioButton, IsChecked: true } button)
                {
                    return button.Value;
                }
            }

            return "";
        }

        set
        {
            foreach (var node in this)
            {
                if (node is InputElement { FieldKind: FieldKind.RadioButton } button && button.Value == value)
                {
                    button.IsChecked = true;
                    return;
                }
            }
        }
    }

    internal RadioNodeList(LiveSequence nodes)
        : base(nodes)
    {
    }
}
