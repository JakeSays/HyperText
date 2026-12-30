using System.Collections.Generic;
using System.Drawing;
using HyperText.Editing.Commands;
using HyperText.Editing.Formats;
using HyperText.Editing.Paragraphs;
using HyperText.Editing.State;
using Xunit;

namespace HyperText.Editing.Tests.State;

public sealed class EditorStateTests
{
    // A dialog for links displays the text of the whole link, although nothing is selected.
    [Theory]
    [InlineData("<div>a<a href=\"x\">b<b>c[]</b>d</a></div>", "x", "bcd")]
    [InlineData("<div>a<a href=\"x\">b[c]</a></div>", "x", null)]
    [InlineData("<div>a[]<a href=\"x\">b</a></div>", null, null)]
    public void ContainsLinkWithCaret(string markup, string? address, string? text)
    {
        using var message = new EditedMessage(markup);
        var state = new EditorState(message.Editor).Text;
        Assert.Equal(address, state.Link);
        Assert.Equal(text, state.LinkText);
    }

    // If nothing is selected, this is the look of what the user types next.
    [Theory]
    [InlineData("<div>a[]</div>", "")]
    [InlineData("<div><b>a[]</b></div>", "Bold On")]
    [InlineData("<div>a[]<b>b</b></div>", "")]
    [InlineData("<div><b>a</b>[]b</div>", "Bold On")]
    [InlineData("<div><b>[a</b>b]</div>", "Bold Mixed")]
    [InlineData("<div><b>[a</b><strong>b]</strong></div>", "Bold On")]
    // The space between the words counts, too.
    [InlineData("<div><b>[a</b> <b>b]</b></div>", "Bold Mixed")]
    [InlineData("<div><b>[a]</b>b</div>", "Bold On")]
    [InlineData("<div><i>[a<u>b]</u></i></div>", "Italic On, Underline Mixed")]
    [InlineData("<h1>a[]</h1>", "Bold On")]
    [InlineData("<div><s>a[]</s></div>", "StrikeThrough On")]
    [InlineData("<div><sup>a[]</sup></div>", "Superscript On")]
    [InlineData("<div><sub>[a</sub>b]</div>", "Subscript Mixed")]
    [InlineData("<div style=\"font-weight: 300\">a[]</div>", "")]
    [InlineData("<table><tbody><tr><td><b>[a</b></td><td><b>b]</b></td></tr></tbody></table>", "Bold On")]
    public void ShowsFormats(string markup, string expected)
    {
        using var message = new EditedMessage(markup);
        var state = new EditorState(message.Editor).Text;
        var formats = new List<string>();
        AddFormat(nameof(TextState.Bold), state.Bold);
        AddFormat(nameof(TextState.Italic), state.Italic);
        AddFormat(nameof(TextState.Underline), state.Underline);
        AddFormat(nameof(TextState.StrikeThrough), state.StrikeThrough);
        AddFormat(nameof(TextState.Superscript), state.Superscript);
        AddFormat(nameof(TextState.Subscript), state.Subscript);
        Assert.Equal(expected, string.Join(", ", formats));

        void AddFormat(string name, FormatState value)
        {
            if (value is not FormatState.Off)
            {
                formats.Add($"{name} {value}");
            }
        }
    }

    [Theory]
    [InlineData("<div>a[]</div>", null, false, 12.0, "000000", null)]
    [InlineData("<div><font face=\"Arial\" size=\"5\" color=\"red\">a[]</font></div>", "Arial", false, 18.0, "ff0000", null)]
    [InlineData("<div style=\"font: 10pt Arial, sans-serif; background: yellow\">a[]</div>", "Arial, sans-serif", false, 10.0, "000000", null)]
    [InlineData("<div><span style=\"background: yellow\">a[]</span></div>", null, false, 12.0, "000000", "ffff00")]
    [InlineData("<div><font face=\"Arial\" size=\"5\" color=\"red\">[a</font>b]</div>", null, true, null, null, null)]
    [InlineData("<div><mark>[a</mark>b]</div>", null, false, 12.0, "000000", null)]
    public void ShowsFont(string markup, string? font, bool hasSeveralFonts, double? size, string? color, string? highlight)
    {
        using var message = new EditedMessage(markup);
        var state = new EditorState(message.Editor).Text;
        Assert.Equal(font, state.Font);
        Assert.Equal(hasSeveralFonts, state.HasSeveralFonts);
        Assert.Equal(size, state.Size);
        Assert.Equal(color, Describe(state.Color));
        Assert.Equal(highlight, Describe(state.Highlight));
    }

    [Theory]
    [InlineData("<div>a[]</div>", ParagraphStyle.Normal, ParagraphAlignment.Left, WritingDirection.LeftToRight, null)]
    [InlineData("<h2 align=\"center\" style=\"line-height: 1.5\">a[]</h2>", ParagraphStyle.Heading2, ParagraphAlignment.Center, WritingDirection.LeftToRight, 1.5)]
    [InlineData("<div dir=\"rtl\">a[]</div>", ParagraphStyle.Normal, ParagraphAlignment.Right, WritingDirection.RightToLeft, null)]
    [InlineData("<pre style=\"text-align: justify\">a[]</pre>", ParagraphStyle.Preformatted, ParagraphAlignment.Justify, WritingDirection.LeftToRight, null)]
    [InlineData("<h1>[a</h1><p dir=\"rtl\">b]</p>", null, null, null, null)]
    [InlineData("<h1>[a</h1><h1 style=\"line-height: 2\">b]</h1>", ParagraphStyle.Heading1, ParagraphAlignment.Left, WritingDirection.LeftToRight, null)]
    // The last paragraph does not count if the selection ends at its start.
    [InlineData("<h1>[a</h1><p>]b</p>", ParagraphStyle.Heading1, ParagraphAlignment.Left, WritingDirection.LeftToRight, null)]
    public void ShowsParagraph(string markup, ParagraphStyle? style, ParagraphAlignment? alignment, WritingDirection? direction, double? lineHeight)
    {
        using var message = new EditedMessage(markup);
        var state = new EditorState(message.Editor).Paragraph;
        Assert.Equal(style, state.Style);
        Assert.Equal(alignment, state.Alignment);
        Assert.Equal(direction, state.Direction);
        Assert.Equal(lineHeight, state.LineHeight);
    }

    [Theory]
    [InlineData("<div>a[]</div>", FormatState.Off, FormatState.Off, FormatState.Off)]
    [InlineData("<ul><li>a[]</li></ul>", FormatState.On, FormatState.Off, FormatState.Off)]
    [InlineData("<ul><li>[a<ol><li>b]</li></ol></li></ul>", FormatState.Mixed, FormatState.Mixed, FormatState.Off)]
    [InlineData("<blockquote type=\"cite\"><ol><li>a[]</li></ol></blockquote>", FormatState.Off, FormatState.On, FormatState.On)]
    [InlineData("<div>[a</div><blockquote type=\"cite\">b]</blockquote>", FormatState.Off, FormatState.Off, FormatState.Mixed)]
    public void ShowsListsAndQuotes(string markup, FormatState bulletedList, FormatState numberedList, FormatState quote)
    {
        using var message = new EditedMessage(markup);
        var state = new EditorState(message.Editor).Paragraph;
        Assert.Equal(bulletedList, state.BulletedList);
        Assert.Equal(numberedList, state.NumberedList);
        Assert.Equal(quote, state.Quote);
    }

    [Theory]
    [InlineData("<td>a[]</td><td>b</td>", null, FormatState.Off)]
    [InlineData("<td bgcolor=\"red\" style=\"border: 1px solid\">a[]</td><td>b</td>", "ff0000", FormatState.On)]
    [InlineData("<td bgcolor=\"red\" style=\"border: 1px solid\">[a</td><td bgcolor=\"red\">b]</td>", "ff0000", FormatState.Mixed)]
    [InlineData("<td bgcolor=\"red\">[a</td><td bgcolor=\"blue\">b]</td>", null, FormatState.Off)]
    public void ShowsCells(string cells, string? background, FormatState border)
    {
        using var message = new EditedMessage($"<table><tbody><tr>{cells}</tr></tbody></table>");
        var state = new EditorState(message.Editor).Table;
        Assert.NotNull(state);
        Assert.Equal(background, Describe(state.CellBackground));
        Assert.Equal(border, state.Border);
    }

    [Theory]
    [InlineData("<div>[<img src=\"cid:x\" alt=\"y\" width=\"10\">]</div>", "cid:x", "y", 10.0, null)]
    [InlineData("<div>[<img src=\"z.png\" style=\"width: 50%; height: 3pt\">]</div>", "z.png", "", null, 4.0)]
    public void ShowsImage(string markup, string address, string text, double? width, double? height)
    {
        using var message = new EditedMessage(markup);
        var state = new EditorState(message.Editor).Image;
        Assert.NotNull(state);
        Assert.Equal(address, state.Address);
        Assert.Equal(text, state.AlternativeText);
        Assert.Equal(width, state.Width);
        Assert.Equal(height, state.Height);
    }

    [Theory]
    [InlineData("<div>a[]<img></div>")]
    [InlineData("<div>[a<img>]</div>")]
    public void OtherSelectionsLackImageAndTable(string markup)
    {
        using var message = new EditedMessage(markup);
        var state = new EditorState(message.Editor);
        Assert.Null(state.Image);
        Assert.Null(state.Table);
    }

    // The button of a toolbar is pressed right after the click, although a text with the format does not exist yet.
    [Fact]
    public void ShowsChosenFormat()
    {
        using var message = new EditedMessage("<div>a[]</div>");
        message.Editor.Execute(EditCommands.ToggleBold);
        message.Editor.Execute(EditCommands.SetFontSize(20));
        message.Editor.Execute(EditCommands.SetTextColor(Color.Red));
        var state = new EditorState(message.Editor);
        Assert.Equal(FormatState.On, state.Text.Bold);
        Assert.Equal(20, state.Text.Size);
        Assert.Equal("ff0000", Describe(state.Text.Color));
        Assert.False(state.CanUndo);
        Assert.False(state.IsModified);
        message.Editor.Type("b");
        message.Editor.History.Undo();
        state = new EditorState(message.Editor);
        Assert.Equal(FormatState.Off, state.Text.Bold);
        Assert.True(state.CanRedo);
        Assert.False(state.IsModified);
    }

    private static string? Describe(Color? color)
    {
        return color is { } value
            ? $"{value.R:x2}{value.G:x2}{value.B:x2}"
            : null;
    }

    [Theory]
    [InlineData("[]", true)]
    [InlineData("<div>[]<br></div><p>&nbsp;</p>", true)]
    [InlineData("<div>a[]</div>", false)]
    [InlineData("<div>[]<img></div>", false)]
    [InlineData("<div>[]<br></div><hr>", false)]
    [InlineData("<table><tbody><tr><td>[]</td></tr></tbody></table>", false)]
    [InlineData("<div>[]<br></div><div style=\"display: none\">a</div>", true)]
    public void EmptyMessageLacksContent(string markup, bool expected)
    {
        using var message = new EditedMessage(markup);
        Assert.Equal(expected, message.Editor.IsEmpty);
    }
}
