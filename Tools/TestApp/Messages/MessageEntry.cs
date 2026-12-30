using System;
using System.IO;
using MimeKit;
using MimeKit.Utils;

namespace HyperText.TestApp.Messages;

// A line in the list of messages. Only the header of the file has been read.
internal sealed class MessageEntry
{
    public string Path { get; }

    public string Sender { get; }

    public string Subject { get; }

    public DateTimeOffset Date { get; }

    private MessageEntry(string path, string sender, string subject, DateTimeOffset date)
    {
        Path = path;
        Sender = sender;
        Subject = subject;
        Date = date;
    }

    public static bool IsSupported(string path)
    {
        return IsMail(path) || IsMarkup(path) || IsPicture(path);
    }

    public static bool IsMail(string path)
    {
        return System.IO.Path.GetExtension(path).Equals(".eml", StringComparison.OrdinalIgnoreCase);
    }

    public static bool IsMarkup(string path)
    {
        return System.IO.Path.GetExtension(path).ToLowerInvariant() is ".html" or ".htm" or ".xhtml";
    }

    public static bool IsPicture(string path)
    {
        return System.IO.Path.GetExtension(path).Equals(".svg", StringComparison.OrdinalIgnoreCase);
    }

    // Reads the header. A damaged file still appears with its name.
    public static MessageEntry Read(string path)
    {
        var fileName = System.IO.Path.GetFileName(path);
        var fileDate = new DateTimeOffset(File.GetLastWriteTime(path));
        if (!IsMail(path))
        {
            return new MessageEntry(path, "", fileName, fileDate);
        }

        try
        {
            using var stream = File.OpenRead(path);
            var headers = new MimeParser(stream).ParseHeaders();
            var sender = InternetAddressList.TryParse(headers[HeaderId.From] ?? "", out var addresses) && addresses.Count > 0
                ? GetName(addresses[0])
                : "";
            var date = DateUtils.TryParse(headers[HeaderId.Date] ?? "", out var parsedDate)
                ? parsedDate
                : fileDate;
            return new MessageEntry(path, sender, headers[HeaderId.Subject] ?? "", date);
        }
        catch (Exception exception) when (exception is IOException or FormatException)
        {
            return new MessageEntry(path, "", fileName, fileDate);
        }
    }

    private static string GetName(InternetAddress address)
    {
        return string.IsNullOrEmpty(address.Name)
            ? (address as MailboxAddress)?.Address ?? address.ToString()
            : address.Name;
    }
}
