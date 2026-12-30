using System.Drawing;
using HyperText.Editing.Commands;
using HyperText.Editing.Formats;
using HyperText.Editing.Paragraphs;
using HyperText.Editing.State;
using Xunit;

namespace HyperText.Editing.Tests.Formats;

// A quote with its original CSS has style sheets, and their rules can work against a command.
public sealed class StyleSheetTests
{
    // Text in the usual font of preformatted text is smaller than other text.
    [Fact]
    public void RuleDoesNotChangeSizeOfTextInOtherFont()
    {
        using var message = new EditedMessage("<pre><font face=\"Arial\">[a]</font></pre>", "i { font-size: 20px !important }");
        message.Check(
            "<pre><i style=\"font-size: 13px !important\"><font face=\"Arial\" style=\"font-size: 16px\">[a]</font></i></pre>",
            EditCommands.ToggleItalic);
    }

    [Theory]
    [InlineData("b { font-weight: normal }", "<p>a<b style=\"font-weight: bold\">[b]</b>c</p>")]
    [InlineData("b { font-weight: normal !important }", "<p>a<b style=\"font-weight: bold !important\">[b]</b>c</p>")]
    [InlineData("p { font-weight: normal !important }", "<p>a<b>[b]</b>c</p>")]
    public void TextBecomesBold(string styleSheet, string expected)
    {
        using var message = new EditedMessage("<p>a[b]c</p>", styleSheet);
        message.Check(expected, EditCommands.ToggleBold);
        Assert.Equal(FormatState.On, new EditorState(message.Editor).Text.Bold);
    }

    // Media queries for small screens often change the display of cells.
    [Theory]
    [InlineData("block")]
    [InlineData("inline-block")]
    [InlineData("inline")]
    public void CellsStayInTheirRow(string display)
    {
        const string Markup = "<table><tbody><tr><td>[a</td><td>b]</td></tr></tbody></table>";
        using var message = new EditedMessage(Markup, $"td {{ display: {display} }}");
        message.Check(
            "<table><tbody><tr><td><ul><li>[a</li></ul></td><td><ul><li>b]</li></ul></td></tr></tbody></table>",
            EditCommands.ToggleBulletedList);
        using var otherMessage = new EditedMessage(Markup, $"td {{ display: {display} }}");
        otherMessage.Check("<table><tbody><tr><td><b>[a</b></td><td><b>b]</b></td></tr></tbody></table>", EditCommands.ToggleBold);
    }

    // Menus often have their items beside each other.
    [Fact]
    public void ItemsStayInTheirList()
    {
        using var message = new EditedMessage("<p>a[b</p><ul><li>c</li><li>d]e</li><li>f</li></ul>", "li { display: inline }");
        message.Check("<p>a[]e</p><ul><li>f</li></ul>", EditCommands.DeleteBackward);
    }

    // The rule applies to the element inside of the new one, too.
    [Theory]
    [InlineData("<p><span style=\"color: red\">[a]</span></p>", "<p><span style=\"color: red\"><span style=\"font-family: Arial !important\">[a]</span></span></p>")]
    [InlineData("<p><span style=\"color: red\">[a</span>b]</p>", "<p><span style=\"color: red\"><span style=\"font-family: Arial !important\">[a</span></span><span style=\"font-family: Arial !important\">b]</span></p>")]
    public void InnerElementsAlsoGetTheFont(string markup, string expected)
    {
        using var message = new EditedMessage(markup, "span { font-family: serif !important }");
        message.Check(expected, EditCommands.SetFont("Arial"));
    }

    [Fact]
    public void OtherFormatsAlsoWin()
    {
        const string Sheet = "span { color: blue !important; font-size: 9px !important; background-color: red !important } u { text-decoration: none !important } p { text-align: left !important }";
        using var message = new EditedMessage("<p>a[b]c</p>", Sheet);
        message.Editor.Execute(EditCommands.SetTextColor(Color.Green));
        message.Editor.Execute(EditCommands.SetFontSize(12));
        message.Editor.Execute(EditCommands.SetHighlight(Color.Yellow));
        message.Editor.Execute(EditCommands.ToggleUnderline);
        message.Editor.Execute(EditCommands.SetAlignment(ParagraphAlignment.Center));
        var state = new EditorState(message.Editor);
        Assert.Equal(Color.Green.ToArgb(), state.Text.Color?.ToArgb());
        Assert.Equal(12, state.Text.Size);
        Assert.Equal(Color.Yellow.ToArgb(), state.Text.Highlight?.ToArgb());
        Assert.Equal(FormatState.On, state.Text.Underline);
        Assert.Equal(ParagraphAlignment.Center, state.Paragraph.Alignment);
    }

    [Theory]
    [InlineData("font-weight: bold", "bold")]
    [InlineData("text-decoration: underline !important", "underline")]
    [InlineData("vertical-align: super", "superscript")]
    [InlineData("background-color: yellow", "highlight")]
    public void FormatsOfRulesCanBeRemoved(string declaration, string format)
    {
        using var message = new EditedMessage("<p>a<span class=\"x\">[b]</span>c</p>", $".x {{ {declaration} }}");
        var command = format switch
        {
            "bold" => EditCommands.ToggleBold,
            "underline" => EditCommands.ToggleUnderline,
            "superscript" => EditCommands.ToggleSuperscript,
            _ => EditCommands.SetHighlight(null),
        };
        message.Editor.Execute(command);
        var state = new EditorState(message.Editor).Text;
        Assert.Equal(FormatState.Off, state.Bold);
        Assert.Equal(FormatState.Off, state.Underline);
        Assert.Equal(FormatState.Off, state.Superscript);
        Assert.Null(state.Highlight);
    }
}
