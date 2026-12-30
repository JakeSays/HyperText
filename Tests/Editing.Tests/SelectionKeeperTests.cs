using HyperText.Dom;
using HyperText.Editing.Content;
using HyperText.Editing.Paragraphs;
using Xunit;

namespace HyperText.Editing.Tests;

// The selection after commands that move content to other elements
public sealed class SelectionKeeperTests
{
    // A list replaces the block, so all of its content is in another element.
    [Theory]
    [InlineData("<div>a[b]c</div>", "<ul><li>a[b]c</li></ul>")]
    [InlineData("<div>[abc]</div>", "<ul><li>[abc]</li></ul>")]
    [InlineData("<div>[]<br></div>", "<ul><li>[]<br></li></ul>")]
    [InlineData("<div>a[]<img></div>", "<ul><li>a[]<img></li></ul>")]
    [InlineData("<div><img>[]<img></div>", "<ul><li><img>[]<img></li></ul>")]
    [InlineData("<div><img>[<img>]</div>", "<ul><li><img>[<img>]</li></ul>")]
    [InlineData("<div><img>[]</div>", "<ul><li><img>[]</li></ul>")]
    [InlineData("<div>a<br>[]<br></div>", "<ul><li>a<br>[]<br></li></ul>")]
    [InlineData("<div><b>[a</b><i>b]</i></div>", "<ul><li><b>[a</b><i>b]</i></li></ul>")]
    [InlineData("<div>  [a]  </div>", "<ul><li>[a]</li></ul>")]
    public void SelectionMovesWithContent(string markup, string expected)
    {
        using var message = new EditedMessage(markup);
        var keeper = new SelectionKeeper(message.Editor.Session);
        var item = BlockEditor.Rename((Element)message.Body.FirstChild!, HtmlTag.Li);
        StructureEditor.Wrap(message.Document.CreateElement(HtmlTag.Ul), [item]);

        // The tree itself does not move the selection along with the content.
        message.Document.Selection.Collapse(message.Body, 0);
        keeper.Restore();
        Assert.Equal(expected, message.GetMarkup());
    }

    // The paragraph with the caret is gone, so the caret goes to the closest one.
    [Fact]
    public void ChoosesOtherParagraph()
    {
        using var message = new EditedMessage("<div>a</div><hr><div>b</div>[]");
        var keeper = new SelectionKeeper(message.Editor.Session);
        message.Body.LastChild!.Remove();
        message.Document.Selection.Collapse(message.Body, 0);
        keeper.Restore();
        Assert.True(message.Body.Contains(message.Editor.Session.Start.Node));
    }
}
