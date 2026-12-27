using System.Collections.Generic;
using System.Threading;
using Avalonia;
using Std.Html.Controls.Messages;
using Std.Html.Dom;
using Std.Html.Dom.Elements;
using Std.Html.Editing.Cleaning;
using Std.Html.Editing.Commands;
using Std.Html.Editing.Formats;
using Std.Html.Editing.History;
using Std.Html.Editing.Outgoing;
using Std.Html.Parsing;

namespace Std.Html.Controls.Editor;

// Messages that only consist of plain text
public sealed partial class HtmlEditor
{
    /// <summary>Defines the property <see cref="AllowFormatting" />.</summary>
    public static readonly StyledProperty<bool> AllowFormattingProperty =
        AvaloniaProperty.Register<HtmlEditor, bool>(nameof(AllowFormatting), true);

    /// <summary>
    /// Whether the message can contain more than plain text. The default is true. If this is false, the message only consists of lines
    /// and quotes, and commands for anything else cannot run. Setting this to false also converts the current message, and the user can
    /// undo this. For such a message, the host only sends <see cref="OutgoingMessage.PlainText" />.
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
        if (!AllowFormatting && CurrentMessage is { } message)
        {
            Execute(new ConvertToPlainTextCommand(EditStepKind.Command, FindHiddenNodes(message)));
        }
    }

    // The setting could have changed during the preparation of the message. Usually, this does not have anything left to do.
    private void ApplyFormatting()
    {
        if (!AllowFormatting
            && CurrentMessage is { } message
            && _editor?.Execute(new ConvertToPlainTextCommand(EditStepKind.Preparation, FindHiddenNodes(message))) is true)
        {
            UpdatePage();
        }
    }

    // The text of clean content for a message with formats. It gets its look from the place where the user inserts it.
    private static string FindText(MessageSource source, PageSettings settings, MessageLimits limits)
    {
        const char LineBreak = '\n';
        using var message = Prepare(new MessageSource(source.Markup), null, settings, limits, true, CancellationToken.None);
        return (Node?)message.Document.Body is HtmlElement body
            ? new PlainTextWriter(new EditSession(message.Styles, body, new EditOptions())).Write().TrimEnd(LineBreak)
            : "";
    }

    // Removes the formatting of clean content in the background. It is a whole message, or something that becomes a part of one and gets
    // its font from there.
    private static MessageSource ConvertToPlainText(
        MessageSource source,
        Dictionary<InheritedFormat, string>? defaultFormats,
        PageSettings settings,
        MessageLimits limits,
        CancellationToken cancellationToken)
    {
        using var message = Prepare(new MessageSource(source.Markup), null, settings, limits, true, cancellationToken);
        if ((Node?)message.Document.Body is not HtmlElement body)
        {
            return source;
        }

        var options = new EditOptions { MaximumQuoteLevel = limits.MaximumQuoteLevel };
        foreach (var (format, value) in defaultFormats ?? [])
        {
            options.DefaultFormats.Add(format, value);
        }

        var content = new PlainTextConverter(new EditSession(message.Styles, body, options)).Content;
        var markup = defaultFormats is null
            ? content.InnerHtml
            : MessageMarkup.CreateDraft(content);
        return new MessageSource(markup, null, source.IsComplete);
    }
}
