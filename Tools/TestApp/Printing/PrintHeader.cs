using System.Net;
using System.Text;
using HyperText.TestApp.Messages;

namespace HyperText.TestApp.Printing;

// The text above a printed message, as in most mail programs
internal static class PrintHeader
{
    public static string Create(OpenedMessage message)
    {
        const string StyleSheet = """
            body { margin: 0 0 16px; border-bottom: 1px solid #888; padding-bottom: 8px; font: 13px sans-serif }
            h1 { margin: 0 0 8px; font-size: 18px }
            th { padding: 0 12px 0 0; text-align: left; vertical-align: top; color: #555 }
            td { padding: 0; overflow-wrap: anywhere }
            """;
        var text = new StringBuilder($"<style>{StyleSheet}</style><h1>{WebUtility.HtmlEncode(message.Title)}</h1>");
        if (message.Mail is { } mail)
        {
            text.Append("<table>");
            AddLine(text, "From", mail.From.ToString());
            AddLine(text, "Date", $"{mail.Date.LocalDateTime:f}");
            AddLine(text, "To", mail.To.ToString());
            AddLine(text, "Cc", mail.Cc.ToString());
            text.Append("</table>");
        }

        return text.ToString();
    }

    private static void AddLine(StringBuilder text, string label, string content)
    {
        if (content.Length > 0)
        {
            text.Append($"<tr><th>{label}<td>{WebUtility.HtmlEncode(content)}");
        }
    }
}
