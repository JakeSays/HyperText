using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using MimeKit;

namespace HyperText.Fuzzer;

// The HTML of a message before it is changed.
internal sealed class Seed
{
    private const string MessageExtension = ".eml";
    private const string PageExtension = ".html";

    public byte[] Bytes { get; }

    // Null if the message does not declare one.
    public string? Charset { get; }

    public Seed(byte[] bytes, string? charset)
    {
        Bytes = bytes;
        Charset = charset;
    }

    // Finds messages and pages, and if necessary, files with another extension.
    public static List<string> FindFiles(ImmutableArray<string> directories, string otherExtension = PageExtension)
    {
        var paths = new List<string>();
        foreach (var directory in directories)
        {
            var files = Directory.EnumerateFiles(directory, "*", SearchOption.AllDirectories)
                .Where(path => Path.GetExtension(path) is MessageExtension or PageExtension || Path.GetExtension(path) == otherExtension);
            paths.AddRange(files);
        }

        // The file system can list files in any order, but a case has to be the same in every run.
        paths.Sort(StringComparer.Ordinal);
        return paths;
    }

    // The result is null for a message that lacks HTML.
    public static Seed? Read(string path)
    {
        if (Path.GetExtension(path) is PageExtension)
        {
            return new Seed(File.ReadAllBytes(path), null);
        }

        try
        {
            using var message = MimeMessage.Load(path);
            var part = message.BodyParts.OfType<TextPart>().FirstOrDefault(part => part.IsHtml);
            if (part?.Content is not { } content)
            {
                return null;
            }

            using var stream = new MemoryStream();
            content.DecodeTo(stream);
            return new Seed(stream.ToArray(), part.ContentType.Charset);
        }
        catch (FormatException)
        {
            // The file is not a message.
            return null;
        }
    }
}
