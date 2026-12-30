using HyperText.Editing.Cleaning;
using Xunit;

namespace HyperText.Editing.Tests.Cleaning;

public sealed class DocumentMarkupTests
{
    private const string Start = "<html><head><meta charset=\"utf-8\"></head><body>";
    private const string End = "</body></html>";

    // The doctype decides about the rules for the layout.
    [Theory]
    [InlineData("", "<html>")]
    [InlineData("<!DOCTYPE html>", "<!DOCTYPE html><html>")]
    [InlineData("<!DOCTYPE HTML PUBLIC \"-//W3C//DTD HTML 4.01//EN\">", "<!DOCTYPE html PUBLIC \"-//W3C//DTD HTML 4.01//EN\"><html>")]
    [InlineData("<!DOCTYPE html PUBLIC \"-//A\" \"http://a.example/b.dtd\">", "<!DOCTYPE html PUBLIC \"-//A\" \"http://a.example/b.dtd\"><html>")]
    [InlineData("<!DOCTYPE html SYSTEM \"about:legacy-compat\">", "<!DOCTYPE html SYSTEM \"about:legacy-compat\"><html>")]
    public void KeepsTheDoctype(string doctype, string expected)
    {
        var content = CleanedMessage.Create(doctype + "<p>a</p>");
        Assert.StartsWith(expected, DocumentMarkup.Create(content));
    }

    // Saving and loading a document must never change it, however often that happens.
    [Theory]
    [InlineData("<div>a</div><div><br></div><div class=\"htmlcontrol-signature\">b</div>")]
    [InlineData("<div style=\"font-family: Arial, sans-serif; font-size: 11pt\">a <b>b</b></div><ul><li>c</li></ul>")]
    [InlineData("<div class=\"htmlcontrol-quote\"><blockquote type=\"cite\" style=\"margin: 0 0 0 8px; border-left: 1px solid #cccccc; padding-left: 8px\"><p>a</p></blockquote></div>")]
    [InlineData("<div style=\"position: relative; z-index: 0\"><p style=\"position: absolute; top: 0\">a</p></div>")]
    [InlineData("<div>a<span style=\"display: inline-block; vertical-align: top; width: 20.5px; height: 18px\"></span>b</div>")]
    [InlineData("<table style=\"border-collapse: collapse\"><tbody><tr><td style=\"padding: 4px\">a</td></tr></tbody></table>")]
    public void KeepsADraft(string body)
    {
        var markup = $"<!DOCTYPE html>{Start}{body}{End}";
        Assert.Equal(markup, DocumentMarkup.Create(CleanedMessage.Create(markup, isDraft: true)));
    }
}
