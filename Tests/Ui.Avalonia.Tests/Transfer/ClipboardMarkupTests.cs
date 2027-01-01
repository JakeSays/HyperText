using System;
using System.Globalization;
using System.Linq;
using System.Text;
using HyperText.Ui.Avalonia.Transfer;
using Xunit;

namespace HyperText.Ui.Avalonia.Tests.Transfer;

// The forms of HTML on the clipboard
public sealed class ClipboardMarkupTests
{
    private const string Markup = "<b>\u00E4\u20AC</b>";

    [Fact]
    public void ReadsItsOwnForm()
    {
        Assert.Contains(Markup, ClipboardMarkup.Decode(ClipboardMarkup.Encode(Markup)), StringComparison.Ordinal);
    }

    // Some programs add a zero at the end.
    [Fact]
    public void ReadsTextOfOtherPrograms()
    {
        var content = Encoding.UTF8.GetBytes(Markup);
        Assert.Equal(Markup, ClipboardMarkup.Decode(content));
        Assert.Equal(Markup, ClipboardMarkup.Decode([.. content, 0]));
        Assert.Equal("", ClipboardMarkup.Decode([]));
    }

    // Two bytes for each character. Some programs put a mark at the start.
    [Fact]
    public void ReadsWideCharacters()
    {
        var content = Encoding.Unicode.GetBytes("<b>a</b>");
        Assert.Equal("<b>a</b>", ClipboardMarkup.Decode(content));
        Assert.Equal("<b>a</b>", ClipboardMarkup.Decode([.. content, 0, 0]));
        Assert.Equal("<b>a</b>", ClipboardMarkup.Decode([.. Encoding.Unicode.GetPreamble(), .. content]));
    }

    // On Windows, a header contains the places of the parts, counted in bytes.
    [Fact]
    public void WindowsHasHeader()
    {
        const int LineCount = 5;
        var content = ClipboardMarkup.EncodeForWindows(Markup);
        var numbers = Encoding.UTF8.GetString(content)
            .Split("\r\n")
            .Take(LineCount)
            .Select(static line => line.Split(':'))
            .ToDictionary(static parts => parts[0], static parts => double.Parse(parts[1], CultureInfo.InvariantCulture));
        var start = (int)numbers["StartFragment"];
        var end = (int)numbers["EndFragment"];
        Assert.Equal(Markup, Encoding.UTF8.GetString(content.AsSpan(start..end)));
        Assert.Equal(content.Length, numbers["EndHTML"]);
        Assert.StartsWith("<html>", ClipboardMarkup.Decode(content, true), StringComparison.Ordinal);
    }

    // Some programs leave out the elements around the selection.
    [Fact]
    public void HeaderCanLackDocument()
    {
        var content = Encoding.UTF8.GetBytes("Version:0.9\r\nStartHTML:-1\r\nEndHTML:-1\r\nStartFragment:000067\r\nEndFragment:000075\r\n" + Markup);
        Assert.EndsWith(Markup, ClipboardMarkup.Decode(content, true), StringComparison.Ordinal);
        Assert.Equal(Markup, ClipboardMarkup.Decode(Encoding.UTF8.GetBytes(Markup), true));
    }
}
