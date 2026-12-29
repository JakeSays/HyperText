using Std.Html.Controls.Fields;
using Std.Html.Controls.Messages;
using Std.Html.Controls.Resources;

namespace Std.Html.Controls.Printing;

/// <summary>
/// A message for <see cref="PaginatedMessage.Create" />, which prints directly from the HTML text. The settings are the same as those of a
/// control.
/// </summary>
public sealed class PrintableMessage
{
    private const string DefaultFamily = "Times New Roman";
    private const double DefaultSize = 16;

    /// <summary>The HTML text.</summary>
    public string Markup { get; }

    /// <summary>The address of the message for relative links, or null.</summary>
    public string? Address { get; set; }

    /// <summary>Supplies images and other files. If it is null, only those in the message itself are printed.</summary>
    public ResourceProvider? ResourceProvider { get; set; }

    /// <summary>
    /// Whether an image that the host has not downloaded has a placeholder, as in <see cref="MessageControl.ShowImagePlaceholders" />. The default is true.
    /// </summary>
    public bool ShowImagePlaceholders { get; set; } = true;

    /// <summary>The font if the message does not choose one. The default is Times New Roman.</summary>
    public string DefaultFontFamily { get; set; } = DefaultFamily;

    /// <summary>The size of the font if the message does not choose one. The default is 16.</summary>
    public double DefaultFontSize { get; set; } = DefaultSize;

    /// <summary>A style sheet with less weight than those of the message, or null.</summary>
    public string? UserStyleSheet { get; set; }

    /// <summary>The words that form fields contain in addition to the content of the message.</summary>
    public FieldLabels FieldLabels { get; set; } = new();

    /// <summary>The limits for the message.</summary>
    public MessageLimits Limits { get; set; } = MessageLimits.Default;

    /// <summary>Creates a message.</summary>
    /// <param name="markup">The HTML text.</param>
    public PrintableMessage(string markup)
    {
        Markup = markup;
    }
}
