using HyperText.Editing.Commands;
using HyperText.Editing.Paragraphs;
using HyperText.Editing.State;
using Xunit;

namespace HyperText.Editing.Tests;

public sealed class ListTests
{
    [Theory]
    [InlineData("<div>a[]</div>", "<ul><li>a[]</li></ul>")]
    [InlineData("<div>[a</div><p>b</p><div>c]</div>", "<ul><li>[a</li><li>b</li><li>c]</li></ul>")]
    [InlineData("<div>[]<br></div>", "<ul><li>[]<br></li></ul>")]
    [InlineData("a<br>[]b<br>c", "a<br><ul><li>[]b</li></ul>c")]
    [InlineData("<div>a<br>[]b<br>c</div>", "<div>a<br><ul><li>[]b</li></ul>c</div>")]
    [InlineData("<h2>a[]</h2>", "<ul><li><h2>a[]</h2></li></ul>")]
    [InlineData("<ul><li>a</li></ul><div>b[]</div>", "<ul><li>a</li><li>b[]</li></ul>")]
    [InlineData("<div>a[]</div><ul><li>b</li></ul>", "<ul><li>a[]</li><li>b</li></ul>")]
    [InlineData("<ul><li>a</li></ul><div>b[]</div><ul><li>c</li></ul>", "<ul><li>a</li><li>b[]</li><li>c</li></ul>")]
    [InlineData("<ol><li>a</li></ol><div>b[]</div>", "<ol><li>a</li></ol><ul><li>b[]</li></ul>")]
    [InlineData("<div style=\"text-align: center\">a[]</div>", "<ul><li style=\"text-align: center\">a[]</li></ul>")]
    [InlineData("[]", "<ul><li>[]<br></li></ul>")]
    public void CreatesList(string markup, string expected)
    {
        EditedMessage.Check(markup, expected, EditCommands.ToggleBulletedList);
    }

    [Theory]
    [InlineData("<ul><li>a[]</li></ul>", "<div>a[]</div>")]
    [InlineData("<ul><li>[]<br></li></ul>", "<div>[]<br></div>")]
    [InlineData("<ul><li>a</li><li>b[]</li><li>c</li></ul>", "<ul><li>a</li></ul><div>b[]</div><ul><li>c</li></ul>")]
    [InlineData("<ul><li>[a</li><li>b]</li></ul>", "<div>[a</div><div>b]</div>")]
    [InlineData("<ul><li>a<ul><li>b[]</li></ul></li></ul>", "<ul><li>a</li></ul><div>b[]</div>")]
    // The items below another one keep their level.
    [InlineData("<ul><li>a[]<ul><li>b</li></ul></li></ul>", "<div>a[]</div><ul><ul><li>b</li></ul></ul>")]
    [InlineData("<ul><li>[a<ul><li>b]</li></ul></li><li>c</li></ul>", "<div>[a</div><div>b]</div><ul><li>c</li></ul>")]
    [InlineData("<ul><li>a<ul><li>b[]</li></ul>c</li></ul>", "<ul><li>a</li></ul><div>b[]</div><ul><li>c</li></ul>")]
    [InlineData("<ul>\n<li>a\n<ul>\n<li>b[]</li>\n</ul>\n</li>\n</ul>", "<ul><li>a\n</li></ul><div>b[]</div>")]
    public void RemovesList(string markup, string expected)
    {
        EditedMessage.Check(markup, expected, EditCommands.ToggleBulletedList);
    }

    [Theory]
    [InlineData("<ul><li>a</li><li>b[]</li></ul>", "<ol><li>a</li><li>b[]</li></ol>")]
    [InlineData("<ul><li>a</li><li>[b]</li><li>c</li></ul>", "<ul><li>a</li></ul><ol><li>[b]</li></ol><ul><li>c</li></ul>")]
    [InlineData("<ul><li>[a</li><li>b]</li></ul>", "<ol><li>[a</li><li>b]</li></ol>")]
    [InlineData("<ol><li>a</li><li>b[]</li><li>c</li></ol>", "<ol><li>a</li></ol><div>b[]</div><ol start=\"2\"><li>c</li></ol>")]
    [InlineData("<div>[a</div><ul><li>b]</li></ul>", "<ol><li>[a</li><li>b]</li></ol>")]
    // The numbers go on after the paragraph, on each level.
    [InlineData(
        "<ol><li>a<ol><li>b</li><li>c[]</li><li>d</li></ol></li><li>e</li></ol>",
        "<ol><li>a<ol><li>b</li></ol></li></ol><div>c[]</div><ol start=\"2\"><ol start=\"2\"><li>d</li></ol><li>e</li></ol>")]
    [InlineData(
        "<ol><li>a</li><ol><li>b[]</li><li>c</li></ol><li>d</li></ol>",
        "<ol><li>a</li></ol><div>b[]</div><ol start=\"2\"><ol><li>c</li></ol><li>d</li></ol>")]
    [InlineData(
        "<ol><li>a</li><li>b[]<ol><li>c</li></ol></li><li>d</li></ol>",
        "<ol><li>a</li></ol><div>b[]</div><ol start=\"2\"><ol><li>c</li></ol><li>d</li></ol>")]
    [InlineData(
        "<ol><li style=\"color: red\">a<ol><li>b[]</li><li>c</li></ol></li></ol>",
        "<ol><li style=\"color: red\">a</li></ol><div style=\"color: rgb(255, 0, 0)\">b[]</div><ol start=\"2\"><ol style=\"color: rgb(255, 0, 0)\"><li>c</li></ol></ol>")]
    public void TogglesNumbers(string markup, string expected)
    {
        EditedMessage.Check(markup, expected, EditCommands.ToggleNumberedList);
    }

    [Theory]
    [InlineData("<ol><li>a[]</li><li>b</li></ol>", ListMarkerStyle.SmallLetters, "<ol type=\"a\" style=\"list-style-type: lower-alpha\"><li>a[]</li><li>b</li></ol>")]
    [InlineData("<ul><li>a[]</li></ul>", ListMarkerStyle.CapitalRomanNumbers, "<ol type=\"I\" style=\"list-style-type: upper-roman\"><li>a[]</li></ol>")]
    [InlineData("<ol type=\"a\" start=\"3\"><li>a[]</li></ol>", ListMarkerStyle.Numbers, "<ol start=\"3\"><li>a[]</li></ol>")]
    [InlineData("<ol type=\"a\" start=\"3\"><li>a[]</li></ol>", ListMarkerStyle.Square, "<ul type=\"square\" style=\"list-style-type: square\"><li>a[]</li></ul>")]
    [InlineData("<ul><li type=\"square\">a[]</li></ul>", ListMarkerStyle.Disc, "<ul><li>a[]</li></ul>")]
    // Only the innermost list changes, and its usual style depends on its level.
    [InlineData("<ul><li>a<ul><li>b[]</li></ul></li></ul>", ListMarkerStyle.Circle, "<ul><li>a<ul><li>b[]</li></ul></li></ul>")]
    [InlineData("<ul><li>a<ul><li>b[]</li></ul></li></ul>", ListMarkerStyle.Disc, "<ul><li>a<ul type=\"disc\" style=\"list-style-type: disc\"><li>b[]</li></ul></li></ul>")]
    // Normal paragraphs become a list of their own, unless there is an equal one beside them.
    [InlineData("<div>[a</div><div>b]</div>", ListMarkerStyle.SmallLetters, "<ol type=\"a\" style=\"list-style-type: lower-alpha\"><li>[a</li><li>b]</li></ol>")]
    [InlineData("<ol><li>a</li></ol><div>b[]</div>", ListMarkerStyle.SmallLetters, "<ol><li>a</li></ol><ol type=\"a\" style=\"list-style-type: lower-alpha\"><li>b[]</li></ol>")]
    [InlineData("<ol><li>a</li></ol><div>b[]</div>", ListMarkerStyle.Numbers, "<ol><li>a</li><li>b[]</li></ol>")]
    public void ChoosesMarkers(string markup, ListMarkerStyle style, string expected)
    {
        using var message = new EditedMessage(markup);
        message.Check(expected, EditCommands.SetListMarkers(style));
        var state = new EditorState(message.Editor).Paragraph;
        Assert.Equal(style, state.ListMarkers);
    }

    [Theory]
    [InlineData("<ol><li>a</li><li>b[]</li></ol>", 5, "<ol start=\"5\"><li>a</li><li>b[]</li></ol>")]
    [InlineData("<ol start=\"5\"><li>a[]</li></ol>", 1, "<ol><li>a[]</li></ol>")]
    [InlineData("<ol><li value=\"3\">a[]</li></ol>", 0, "<ol start=\"0\"><li>a[]</li></ol>")]
    public void ChoosesFirstNumber(string markup, int number, string expected)
    {
        using var message = new EditedMessage(markup);
        message.Check(expected, EditCommands.SetListStart(number));
        Assert.Equal(number, new EditorState(message.Editor).Paragraph.ListStart);
    }

    [Fact]
    public void OtherListsLackFirstNumber()
    {
        foreach (var markup in (string[])["<ul><li>a[]</li></ul>", "<div>a[]</div>"])
        {
            using var message = new EditedMessage(markup);
            Assert.False(message.Editor.CanExecute(EditCommands.SetListStart(2)));
            Assert.Null(new EditorState(message.Editor).Paragraph.ListStart);
        }

        using var other = new EditedMessage("<ol style=\"list-style-type: lower-greek\"><li value=\"4\">a[]</li></ol>");
        var state = new EditorState(other.Editor).Paragraph;
        Assert.Null(state.ListMarkers);
        Assert.Equal(4, state.ListStart);
    }

    [Theory]
    [InlineData("<ul><li>a</li><li>b[]</li></ul>", "<ul><li>a<ul><li>b[]</li></ul></li></ul>")]
    [InlineData("<ul><li>a<ul><li>b</li></ul></li><li>c[]</li></ul>", "<ul><li>a<ul><li>b</li><li>c[]</li></ul></li></ul>")]
    [InlineData("<ul><li>a</li><li>[b</li><li>c]</li></ul>", "<ul><li>a<ul><li>[b</li><li>c]</li></ul></li></ul>")]
    [InlineData("<ul><li>a</li><li>b[]<ul><li>c</li></ul></li></ul>", "<ul><li>a<ul><li>b[]<ul><li>c</li></ul></li></ul></li></ul>")]
    [InlineData("<ul><li>a[]</li></ul>", "<ul style=\"margin-left: 40px\"><li>a[]</li></ul>")]
    [InlineData("<ul><li>a<ul><li>b[]</li></ul></li></ul>", "<ul><li>a<ul><li>b[]</li></ul></li></ul>")]
    [InlineData("<ul><li>a</li><ul><li>b[]</li></ul></ul>", "<ul><li>a</li><ul><li>b[]</li></ul></ul>")]
    [InlineData("<div>a[]</div>", "<div style=\"margin-left: 40px\">a[]</div>")]
    [InlineData("<div dir=\"rtl\" style=\"margin-right: 40px\">a[]</div>", "<div dir=\"rtl\" style=\"margin-right: 80px\">a[]</div>")]
    public void Indents(string markup, string expected)
    {
        EditedMessage.Check(markup, expected, EditCommands.Indent);
    }

    [Theory]
    [InlineData("<ul><li>a<ul><li>b[]</li></ul></li></ul>", "<ul><li>a</li><li>b[]</li></ul>")]
    [InlineData("<ul><li>a<ul><li>b[]</li><li>c</li></ul></li><li>d</li></ul>", "<ul><li>a</li><li>b[]<ul><li>c</li></ul></li><li>d</li></ul>")]
    [InlineData("<ul><li>a</li><ul><li>b[]</li><li>c</li></ul></ul>", "<ul><li>a</li><li>b[]</li><ul><li>c</li></ul></ul>")]
    [InlineData("<ul><li>a[]</li></ul>", "<div>a[]</div>")]
    // The items below another one move along with it.
    [InlineData("<ol><li>a[]<ol><li>b</li></ol></li><li>c</li></ol>", "<div>a[]</div><ol><li>b</li><li>c</li></ol>")]
    [InlineData("<ol><li>a</li><li>b[]<ol><li>c</li></ol></li></ol>", "<ol><li>a</li></ol><div>b[]</div><ol start=\"2\"><li>c</li></ol>")]
    [InlineData("<ul><li>a<ul><li>b[]</li></ul>c</li></ul>", "<ul><li>a</li><li>b[]<br>c</li></ul>")]
    [InlineData("<div style=\"margin-left: 80px\">a[]</div>", "<div style=\"margin-left: 40px\">a[]</div>")]
    [InlineData("<div style=\"margin-left: 40px\">a[]</div>", "<div>a[]</div>")]
    [InlineData("<blockquote style=\"margin: 0 0 0 40px; border: none\"><div>a</div><div>b[]</div></blockquote>", "<blockquote style=\"margin: 0 0 0 40px; border: none\"><div>a</div></blockquote><div>b[]</div>")]
    public void Outdents(string markup, string expected)
    {
        EditedMessage.Check(markup, expected, EditCommands.Outdent);
    }

    [Theory]
    [InlineData("<ul><li>a</li><li>[]<br></li></ul>", "<ul><li>a</li></ul><div>[]<br></div>")]
    [InlineData("<ul><li>a<ul><li>b</li><li>[]<br></li></ul></li></ul>", "<ul><li>a<ul><li>b</li></ul></li><li>[]<br></li></ul>")]
    [InlineData("<ul><li>a</li><li>[]<br></li><li>b</li></ul>", "<ul><li>a</li></ul><div>[]<br></div><ul><li>b</li></ul>")]
    [InlineData("<ul><li>a</li><li>[b]</li><li>c</li></ul>", "<ul><li>a</li></ul><div>[]<br></div><ul><li>c</li></ul>")]
    [InlineData("<dl><dt>a</dt><dd>[]<br></dd><dt>b</dt></dl>", "<dl><dt>a</dt></dl><div>[]<br></div><dl><dt>b</dt></dl>")]
    public void EnterInEmptyItemLeavesList(string markup, string expected)
    {
        EditedMessage.Check(markup, expected, EditCommands.InsertParagraph);
    }

    [Theory]
    [InlineData("<ul><li>a</li><li>[]b</li></ul>", "<ul><li>a</li></ul><div>[]b</div>")]
    [InlineData("<ul><li>a</li><li>[]</li></ul>", "<ul><li>a</li></ul><div>[]<br></div>")]
    [InlineData("<ul><li>a<ul><li>[]b</li></ul></li></ul>", "<ul><li>a</li><li>[]b</li></ul>")]
    [InlineData("<ul><li><div>a</div><div>[]b</div></li></ul>", "<ul><li><div>a[]b</div></li></ul>")]
    public void BackspaceRemovesBullet(string markup, string expected)
    {
        EditedMessage.Check(markup, expected, EditCommands.DeleteBackward);
    }
}
