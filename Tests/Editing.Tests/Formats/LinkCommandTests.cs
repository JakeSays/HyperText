using System;
using HyperText.Editing.Commands;
using HyperText.Editing.Formats;
using Xunit;

namespace HyperText.Editing.Tests.Formats;

public sealed class LinkCommandTests
{
    private const string Address = "https://a.example/";

    [Theory]
    [InlineData("<p>a[b]c</p>", "<p>a<a href=\"https://a.example/\">[b]</a>c</p>")]
    [InlineData("<p>a[b<b>c</b>]</p>", "<p>a<a href=\"https://a.example/\">[b<b>c]</b></a></p>")]
    [InlineData("<p>a[b</p><p>c]d</p>", "<p>a<a href=\"https://a.example/\">[b</a></p><p><a href=\"https://a.example/\">c]</a>d</p>")]
    // A link cannot be inside of another one.
    [InlineData("<p><a href=\"x\">a[b]c</a></p>", "<p><a href=\"x\">a</a><a href=\"https://a.example/\">[b]</a><a href=\"x\">c</a></p>")]
    // The target of a link is the same kind of element, so another element replaces it.
    [InlineData("<p><a name=\"x\">a[b]c</a></p>", "<p><span id=\"x\">a<a href=\"https://a.example/\">[b]</a>c</span></p>")]
    [InlineData("<p><a>a[b]c</a></p>", "<p>a<a href=\"https://a.example/\">[b]</a>c</p>")]
    // If nothing is selected, the whole link changes.
    [InlineData("<p><a href=\"x\">a[]b</a>c</p>", "<p><a href=\"https://a.example/\">a[]b</a>c</p>")]
    [InlineData("<p>a[]b</p>", "<p>a<a href=\"https://a.example/\">https://a.example/[]</a>b</p>")]
    [InlineData("<p>a[<img src=\"x\">]</p>", "<p>a<a href=\"https://a.example/\">[<img src=\"x\">]</a></p>")]
    public void SetsAddress(string markup, string expected)
    {
        EditedMessage.Check(markup, expected, EditCommands.SetLink(Address));
    }

    [Theory]
    [InlineData("<p>a[]b</p>", "<p>a<a href=\"https://a.example/\">x y[]</a>b</p>")]
    [InlineData("<p>a[b]c</p>", "<p>a<a href=\"https://a.example/\">x y[]</a>c</p>")]
    [InlineData("<p><a href=\"x\">a[]b</a>c</p>", "<p><a href=\"https://a.example/\">x y[]</a>c</p>")]
    [InlineData("<p><b>a[b]c</b></p>", "<p><b>a<a href=\"https://a.example/\">x y[]</a>c</b></p>")]
    [InlineData("<p><a href=\"x\"><b>a</b><i>b[]<br>c</i></a></p>", "<p><a href=\"https://a.example/\"><b>x y[]</b></a></p>")]
    [InlineData("<p><a href=\"x\">[]<img src=\"b\"></a></p>", "<p><a href=\"https://a.example/\">x y[]</a></p>")]
    // The same text keeps its formats.
    [InlineData("<p>[x <b>y</b>]</p>", "<p><a href=\"https://a.example/\">[x <b>y]</b></a></p>")]
    [InlineData("<p><a href=\"x\">x <b>[]y</b></a></p>", "<p><a href=\"https://a.example/\">x <b>[]y</b></a></p>")]
    public void SetsAddressAndText(string markup, string expected)
    {
        EditedMessage.Check(markup, expected, EditCommands.SetLink(Address, "x y"));
    }

    [Theory]
    [InlineData("<p>a<a href=\"x\">b[]c</a>d</p>", "<p>ab[]cd</p>")]
    [InlineData("<p>a<a href=\"x\">b[c]d</a>e</p>", "<p>a<a href=\"x\">b</a>[c]<a href=\"x\">d</a>e</p>")]
    [InlineData("<p>[a<a href=\"x\"><b>b</b></a>c]</p>", "<p>[a<b>b</b>c]</p>")]
    [InlineData("<p><a href=\"x\" style=\"color: red\">a[]</a></p>", "<p><span style=\"color: red\">a[]</span></p>")]
    [InlineData("<p>a<a href=\"x\">[]<img src=\"b\"></a>c</p>", "<p>a[]<img src=\"b\">c</p>")]
    [InlineData("<pre><a href=\"x\">\n[]a</a></pre>", "<pre><br>[]a</pre>")]
    public void RemovesLinks(string markup, string expected)
    {
        EditedMessage.Check(markup, expected, EditCommands.RemoveLink);
    }

    [Fact]
    public void RemovingNeedsLink()
    {
        using var message = new EditedMessage("<p>a[]b</p>");
        Assert.False(message.Editor.CanExecute(EditCommands.RemoveLink));
        using var link = new EditedMessage("<p><a href=\"x\">a[]b</a></p>");
        Assert.True(link.Editor.CanExecute(EditCommands.RemoveLink));
    }

    // The text after a link does not belong to it.
    [Fact]
    public void TypingContinuesAfterLink()
    {
        EditedMessage.Check(
            "<p>a[]</p>",
            "<p>a<a href=\"https://a.example/\">b</a>c[]</p>",
            EditCommands.SetLink(Address, "b"),
            EditCommands.InsertText("c"));
    }

    [Theory]
    [InlineData("a.example", "https://a.example")]
    [InlineData(" a.example/b?c=d ", "https://a.example/b?c=d")]
    [InlineData("a.example:8080/b", "https://a.example:8080/b")]
    [InlineData("//a.example", "https://a.example")]
    [InlineData("http://a.example", "http://a.example")]
    [InlineData("b@a.example", "mailto:b@a.example")]
    [InlineData("mailto:b@a.example", "mailto:b@a.example")]
    [InlineData("https://b@a.example/", "https://b@a.example/")]
    [InlineData("tel:123", "tel:123")]
    [InlineData("#b", "#b")]
    [InlineData("javascript:alert(1)", null)]
    [InlineData(" JavaScript:alert(1)", null)]
    [InlineData("java\tscript:alert(1)", "https://java\tscript:alert(1)")]
    [InlineData("data:text/html,a", null)]
    [InlineData(" ", null)]
    public void AddressesGetTheirProtocol(string address, string? expected)
    {
        Assert.Equal(expected, LinkAddress.Complete(address));
    }

    [Fact]
    public void ScriptsAreRefused()
    {
        Assert.Throws<ArgumentException>(static () => EditCommands.SetLink("javascript:alert(1)"));
    }

    [Theory]
    [InlineData("<p>a[]b</p>", "<p>a</p><hr><p>[]b</p>")]
    [InlineData("<p>a[]</p>", "<p>a</p><hr><p>[]<br></p>")]
    [InlineData("<ul><li>a[]b</li></ul>", "<ul><li>a</li><li><hr></li><li>[]b</li></ul>")]
    public void InsertsHorizontalLine(string markup, string expected)
    {
        EditedMessage.Check(markup, expected, EditCommands.InsertHorizontalLine);
    }
}
