using System;
using System.IO;
using System.Net;
using MimeKit;
using Std.Html.Parsing;

namespace Std.Html.TestApp.Messages;

// The content of a file that the window displays.
internal sealed class OpenedMessage
{
    public string Title { get; }

    public string Description { get; }

    // The HTML text. A message that only has plain text becomes a simple page.
    public string Markup { get; }

    // The address for relative links, or null. Only files on the disk have one.
    public string? Address { get; }

    // The message with its pictures, or null for a page from the disk
    public MimeMessage? Mail { get; }

    private OpenedMessage(string title, string description, string markup, string? address, MimeMessage? mail)
    {
        Title = title;
        Description = description;
        Markup = markup;
        Address = address;
        Mail = mail;
    }

    public static OpenedMessage Read(string path)
    {
        return MessageEntry.IsMail(path)
            ? ReadMail(path)
            : ReadPage(path);
    }

    private static OpenedMessage ReadPage(string path)
    {
        var markup = HtmlDecoder.Decode(File.ReadAllBytes(path), null).Text;
        return new OpenedMessage(Path.GetFileName(path), path, markup, new Uri(Path.GetFullPath(path)).AbsoluteUri, null);
    }

    private static OpenedMessage ReadMail(string path)
    {
        var mail = MimeMessage.Load(path);
        var description = $"{mail.From}, {mail.Date.LocalDateTime:f}";
        var markup = mail.HtmlBody is null
            ? CreatePage(mail.TextBody ?? "")
            : ReadHtml(mail);
        return new OpenedMessage(mail.Subject ?? "", description, markup, null, mail);
    }

    // Our own decoder finds the encoding of messages with a wrong or missing name.
    private static string ReadHtml(MimeMessage mail)
    {
        foreach (var part in mail.BodyParts)
        {
            if (part is TextPart { IsHtml: true, IsAttachment: false, Content: { } content } textPart)
            {
                using var bytes = new MemoryStream();
                content.DecodeTo(bytes);
                return HtmlDecoder.Decode(bytes.ToArray(), textPart.ContentType.Charset).Text;
            }
        }

        return mail.HtmlBody ?? "";
    }

    private static string CreatePage(string text)
    {
        const string Style = "white-space: pre-wrap; overflow-wrap: anywhere; font: 14px monospace";
        return $"<!DOCTYPE html><html><body><div style=\"{Style}\">{WebUtility.HtmlEncode(text)}</div></body></html>";
    }
}
