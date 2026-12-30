using System;
using System.Linq;
using MimeKit;

namespace HyperText.TestApp.Messages;

// The headers and the introduction for a message that refers to another one
internal static class MessageHeaders
{
    private const string ReplyPrefix = "Re: ";
    private const string ForwardPrefix = "Fwd: ";

    public static string CreateReplySubject(string subject)
    {
        return AddPrefix(ReplyPrefix, subject);
    }

    public static string CreateForwardSubject(string subject)
    {
        return AddPrefix(ForwardPrefix, subject);
    }

    // The people who get the reply
    public static string FindReplyAddress(MimeMessage mail)
    {
        return mail.ReplyTo.Count > 0
            ? mail.ReplyTo.ToString()
            : mail.From.ToString();
    }

    public static string CreateReplyIntroduction(MimeMessage mail)
    {
        var date = mail.Date.LocalDateTime;
        return $"On {date:D} at {date:t}, {FindSenderName(mail)} wrote:";
    }

    public static string CreateForwardIntroduction(MimeMessage mail)
    {
        return $"""
            ---------- Forwarded message ----------
            From: {mail.From}
            Date: {mail.Date.LocalDateTime:f}
            Subject: {mail.Subject}
            To: {mail.To}

            """;
    }

    private static string FindSenderName(MimeMessage mail)
    {
        var sender = mail.From.Mailboxes.FirstOrDefault();
        return string.IsNullOrWhiteSpace(sender?.Name)
            ? sender?.Address ?? "somebody"
            : sender.Name;
    }

    // Several replies need the prefix only once.
    private static string AddPrefix(string prefix, string subject)
    {
        return subject.StartsWith(prefix.TrimEnd(), StringComparison.OrdinalIgnoreCase)
            ? subject
            : prefix + subject;
    }
}
