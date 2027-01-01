using System;
using HyperText.Dom.Forms;

namespace HyperText.Ui.Common.Fields;

/// <summary>The user has submitted a form of the message.</summary>
public sealed class FormSubmittedEventArgs : EventArgs
{
    /// <summary>
    /// The URI and the data. The control does not send anything, so the host has to do this itself,
    /// or it ignores the form.
    /// </summary>
    public FormSubmission Submission { get; }

    /// <summary>Creates the information about a form.</summary>
    /// <param name="submission">The URI and the data.</param>
    public FormSubmittedEventArgs(FormSubmission submission)
    {
        Submission = submission;
    }
}
