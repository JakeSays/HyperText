using System;
using System.Globalization;
using System.Text;
using Avalonia.Input;

namespace HyperText.Ui.Avalonia.Transfer;

/// <summary>
/// HTML on the clipboard. Avalonia does not have a format for it, and each platform has its own.
/// </summary>
public static class ClipboardMarkup
{
    private const string WindowsName = "HTML Format";
    private const string AppleName = "public.html";
    private const string UsualName = "text/html";

    // If this element is missing, some programs expect an old encoding.
    private const string EncodingElement = "<meta charset=\"utf-8\">";

    private const string FragmentStart = "<!--StartFragment-->";
    private const string FragmentEnd = "<!--EndFragment-->";

    /// <summary>The format of the current platform.</summary>
    public static DataFormat<byte[]> Format { get; } = DataFormat.CreateBytesPlatformFormat(FindName());

    /// <summary>Converts HTML for the clipboard.</summary>
    /// <param name="markup">A part of the content of a <c>body</c> element.</param>
    /// <returns>The data for <see cref="Format" />.</returns>
    public static byte[] Encode(string markup)
    {
        return OperatingSystem.IsWindows()
            ? EncodeForWindows(markup)
            : Encoding.UTF8.GetBytes(EncodingElement + markup);
    }

    /// <summary>Converts the data that another program has copied to the clipboard.</summary>
    /// <param name="content">The data with the format <see cref="Format" />.</param>
    /// <returns>The HTML, which can be a whole document or only a part of one.</returns>
    public static string Decode(byte[] content)
    {
        return Decode(content, OperatingSystem.IsWindows());
    }

    // The form of Windows starts with a header.
    internal static string Decode(byte[] content, bool hasHeader)
    {
        const string StartName = "StartHTML:";
        var start = 0;
        if (hasHeader)
        {
            // A negative number or a missing one means that the text lacks the elements around the
            // selection.
            start = int.Max(0, FindNumber(content, StartName) ?? FindNumber(content, "StartFragment:") ?? 0);
        }

        var text = content.AsSpan(int.Min(start, content.Length));

        // On Linux, some programs use two bytes for each character.
        if (text.StartsWith(Encoding.Unicode.Preamble))
        {
            return DecodeWideCharacters(text[Encoding.Unicode.Preamble.Length..]);
        }

        var characters = text.TrimEnd((byte)0);
        return characters.Contains((byte)0)
            ? DecodeWideCharacters(text)
            : Encoding.UTF8.GetString(characters);
    }

    // The second byte of most characters is zero, so only whole characters at the end can be
    // removed.
    private static string DecodeWideCharacters(ReadOnlySpan<byte> text)
    {
        return Encoding.Unicode.GetString(text).TrimEnd('\0');
    }

    // The text starts with the positions of its parts, counted in bytes. All numbers have the same
    // length, so that the header has the same length as well.
    internal static byte[] EncodeForWindows(string markup)
    {
        const string DocumentStart = "<html><body>" + FragmentStart;
        const string DocumentEnd = FragmentEnd + "</body></html>";
        var headerLength = CreateHeader(0, 0, 0, 0).Length;
        var fragmentStart = headerLength + DocumentStart.Length;
        var fragmentEnd = fragmentStart + Encoding.UTF8.GetByteCount(markup);
        var header = CreateHeader(headerLength, fragmentEnd + DocumentEnd.Length, fragmentStart, fragmentEnd);
        return Encoding.UTF8.GetBytes(header + DocumentStart + markup + DocumentEnd);
    }

    // A number in the header of the Windows format
    private static int? FindNumber(ReadOnlySpan<byte> content, string name)
    {
        const int MaximumHeaderLength = 500;
        var header = Encoding.UTF8.GetString(content[..int.Min(content.Length, MaximumHeaderLength)]);
        var index = header.IndexOf(name, StringComparison.OrdinalIgnoreCase);
        if (index < 0)
        {
            return null;
        }

        var digits = header.AsSpan(index + name.Length);
        var end = digits.IndexOfAny('\r', '\n');
        if (end >= 0)
        {
            digits = digits[..end];
        }

        return int.TryParse(digits, NumberStyles.Integer, CultureInfo.InvariantCulture, out var number)
            ? number
            : null;
    }

    private static string FindName()
    {
        if (OperatingSystem.IsWindows())
        {
            return WindowsName;
        }

        return OperatingSystem.IsMacOS()
            ? AppleName
            : UsualName;
    }

    private static string CreateHeader(int start, int end, int fragmentStart, int fragmentEnd)
    {
        return string.Create(
            CultureInfo.InvariantCulture,
            $"Version:0.9\r\nStartHTML:{start:D10}\r\nEndHTML:{end:D10}\r\nStartFragment:{fragmentStart:D10}\r\nEndFragment:{fragmentEnd:D10}\r\n");
    }
}
