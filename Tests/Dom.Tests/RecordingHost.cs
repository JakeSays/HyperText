using System.Collections.Generic;
using HyperText.Dom.Addresses;
using HyperText.Dom.Elements;
using HyperText.Dom.Forms;

namespace HyperText.Dom.Tests;

// Remembers what the document wanted from its host.
internal sealed class RecordingHost : DocumentHost
{
    public List<string> Requests { get; } = [];

    public FormSubmission? Submission { get; private set; }

    protected internal override void OpenLink(Element link, WebAddress address, string target)
    {
        Requests.Add($"open {address} {target}".TrimEnd());
    }

    protected internal override void SubmitForm(FormSubmission submission)
    {
        Submission = submission;
        Requests.Add($"submit {submission.Address} {submission.Target}".TrimEnd());
    }

    protected internal override void ReportInvalidField(HtmlElement field, HtmlElement anchor, string message)
    {
        var request = anchor == field
            ? $"invalid {field.Id}"
            : $"invalid {field.Id} at {anchor.Id}: {message}";
        Requests.Add(request);
    }

    protected internal override string GetValidationMessage(FormFieldElement field, ValidityProblems problems, string message)
    {
        return $"{problems}!";
    }

    protected internal override void RevealElement(Element element)
    {
        Requests.Add($"reveal {element.Id}");
    }

    protected internal override void OpenPicker(FormFieldElement field)
    {
        Requests.Add($"pick {field.Id}");
    }
}
