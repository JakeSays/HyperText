using System.Collections.Generic;
using System.Threading;
using Avalonia;
using HyperText.Controls.Html;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Editing.Cleaning;
using HyperText.Editing.Commands;
using HyperText.Editing.Formats;
using HyperText.Editing.History;
using HyperText.Editing.Output;
using HyperText.Parsing;

namespace HyperText.Controls.Editor;

// Documents that only consist of plain text
public partial class HtmlEditor
{
    /// <summary>Defines the property <see cref="AllowFormatting" />.</summary>
    public static readonly StyledProperty<bool> AllowFormattingProperty =
        AvaloniaProperty.Register<HtmlEditor, bool>(nameof(AllowFormatting), true);

    /// <summary>
    /// Whether the document can contain more than plain text. The default is true. If this is
    /// false, the document only consists of lines and quotes, and commands for anything else cannot
    /// run. Setting this to false also converts the current document, and the user can undo this.
    /// <see cref="GetPlainText" /> then returns everything that the user sees.
    /// </summary>
    public bool AllowFormatting
    {
        get => GetValue(AllowFormattingProperty);
        set => SetValue(AllowFormattingProperty, value);
    }

    // Whether pasted and dropped content loses its look.
    private bool IsPastingPlainText => PasteMode is PasteMode.PlainText || !AllowFormatting;

    private void ChangeFormatting()
    {
        _options.AllowFormatting = AllowFormatting;
        if (!AllowFormatting && LoadedDocument is { } loadedDocument)
        {
            Execute(new ConvertToPlainTextCommand(EditStepKind.Command, FindHiddenNodes(loadedDocument)));
        }
    }

    // The setting could have changed during the preparation of the message. Usually, this does not
    // have anything left to do.
    private void ApplyFormatting()
    {
        if (!AllowFormatting
            && LoadedDocument is { } loadedDocument
            && _editor?.Execute(new ConvertToPlainTextCommand(EditStepKind.Preparation, FindHiddenNodes(loadedDocument))) is true)
        {
            UpdatePage();
        }
    }

    // The text of clean content for a message with formats. It gets its look from the place where
    // the user inserts it.
    private static string FindText(DocumentSource source, PageSettings settings, HtmlLimits limits)
    {
        const char LineBreak = '\n';
        using var loadedDocument = Prepare(new DocumentSource(source.Markup), null, settings, limits, true, CancellationToken.None);
        return (Node?)loadedDocument.Document.Body is HtmlElement body
            ? new PlainTextWriter(new EditSession(loadedDocument.Styles, body, new EditOptions())).Write().TrimEnd(LineBreak)
            : "";
    }

    // Removes the formatting of clean content in the background. It is a whole message, or
    // something that becomes a part of one and gets its font from there.
    private static DocumentSource ConvertToPlainText(
        DocumentSource source,
        Dictionary<InheritedFormat, string>? defaultFormats,
        PageSettings settings,
        HtmlLimits limits,
        CancellationToken cancellationToken)
    {
        using var loadedDocument = Prepare(new DocumentSource(source.Markup), null, settings, limits, true, cancellationToken);
        if ((Node?)loadedDocument.Document.Body is not HtmlElement body)
        {
            return source;
        }

        var options = new EditOptions { MaximumQuoteLevel = limits.MaximumQuoteLevel };
        foreach (var (format, value) in defaultFormats ?? [])
        {
            options.DefaultFormats.Add(format, value);
        }

        var content = new PlainTextConverter(new EditSession(loadedDocument.Styles, body, options)).Content;
        var markup = defaultFormats is null
            ? content.InnerHtml
            : DocumentMarkup.Create(content);
        return new DocumentSource(markup, null, source.IsComplete);
    }
}
