using Std.Html.Editing.State;
using Xunit;

namespace Std.Html.Editing.Tests.State;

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
