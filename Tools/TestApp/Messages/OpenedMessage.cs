using System;
using System.IO;
using System.Net;
using HyperText.Parsing;
using MimeKit;

namespace HyperText.TestApp.Messages;

// The content of a file that the window displays.
internal sealed class OpenedMessage
{
    public string Title { get; }

    public string Description { get; }

    // The HTML text. A message that only has plain text becomes a simple page, and so does an SVG file.
    public string Markup { get; }

    // The text for the user, which is only different from the markup for an SVG file
    public string Source { get; }

    // The address for relative links, or null. Only files on the disk have one.
    public string? Address { get; }

    // The message with its pictures, or null for a file from the disk
    public MimeMessage? Mail { get; }

    // The content of an SVG file, or null for everything else
    public SvgPicture? Picture { get; }

    private OpenedMessage(string title, string description, string markup, string? address, MimeMessage? mail, string? source = null, SvgPicture? picture = null)
    {
        Title = title;
        Description = description;
        Markup = markup;
        Address = address;
        Mail = mail;
        Source = source ?? markup;
        Picture = picture;
    }

    // The limits are for SVG files.
    public static OpenedMessage Read(string path, XmlParserOptions limits)
    {
        if (MessageEntry.IsMail(path))
        {
            return ReadMail(path);
        }

        return MessageEntry.IsPicture(path)
            ? ReadPicture(path, limits)
            : ReadPage(path);
    }

    private static OpenedMessage ReadPage(string path)
    {
        var markup = HtmlDecoder.Decode(File.ReadAllBytes(path), null).Text;
        return new OpenedMessage(Path.GetFileName(path), path, markup, CreateAddress(path), null);
    }

    private static OpenedMessage ReadPicture(string path, XmlParserOptions limits)
    {
        var name = Path.GetFileName(path);
        var address = CreateAddress(path);
        var source = XmlDecoder.Decode(File.ReadAllBytes(path), null).Text;
        var picture = SvgPicture.Read(source, limits);
        var description = picture.Error is null
            ? path
            : $"{path}: {picture.Error}";
        return new OpenedMessage(name, description, picture.CreatePage(address, name), address, null, source, picture);
    }

    private static string CreateAddress(string path)
    {
        return new Uri(Path.GetFullPath(path)).AbsoluteUri;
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
