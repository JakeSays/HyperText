using System;
using HyperText.Dom.Addresses;
using HyperText.Dom.Elements;

namespace HyperText.Dom.Forms;

/// <summary>The data and the address of a submitted form. Only the host can send it.</summary>
public sealed class FormSubmission
{
    /// <summary>The form.</summary>
    public FormElement Form { get; }

    /// <summary>The button that submitted the form, or null.</summary>
    public HtmlElement? Submitter { get; }

    /// <summary>
    /// The absolute address. If the form does not send a body, the address contains the data of the form in its query.
    /// </summary>
    public WebAddress Address { get; }

    /// <summary>The name of the window for the result, such as <c>_blank</c>, or an empty string.</summary>
    public string Target { get; }

    /// <summary>The names and values.</summary>
    public FormData Data { get; }

    /// <summary>Whether the data belongs into the body of a request, and not into the address.</summary>
    public bool HasBody => ContentType is not null;

    /// <summary>The media type of the body, or null if the body is missing.</summary>
    public string? ContentType { get; }

    /// <summary>The body in the form that the server expects. This can be empty.</summary>
    public ReadOnlyMemory<byte> Body { get; }

    internal FormSubmission(FormElement form, HtmlElement? submitter, WebAddress address, string target, FormData data, string? contentType, ReadOnlyMemory<byte> body)
    {
        Form = form;
        Submitter = submitter;
        Address = address;
        Target = target;
        Data = data;
        ContentType = contentType;
        Body = body;
    }
}
