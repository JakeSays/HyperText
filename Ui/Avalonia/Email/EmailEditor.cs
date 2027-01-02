using System.Threading.Tasks;
using Avalonia;
using HyperText.Editing.Email;
using HyperText.Painting.Loading;
using HyperText.Ui.Avalonia.Editor;
using HyperText.Ui.Avalonia.Hosting;
using HyperText.Ui.Common.Email;

namespace HyperText.Ui.Avalonia.Email;

/// <summary>
/// Lets the user write an email message: a new one, a reply, or one that forwards another message.
/// In addition to <see cref="HtmlEditor" />, the control knows about quoted messages and the
/// signature, and creates the parts of the mail.
/// </summary>
/// <remarks>
/// <see cref="HtmlEditor.StartDocument" /> starts an empty message, and
/// <see cref="HtmlEditor.Load(string, string?)" /> continues a draft. For both, the host saves the
/// result of <see cref="CreateMessage" />.
/// </remarks>
public sealed class EmailEditor : HtmlEditor
{
    /// <summary>Defines the property <see cref="QuotedCss" />.</summary>
    public static readonly StyledProperty<QuotedCss> QuotedCssProperty =
        AvaloniaProperty.Register<EmailEditor, QuotedCss>(nameof(QuotedCss));

    /// <summary>Defines the property <see cref="EnterInQuote" />.</summary>
    public static readonly StyledProperty<EnterInQuote> EnterInQuoteProperty =
        AvaloniaProperty.Register<EmailEditor, EnterInQuote>(nameof(EnterInQuote));

    private static readonly SettingMap<EmailEditor> Settings = new();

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
    /// What the Enter key does inside a quoted message. The default is
    /// <see cref="Editing.Email.EnterInQuote.SplitQuote" />.
    /// </summary>
    public EnterInQuote EnterInQuote
    {
        get => GetValue(EnterInQuoteProperty);
        set => SetValue(EnterInQuoteProperty, value);
    }

    internal new EmailController Controller => (EmailController)base.Controller;

    static EmailEditor()
    {
        UseCiteQuotesProperty.OverrideDefaultValue<EmailEditor>(true);

        // The sender of a quoted message could confuse the user with it.
        UseCustomCursorsProperty.OverrideDefaultValue<EmailEditor>(false);
        Settings.Add(QuotedCssProperty, static editor => editor.Controller.QuotedCss = editor.QuotedCss);
        Settings.Add(EnterInQuoteProperty, static editor => editor.Controller.EnterInQuote = editor.EnterInQuote);
    }

    /// <summary>
    /// Creates an empty editor. The next call is one of the methods that start or load a message.
    /// </summary>
    public EmailEditor()
        : base(static host => new EmailController(host))
    {
        Settings.CopyAll(this);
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
        return Controller.StartReply(original, introduction, uri);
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
        return Controller.StartForward(original, introduction, uri);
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
    public Task<bool> SetSignature(string markup, bool keepsChanges = false)
    {
        return Controller.SetSignature(markup, keepsChanges);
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
        return Controller.GetPlainText(includesQuotes);
    }

    /// <summary>
    /// Creates the parts of a mail from the current message, for sending or for saving a draft. The
    /// message in the control stays as it is.
    /// </summary>
    /// <returns>The parts, or null while the control does not have a message.</returns>
    public OutgoingMessage? CreateMessage()
    {
        return Controller.CreateMessage();
    }

    /// <summary>Applies the settings of the control.</summary>
    /// <param name="change">The property and its values.</param>
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        Settings.Copy(this, change.Property);
    }
}
