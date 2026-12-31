using System;
using HyperText.Dom.Elements;
using HyperText.Dom.Forms;
using HyperText.Dom.Uris;

namespace HyperText.Dom;

/// <summary>
/// What a document needs from the program that displays it. The document itself never opens or
/// sends anything. If the host is missing or a method is not overridden, nothing happens.
/// </summary>
public abstract class DocumentHost
{
    internal const int DefaultMaximumPatternDepth = 100;

    internal static readonly TimeSpan DefaultMaximumPatternTime = TimeSpan.FromSeconds(1);

    /// <summary>
    /// How many groups and sets can be inside of each other in the <c>pattern</c> attribute of a
    /// form field. The default is 100. A pattern beyond that allows every value.
    /// </summary>
    /// <remarks>
    /// Each level needs space on the stack, so a very large value makes it possible to end the
    /// process.
    /// </remarks>
    protected internal virtual int MaximumPatternDepth => DefaultMaximumPatternDepth;

    /// <summary>
    /// How long the comparison of a value with a <c>pattern</c> attribute can last. The default is
    /// one second. A pattern that needs longer allows every value.
    /// </summary>
    /// <remarks>A short pattern is enough to keep the comparison busy for years.</remarks>
    protected internal virtual TimeSpan MaximumPatternTime => DefaultMaximumPatternTime;

    /// <summary>The user activated a link.</summary>
    /// <param name="link">
    /// The element, which is an <c>a</c> or <c>area</c> of HTML or a link in an SVG image.
    /// </param>
    /// <param name="uri">The absolute URI.</param>
    /// <param name="target">
    /// The name of the window, such as <c>_blank</c>, or an empty string.
    /// </param>
    protected internal virtual void OpenLink(Element link, WebUri uri, string target)
    {
    }

    /// <summary>A form was submitted. The host decides whether the data goes anywhere.</summary>
    /// <param name="submission">The URI and the data.</param>
    protected internal virtual void SubmitForm(FormSubmission submission)
    {
    }

    /// <summary>
    /// The user has to correct a form field. A program usually moves the focus to the field and
    /// displays the message.
    /// </summary>
    /// <param name="field">The first field with a problem, which can be a custom element.</param>
    /// <param name="anchor">
    /// The element to display the message at. Usually this is the field itself, but a custom
    /// element can choose a part of its shadow tree.
    /// </param>
    /// <param name="message">What is wrong with the value.</param>
    protected internal virtual void ReportInvalidField(HtmlElement field, HtmlElement anchor, string message)
    {
    }

    /// <summary>
    /// Chooses the text that explains to the user what is wrong with a value, for example in
    /// another language.
    /// </summary>
    /// <param name="field">The form field.</param>
    /// <param name="problems">What is wrong.</param>
    /// <param name="message">The English text.</param>
    /// <returns>The text to display.</returns>
    protected internal virtual string GetValidationMessage(FormFieldElement field, ValidityProblems problems, string message)
    {
        return message;
    }

    /// <summary>
    /// Scrolls the document until an element is visible. This happens when the element gets the
    /// focus.
    /// </summary>
    /// <param name="element">The element.</param>
    protected internal virtual void RevealElement(Element element)
    {
    }

    /// <summary>
    /// The user opens a dialog box to choose the value of a form field, such as a file or a color.
    /// </summary>
    /// <param name="field">The form field.</param>
    protected internal virtual void OpenPicker(FormFieldElement field)
    {
    }
}
