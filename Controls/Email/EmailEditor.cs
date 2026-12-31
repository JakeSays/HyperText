using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Avalonia;
using HyperText.Controls.Editor;
using HyperText.Editing.Email;
using HyperText.Editing.Formats;
using HyperText.Painting.Loading;

namespace HyperText.Controls.Email;

/// <summary>
/// Lets the user write an email message: a new one, a reply, or one that forwards another message.
/// In addition to <see cref="HtmlEditor" />, the control knows about quoted messages and the
/// signature, and creates the parts of the mail.
/// </summary>
/// <remarks>
/// <see cref="HtmlEditor.StartDocument" /> starts an empty message, and
/// <see cref="HtmlEditor.Load" /> continues a draft. For both, the host saves the result of
/// <see cref="CreateMessage" />.
/// </remarks>
public sealed class EmailEditor : HtmlEditor
{
    /// <summary>Defines the property <see cref="QuotedCss" />.</summary>
    public static readonly StyledProperty<QuotedCss> QuotedCssProperty =
        AvaloniaProperty.Register<EmailEditor, QuotedCss>(nameof(QuotedCss));

    /// <summary>Defines the property <see cref="EnterInQuote" />.</summary>
    public static readonly StyledProperty<EnterInQuote> EnterInQuoteProperty =
        AvaloniaProperty.Register<EmailEditor, EnterInQuote>(nameof(EnterInQuote));

    // The signature of the current message
    private SignatureEditor? _signatureEditor;

    /// <summary>
    /// What happens to the CSS of the original in the next reply, forwarded message or draft. The
    /// default is <see cref="Editing.Email.QuotedCss.Override" />. With
    /// <see cref="Editing.Email.QuotedCss.KeepOriginal" />, the host should check
    /// <see cref="OutgoingMessage.HasHiddenContent" /> before sending. A draft needs the same
    /// setting as the message that it was saved from, because it would lose its <c>style</c>
    /// elements and its hidden elements otherwise.
    /// </summary>
    public QuotedCss QuotedCss
    {
        get => GetValue(QuotedCssProperty);
        set => SetValue(QuotedCssProperty, value);
    }

    /// <summary>
    /// What the Enter key does inside of a quoted message. The default is
    /// <see cref="Editing.Email.EnterInQuote.SplitQuote" />.
    /// </summary>
    public EnterInQuote EnterInQuote
    {
        get => GetValue(EnterInQuoteProperty);
        set => SetValue(EnterInQuoteProperty, value);
    }

    private protected override bool KeepsOriginalCss => QuotedCss is QuotedCss.KeepOriginal;

    static EmailEditor()
    {
        UseCiteQuotesProperty.OverrideDefaultValue<EmailEditor>(true);

        // The sender of a quoted message could confuse the user with it.
        UseCustomCursorsProperty.OverrideDefaultValue<EmailEditor>(false);
    }

    /// <summary>
    /// Creates an empty editor. The next call is one of the methods that start or load a message.
    /// </summary>
    public EmailEditor()
    {
        Options.CheckQuotes = false;
        ChangeEnterKey();
    }

    /// <summary>
    /// Starts a reply. It contains an empty line for the new text, and the original as a quote. The
    /// quote looks like the original, but lacks scripts and images that track the reader.
    /// <see cref="QuotedCss" /> decides whether it also lacks everything else that the user cannot
    /// see.
    /// </summary>
    /// <param name="original">The HTML text of the original.</param>
    /// <param name="introduction">
    /// The plain text above the quote, for example with the sender and the date. It can have
    /// several lines, or be empty.
    /// </param>
    /// <param name="uri">The URI of the original for relative links, or null.</param>
    /// <returns>Whether the control displays all of the message.</returns>
    public Task<LoadOutcome> StartReply(string original, string introduction, string? uri = null)
    {
        return StartWithOriginal(original, introduction, uri, false);
    }

    /// <summary>
    /// Starts a message that forwards another one. This is the same as a reply, but the original
    /// does not look like a quote.
    /// </summary>
    /// <param name="original">The HTML text of the original.</param>
    /// <param name="introduction">
    /// The plain text above the original, for example with its sender, date and subject. It can
    /// have several lines, or be empty.
    /// </param>
    /// <param name="uri">The URI of the original for relative links, or null.</param>
    /// <returns>Whether the control displays all of the message.</returns>
    public Task<LoadOutcome> StartForward(string original, string introduction, string? uri = null)
    {
        return StartWithOriginal(original, introduction, uri, true);
    }

    /// <summary>
    /// Adds a signature between the text and a quoted original, or exchanges the one that is there,
    /// for example because the user has chosen another sender. Call this when the message is ready.
    /// If the user has not changed the message yet, the signature counts as a part of its original
    /// state. Otherwise, the user can undo this.
    /// </summary>
    /// <param name="markup">
    /// The HTML text. An empty one removes the signature. The plain text of the message gets the
    /// usual line with two hyphens above the signature, so the HTML text does not need one.
    /// </param>
    /// <param name="keepsChanges">
    /// Whether the signature stays as it is if the user has changed or deleted it. A signature that
    /// came with a draft counts as changed.
    /// </param>
    /// <returns>
    /// False if nothing has changed, or if the message was exchanged in the meantime.
    /// </returns>
    public async Task<bool> SetSignature(string markup, bool keepsChanges = false)
    {
        ArgumentNullException.ThrowIfNull(markup);
        if (_signatureEditor is not { } editor || LoadedDocument is not { } loadedDocument)
        {
            return false;
        }

        var source = await Clean(markup, loadedDocument, null);
        if (_signatureEditor != editor)
        {
            return false;
        }

        await Task.Run(() => source.Images.ForEach(image => loadedDocument.AddImage(image)));
        return _signatureEditor == editor && Run(_ => editor.SetSignature(source.Markup, keepsChanges));
    }

    /// <summary>
    /// Converts the current message to plain text, for example to search for words in it.
    /// </summary>
    /// <param name="includesQuotes">Whether the text includes the original of a reply.</param>
    /// <returns>
    /// The text. The rules are those of <see cref="OutgoingMessage.PlainText" />.
    /// </returns>
    public string GetPlainText(bool includesQuotes)
    {
        return DocumentEditor?.CreatePlainText(includesQuotes) ?? "";
    }

    /// <summary>
    /// Creates the parts of a mail from the current message, for sending or for saving a draft. The
    /// message in the control stays as it is.
    /// </summary>
    /// <returns>The parts, or null while the control does not have a message.</returns>
    public OutgoingMessage? CreateMessage()
    {
        return DocumentEditor is { } editor && LoadedDocument is { } loadedDocument
            ? OutgoingMessage.Create(editor, loadedDocument.GetEmbeddedImages(), FindHiddenNodes(loadedDocument))
            : null;
    }

    /// <summary>Applies the settings for commands.</summary>
    /// <param name="change">The property and its values.</param>
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == EnterInQuoteProperty)
        {
            ChangeEnterKey();
        }
    }

    private protected override void OnDocumentChanged()
    {
        base.OnDocumentChanged();
        _signatureEditor = DocumentEditor is null
            ? null
            : new SignatureEditor(DocumentEditor);
    }

    private void ChangeEnterKey()
    {
        Options.SplitQuotes = EnterInQuote is EnterInQuote.SplitQuote;
    }

    private Task<LoadOutcome> StartWithOriginal(string original, string introduction, string? uri, bool isForward)
    {
        ArgumentNullException.ThrowIfNull(introduction);

        // The host can change its settings while the work in the background goes on.
        var defaultFormats = new Dictionary<InheritedFormat, string>(Options.DefaultFormats);
        return LoadCopy(original, uri, false, content => ReplyMarkup.Create(content, introduction, isForward, defaultFormats));
    }
}
