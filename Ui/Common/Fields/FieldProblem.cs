using HyperText.Dom.Elements;

namespace HyperText.Ui.Common.Fields;

// A value that the user has to correct before the form can be submitted
internal sealed class FieldProblem
{
    public HtmlElement Field { get; }

    // The element beside which the message appears
    public HtmlElement Anchor { get; }

    public string Message { get; }

    public FieldProblem(HtmlElement field, HtmlElement anchor, string message)
    {
        Field = field;
        Anchor = anchor;
        Message = message;
    }
}
