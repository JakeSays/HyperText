using System.Collections.Generic;
using HyperText.Editing.Email;
using HyperText.Editing.Formats;
using HyperText.Editing.Tests.Cleaning;
using Xunit;

namespace HyperText.Editing.Tests.Email;

public sealed class ReplyMarkupTests
{
    private const string Start = "<html><head><meta charset=\"utf-8\"></head><body>";
    private const string End = "</body></html>";

    [Fact]
    public void PutsTheOriginalIntoAQuote()
    {
        var content = CleanedMessage.Create("<!DOCTYPE html><p>a</p>");
        var result = ReplyMarkup.Create(content, "On Friday, Dana <dana@a.example> sent this:", false, []);
        const string Expected = "<!DOCTYPE html>" + Start + """
            <div><br></div><div><br></div><div class="htmlcontrol-quote"><div><div>On Friday, Dana &lt;dana@a.example&gt; sent this:</div></div><blockquote type="cite" style="margin: 0 0 0 8px; border-left: 1px solid #cccccc; padding-left: 8px"><p>a</p></blockquote></div>
            """ + End;
        Assert.Equal(Expected, result);
    }

    [Fact]
    public void ForwardsWithoutAQuote()
    {
        var content = CleanedMessage.Create("<!DOCTYPE html><p>a</p>");
        var result = ReplyMarkup.Create(content, "From: Dana\r\n\r\nSubject: b", true, []);
        const string Expected = "<div class=\"htmlcontrol-quote\"><div><div>From: Dana</div><div><br></div><div>Subject: b</div></div><p>a</p></div>" + End;
        Assert.EndsWith(Expected, result);
    }

    [Fact]
    public void UsesTheFontOfNewText()
    {
        var content = CleanedMessage.Create("<p>a</p>");
        var formats = new Dictionary<InheritedFormat, string>();
        new TextFormat("Arial", 11).AddTo(formats);
        var result = ReplyMarkup.Create(content, "b", true, formats);
        const string Style = "style=\"font-family: Arial; font-size: 11pt\"";
        Assert.Contains($"<body><div {Style}><br></div>", result);
        Assert.Contains($"<div {Style}><div>b</div></div><p>a</p>", result);
    }
}
