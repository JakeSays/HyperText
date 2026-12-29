using System;
using Std.Html.Controls.Messages;
using Std.Html.Controls.Viewer;
using Std.Html.Dom;
using Std.Html.Dom.Elements;
using Std.Html.Dom.Forms;

namespace Std.Html.Controls.Fields;

// Connects the forms of a document with the viewer that displays it.
internal sealed class FieldHost : DocumentHost
{
    private readonly HtmlViewer _viewer;
    private readonly MessageLimits _limits;

    protected internal override int MaximumPatternDepth => _limits.MaximumPatternDepth;

    protected internal override TimeSpan MaximumPatternTime => _limits.MaximumPatternTime;

    public FieldHost(HtmlViewer viewer, MessageLimits limits)
    {
        _viewer = viewer;
        _limits = limits;
    }

    protected internal override void SubmitForm(FormSubmission submission)
    {
        _viewer.ReportSubmission(submission);
    }

    protected internal override string GetValidationMessage(FormFieldElement field, ValidityProblems problems, string message)
    {
        return ValidationMessages.GetMessage(field, problems, _viewer.FieldLabels.Problems);
    }

    protected internal override void OpenPicker(FormFieldElement field)
    {
        if (field is InputElement input)
        {
            _viewer.OpenPicker(input);
        }
    }

    protected internal override void ReportInvalidField(HtmlElement field, HtmlElement anchor, string message)
    {
        _viewer.ReportProblem(new FieldProblem(field, anchor, message));
    }
}
