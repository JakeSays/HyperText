using System;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Dom.Forms;
using HyperText.Ui.Common.Html;
using HyperText.Ui.Common.Viewer;

namespace HyperText.Ui.Common.Fields;

// Connects the forms of a document with the viewer that displays it.
internal sealed class FieldHost : DocumentHost
{
    private readonly ViewerController _viewer;
    private readonly HtmlLimits _limits;

    protected internal override int MaximumPatternDepth => _limits.MaximumPatternDepth;

    protected internal override TimeSpan MaximumPatternTime => _limits.MaximumPatternTime;

    public FieldHost(ViewerController viewer, HtmlLimits limits)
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
