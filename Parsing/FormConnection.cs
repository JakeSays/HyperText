using HyperText.Dom;
using HyperText.Dom.Elements;

namespace HyperText.Parsing;

// A form field and the form that was open when the parser created it.
internal readonly struct FormConnection
{
    public Element Field { get; }

    public FormElement Form { get; }

    // The number of moves before the field was created.
    public int Time { get; }

    public FormConnection(Element field, FormElement form, int time)
    {
        Field = field;
        Form = form;
        Time = time;
    }
}
