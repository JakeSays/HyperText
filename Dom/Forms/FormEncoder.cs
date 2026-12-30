using System;
using System.Globalization;
using System.IO;
using System.Text;

namespace HyperText.Dom.Forms;

// Converts the entries of a form into the three forms that a server can expect.
internal sealed class FormEncoder
{
    public const string AddressType = "application/x-www-form-urlencoded";
    public const string MultipartType = "multipart/form-data";
    public const string PlainTextType = "text/plain";
    private const string LineBreak = "\r\n";
    private const string DefaultFileType = "application/octet-stream";

    private readonly Encoding _encoding;

    public FormEncoder(Encoding encoding)
    {
        _encoding = encoding;
    }

    public string EncodeForAddress(FormData data)
    {
        var output = new StringBuilder();
        foreach (var entry in data)
        {
            if (output.Length > 0)
            {
                output.Append('&');
            }

            output.Append(EncodeForAddress(entry.Name)).Append('=').Append(EncodeForAddress(entry.Value));
        }

        return output.ToString();
    }

    // For a message to a human. The result is not reliable for a program, because values can contain line breaks.
    public string EncodeAsText(FormData data)
    {
        var output = new StringBuilder();
        foreach (var entry in data)
        {
            output.Append(NormalizeLineBreaks(entry.Name)).Append('=').Append(NormalizeLineBreaks(entry.Value)).Append(LineBreak);
        }

        return output.ToString();
    }

    // The boundary must not occur in any of the values.
    public byte[] EncodeAsMultipart(FormData data, string boundary)
    {
        using var output = new MemoryStream();
        foreach (var entry in data)
        {
            Write(output, $"--{boundary}{LineBreak}Content-Disposition: form-data; name=\"");
            Write(output, EscapeName(NormalizeLineBreaks(entry.Name)));
            Write(output, "\"");
            if (entry.File is not { } file)
            {
                Write(output, LineBreak + LineBreak);
                Write(output, NormalizeLineBreaks(entry.Value));
                Write(output, LineBreak);
                continue;
            }

            var mediaType = file.MediaType is ""
                ? DefaultFileType
                : file.MediaType;
            Write(output, "; filename=\"");
            Write(output, EscapeName(entry.Value));
            Write(output, $"\"{LineBreak}Content-Type: {mediaType}{LineBreak}{LineBreak}");
            using var content = file.OpenRead();
            content.CopyTo(output);
            Write(output, LineBreak);
        }

        Write(output, $"--{boundary}--{LineBreak}");
        return output.ToArray();
    }

    public byte[] GetBytes(string text)
    {
        return CharacterReferenceEncoder.GetBytes(text, _encoding);
    }

    private static string NormalizeLineBreaks(string text)
    {
        return LineBreaks.Normalize(text, LineBreak);
    }

    private static string EscapeName(string name)
    {
        return name
            .Replace("\n", "%0A", StringComparison.Ordinal)
            .Replace("\r", "%0D", StringComparison.Ordinal)
            .Replace("\"", "%22", StringComparison.Ordinal);
    }

    private string EncodeForAddress(string text)
    {
        var output = new StringBuilder(text.Length);
        foreach (var value in GetBytes(NormalizeLineBreaks(text)))
        {
            var character = (char)value;
            if (char.IsAsciiLetterOrDigit(character) || character is '*' or '-' or '.' or '_')
            {
                output.Append(character);
            }
            else if (character is ' ')
            {
                output.Append('+');
            }
            else
            {
                output.Append(CultureInfo.InvariantCulture, $"%{value:X2}");
            }
        }

        return output.ToString();
    }

    private void Write(MemoryStream output, string text)
    {
        output.Write(GetBytes(text));
    }
}
