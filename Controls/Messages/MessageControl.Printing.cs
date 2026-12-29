using System.Threading;
using System.Threading.Tasks;
using Std.Html.Controls.Printing;
using Std.Html.Parsing;

namespace Std.Html.Controls.Messages;

// Printing
public abstract partial class MessageControl
{
    /// <summary>
    /// Lays out the displayed message in pages for printing. This happens in the background with a copy of the message, so the control stays as it
    /// is, and the user can go on.
    /// </summary>
    /// <param name="options">The paper and the like, or null for the default options.</param>
    /// <param name="cancellationToken">Cancels the preparation. The result is empty in this case.</param>
    /// <returns>The pages. The result is empty while the control does not display a message.</returns>
    public async Task<PaginatedMessage> Paginate(PrintOptions? options = null, CancellationToken cancellationToken = default)
    {
        if (_message is not { } message)
        {
            return new PaginatedMessage([], LoadOutcome.Complete);
        }

        var usedOptions = options ?? new PrintOptions();
        var settings = new PrintableMessage("")
        {
            ResourceProvider = ResourceProvider,
            ShowImagePlaceholders = ShowImagePlaceholders,
            DefaultFontFamily = DefaultFontFamily,
            DefaultFontSize = DefaultFontSize,
            UserStyleSheet = UserStyleSheet,
            FieldLabels = FieldLabels,
            Limits = Limits,
        };
        var document = DocumentCopier.Copy(message.Document, usedOptions.SelectionOnly);
        using var printer = new MessagePrinter(document, message.ParseOutcome is HtmlParseOutcome.Complete, settings, usedOptions);
        printer.CopyFiles(message);
        return await printer.Run(cancellationToken);
    }
}
