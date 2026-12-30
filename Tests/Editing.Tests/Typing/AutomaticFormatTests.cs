using HyperText.Editing.Typing;
using Xunit;

namespace HyperText.Editing.Tests.Typing;

public sealed class AutomaticFormatTests
{
    private const string Line = "<div>[]<br></div>";

    // A line break in the text stands for the Enter key.
    [Theory]
    [InlineData("* a", "<ul><li>a[]</li></ul>")]
    [InlineData("- a", "<ul><li>a[]</li></ul>")]
    [InlineData("1. a", "<ol><li>a[]</li></ol>")]
    [InlineData("2. a", "<div>2. a[]</div>")]
    [InlineData("a * b", "<div>a * b[]</div>")]
    [InlineData("- - a", "<ul><li>- a[]</li></ul>")]
    [InlineData("a--b", "<div>a—b[]</div>")]
    [InlineData("a---b", "<div>a—-b[]</div>")]
    [InlineData("---\na", "<hr><div>a[]</div>")]
    [InlineData("a\n---\nb", "<div>a</div><hr><div>b[]</div>")]
    [InlineData("a ---\nb", "<div>a —-</div><div>b[]</div>")]
    [InlineData("1/2 a", "<div>½ a[]</div>")]
    [InlineData("(3/4 a", "<div>(¾ a[]</div>")]
    [InlineData("1/4, a", "<div>¼, a[]</div>")]
    [InlineData("(3/4) a", "<div>(¾) a[]</div>")]
    [InlineData("1/2/26", "<div>1/2/26[]</div>")]
    [InlineData("the 1st.", "<div>the 1<sup>st</sup>.[]</div>")]
    [InlineData("1st, 2nd; 3rd: 4th! 5th?", "<div>1<sup>st</sup>, 2<sup>nd</sup>; 3<sup>rd</sup>: 4<sup>th</sup>! 5<sup>th</sup>?[]</div>")]
    [InlineData("(the 1st) a", "<div>(the 1<sup>st</sup>) a[]</div>")]
    [InlineData("1st.a", "<div>1<sup>st</sup>.a[]</div>")]
    [InlineData("1.2nd.", "<div>1.2nd.[]</div>")]
    [InlineData("www.1st.example a", "<div><a href=\"https://www.1st.example\">www.1st.example</a> a[]</div>")]
    [InlineData("11/2 a", "<div>11/2 a[]</div>")]
    [InlineData("1/20 a", "<div>1/20 a[]</div>")]
    [InlineData("the 1st a", "<div>the 1<sup>st</sup> a[]</div>")]
    [InlineData("22ND a", "<div>22<sup>ND</sup> a[]</div>")]
    [InlineData("13th a", "<div>13<sup>th</sup> a[]</div>")]
    [InlineData("13rd a", "<div>13rd a[]</div>")]
    [InlineData("a1st b", "<div>a1st b[]</div>")]
    [InlineData("st a", "<div>st a[]</div>")]
    public void TypedTextChanges(string text, string expected)
    {
        using var message = new EditedMessage(Line);
        Type(message, text);
        Assert.Equal(expected, message.GetMarkup());
        message.CheckTree();
    }

    // The new line does not look like the word before it.
    [Theory]
    [InlineData("<div>[]<br></div>", "1st", true, "<div>1<sup>st</sup></div><div>b[]</div>")]
    [InlineData("<div>[]<br></div>", "1st", false, "<div>1<sup>st</sup><br>b[]</div>")]
    [InlineData("<div>[]<br></div>", "the 1/2", true, "<div>the ½</div><div>b[]</div>")]
    [InlineData("<div>[]<br></div>", "1/2", false, "<div>½<br>b[]</div>")]
    [InlineData("<div>([] c</div>", "2nd", true, "<div>(2<sup>nd</sup></div><div>b[] c</div>")]
    [InlineData("<div>[]c</div>", "2nd", true, "<div>2nd</div><div>b[]c</div>")]
    [InlineData("<div>[]<br></div>", "1st ", true, "<div>1<sup>st</sup></div><div>b[]</div>")]
    [InlineData("<ul><li>[]<br></li></ul>", "3rd", true, "<ul><li>3<sup>rd</sup></li><li>b[]</li></ul>")]
    [InlineData("<div><b>[]<br></b></div>", "4th", true, "<div><b>4<sup>th</sup></b></div><div><b>b[]</b></div>")]
    public void WordChangesAtLineEnd(string markup, string text, bool isParagraph, string expected)
    {
        using var message = new EditedMessage(markup);
        Type(message, text);
        message.Editor.TypeLineEnd(isParagraph);
        Type(message, "b");
        Assert.Equal(expected, message.GetMarkup().Replace("&nbsp;</div>", "</div>"));
        message.CheckTree();
    }

    // The first step back is the automatic change, and the second one is the new line.
    [Theory]
    [InlineData("1st")]
    [InlineData("1/2")]
    public void UndoKeepsNewLine(string text)
    {
        using var message = new EditedMessage(Line);
        Type(message, text + "\n");
        message.Editor.History.Undo();
        Assert.Equal($"<div>{text}</div><div>[]<br></div>", message.GetMarkup());
        message.Editor.History.Undo();
        Assert.Equal($"<div>{text}[]</div>", message.GetMarkup());
    }

    [Theory]
    [InlineData("https://a.example/b?c=d a", "<div><a href=\"https://a.example/b?c=d\">https://a.example/b?c=d</a> a[]</div>")]
    [InlineData("see www.a.example. a", "<div>see <a href=\"https://www.a.example\">www.a.example</a>. a[]</div>")]
    [InlineData("b@a.example a", "<div><a href=\"mailto:b@a.example\">b@a.example</a> a[]</div>")]
    [InlineData("<b@a.example> a", "<div>&lt;<a href=\"mailto:b@a.example\">b@a.example</a>&gt; a[]</div>")]
    [InlineData("(www.a.example/b_(c)) a", "<div>(<a href=\"https://www.a.example/b_(c)\">www.a.example/b_(c)</a>) a[]</div>")]
    [InlineData("www.a.example\nb", "<div><a href=\"https://www.a.example\">www.a.example</a></div><div>b[]</div>")]
    [InlineData("www.a.example a www.b.example b", "<div><a href=\"https://www.a.example\">www.a.example</a> a <a href=\"https://www.b.example\">www.b.example</a> b[]</div>")]
    [InlineData("(b@a.example). a", "<div>(<a href=\"mailto:b@a.example\">b@a.example</a>). a[]</div>")]
    [InlineData("\"www.a.example\", a", "<div>\"<a href=\"https://www.a.example\">www.a.example</a>\", a[]</div>")]
    [InlineData("xwww.a.example a", "<div>xwww.a.example a[]</div>")]
    [InlineData("b@a.example/c a", "<div>b@a.example/c a[]</div>")]
    [InlineData("b@a..example a", "<div>b@a..example a[]</div>")]
    [InlineData("... )) a", "<div>... )) a[]</div>")]
    [InlineData("www. a", "<div>www. a[]</div>")]
    [InlineData("www.a a", "<div>www.a a[]</div>")]
    [InlineData("http:// a", "<div>http:// a[]</div>")]
    [InlineData("a@b a", "<div>a@b a[]</div>")]
    [InlineData("@a.example a", "<div>@a.example a[]</div>")]
    [InlineData("javascript:a a", "<div>javascript:a a[]</div>")]
    public void AddressesBecomeLinks(string text, string expected)
    {
        using var message = new EditedMessage(Line);
        Type(message, text);
        Assert.Equal(expected, message.GetMarkup());
        message.CheckTree();
    }

    [Theory]
    // The other half of the paragraph stays.
    [InlineData("<div>[]b</div>", "- ", "<div>- []b</div>")]
    [InlineData("<div>[] b</div>", "1/2 ", "<div>½ []b</div>")]
    [InlineData("<div>a<b>1[]</b></div>", "st ", "<div>a<b>1st&nbsp;[]</b></div>")]
    [InlineData("<div><b>1[]</b></div>", "st ", "<div><b>1<sup>st</sup>&nbsp;[]</b></div>")]
    [InlineData("<div><b>www.a[]</b>b</div>", ".example ", "<div><b><a href=\"https://www.a.example\">www.a.example</a> []</b>b</div>")]
    // The user has made these places on purpose.
    [InlineData("<ul><li>[]<br></li></ul>", "- ", "<ul><li>-&nbsp;[]</li></ul>")]
    [InlineData("<div><a href=\"x\">www.a.examp[]e</a></div>", "l ", "<div><a href=\"x\">www.a.exampl []e</a></div>")]
    [InlineData("<pre>[]a</pre>", "a--b 1/2 www.a.example ", "<pre>a--b 1/2 www.a.example []a</pre>")]
    public void PlacesInsideOfMessage(string markup, string text, string expected)
    {
        using var message = new EditedMessage(markup);
        Type(message, text);
        Assert.Equal(expected, message.GetMarkup());
        message.CheckTree();
    }

    [Theory]
    [InlineData("* ", "<div>*&nbsp;[]</div>")]
    [InlineData("a--", "<div>a--[]</div>")]
    [InlineData("1/2 ", "<div>1/2&nbsp;[]</div>")]
    [InlineData("1st ", "<div>1st&nbsp;[]</div>")]
    [InlineData("www.a.example ", "<div>www.a.example&nbsp;[]</div>")]
    public void UndoBringsTypedTextBack(string text, string expected)
    {
        using var message = new EditedMessage(Line);
        Type(message, text);
        var changed = message.GetMarkup();
        message.Editor.History.Undo();
        Assert.Equal(expected, message.GetMarkup());
        message.Editor.History.Redo();
        Assert.Equal(changed, message.GetMarkup());
        message.Editor.History.Undo();
        message.Editor.History.Undo();
        Assert.Equal(Line, message.GetMarkup());
    }

    [Theory]
    [InlineData(AutomaticFormats.BulletedLists, "- a")]
    [InlineData(AutomaticFormats.NumberedLists, "1. a")]
    [InlineData(AutomaticFormats.Dashes, "a--b")]
    [InlineData(AutomaticFormats.HorizontalLines | AutomaticFormats.Dashes, "---")]
    [InlineData(AutomaticFormats.Fractions, "1/2 a")]
    [InlineData(AutomaticFormats.Ordinals, "1st a")]
    [InlineData(AutomaticFormats.Links, "www.a.example a")]
    public void HostCanSwitchEachChangeOff(AutomaticFormats formats, string text)
    {
        using var message = new EditedMessage(Line);
        message.Options.AutomaticFormats = AutomaticFormats.All & ~formats;
        Type(message, text);
        Assert.Equal($"<div>{text}[]</div>", message.GetMarkup());
    }

    [Theory]
    [InlineData("<div>see www.a.example[]</div>", "<div>see <a href=\"https://www.a.example\">www.a.example[]</a></div>")]
    [InlineData("<div>see www.a.example[] b</div>", "<div>see <a href=\"https://www.a.example\">www.a.example[]</a> b</div>")]
    [InlineData("<div>see www.a.exam[]ple</div>", null)]
    [InlineData("<div>see www.a.examp[le]</div>", null)]
    [InlineData("<div>see[]</div>", null)]
    [InlineData("[]", null)]
    public void CompletesLinkBeforeCaret(string markup, string? expected)
    {
        using var message = new EditedMessage(markup);
        Assert.Equal(expected is not null, message.Editor.CompleteLink());
        Assert.Equal(expected ?? markup, message.GetMarkup());
    }

    // A message in plain text only gets other characters.
    [Fact]
    public void PlainTextStaysPlain()
    {
        using var message = new EditedMessage(Line);
        message.Options.AllowFormatting = false;
        Type(message, "- a--b 1/2 1st www.a.example c\n---\n");
        Assert.Equal("<div>- a—b ½ 1st www.a.example c</div><div>—-</div><div>[]<br></div>", message.GetMarkup());
    }

    private static void Type(EditedMessage message, string text)
    {
        foreach (var character in text)
        {
            if (character is '\n')
            {
                message.Editor.TypeLineEnd(true);
            }
            else
            {
                message.Editor.Type(character.ToString());
            }
        }
    }
}
