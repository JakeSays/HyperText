using System;
using System.Linq;
using System.Text;
using HyperText.Dom.Elements;
using HyperText.Dom.Events;
using HyperText.Dom.Forms;
using Xunit;

namespace HyperText.Dom.Tests;

public sealed class FormSubmissionTests
{
    // Each expected text contains the entries, separated by spaces.
    [Theory]
    [InlineData("<input name=a value=1><input value=2><input name='' value=3>", "a=1")]
    [InlineData("<input name=a value=1 disabled><fieldset disabled><legend><input name=b value=2></legend><input name=c value=3></fieldset>", "b=2")]
    [InlineData("<input type=checkbox name=a checked><input type=checkbox name=b><input type=radio name=c value=1 checked>", "a=on c=1")]
    [InlineData("<input type=submit name=a value=1><button name=b value=2></button><input type=reset name=c value=3><input type=button name=d value=4>", "")]
    [InlineData("<select name=a><option>1<option selected>2</select><select name=b multiple><option selected>1<option selected disabled>2<option selected>3</select>", "a=2 b=1 b=3")]
    [InlineData("<textarea name=a>\n1\n2</textarea>", "a=1\n2")]
    [InlineData("<textarea name=a wrap=hard cols=3>abcdef</textarea>", "a=abc\ndef")]
    [InlineData("<datalist><input name=a value=1></datalist><input name=b value=2>", "b=2")]
    [InlineData("<input type=file name=a>", "a=")]
    [InlineData("<input type=hidden name=_CHARSET_ value=x>", "_CHARSET_=UTF-8")]
    [InlineData("<input name=a value=1 dirname=d><p dir=rtl><textarea name=b dirname=e>2</textarea></p>", "a=1 d=ltr b=2 e=rtl")]
    [InlineData("<output name=a>1</output><object name=b></object><input type=image name=c>", "")]
    public void AFormCollectsItsFields(string fields, string expected)
    {
        var form = new Page($"<form id=x>{fields}</form>").FindElement<FormElement>();
        Assert.Equal(expected, GetText(new FormData(form)));
    }

    [Fact]
    public void OnlyTheClickedButtonHasAnEntry()
    {
        var page = new Page("<form id=x><input type=submit name=a value=1 id=a><button name=b value=2 id=b></button><input type=image name=c id=c><input name=d id=d></form><button id=e></button>");
        var form = page.FindElement<FormElement>();
        Assert.Equal("a=1 d=", GetText(new FormData(form, page.FindElement<InputElement>("a"))));
        Assert.Equal("b=2 d=", GetText(new FormData(form, page.FindElement<ButtonElement>("b"))));
        Assert.Equal("c.x=0 c.y=0 d=", GetText(new FormData(form, page.FindElement<InputElement>("c"))));
        Assert.Throws<ArgumentException>(() => new FormData(form, page.FindElement<InputElement>("d")));
        Assert.Throws<DomException>(() => new FormData(form, page.FindElement<ButtonElement>("e")));
    }

    [Fact]
    public void AListenerCanChangeTheEntries()
    {
        var page = new Page("<form id=x><input name=a value=1></form>");
        page.FindElement().AddEventListener("formdata", dispatchedEvent =>
        {
            var data = ((FormDataEvent)dispatchedEvent).FormData;
            data.Append("b", "2");
            data.Append("a", "3");
            data.Append("c", "4");
            data.Set("a", "5");
            data.Delete("c");
            Assert.Throws<DomException>(() => new FormData(page.FindElement<FormElement>()));
        });
        Assert.Equal("a=5 b=2", GetText(new FormData(page.FindElement<FormElement>())));
    }

    [Theory]
    [InlineData("<form id=x action='/a?b#c'>", "https://example.com/a?n=1+2%0D%0A%C3%A4&n=#c")]
    [InlineData("<form id=x>", "https://example.com/page?n=1+2%0D%0A%C3%A4&n=#place")]
    [InlineData("<form id=x action=mailto:a@b.example?subject=s>", "mailto:a@b.example?n=1%202%0D%0A%C3%A4&n=")]
    [InlineData("<form id=x action=ftp://a.example/b?c>", "ftp://a.example/b?c")]
    [InlineData("<form id=x method=post action=mailto:a@b.example?subject=s>", "mailto:a@b.example?subject=s&body=n=1+2%0D%0A%C3%A4&n=")]
    [InlineData("<form id=x method=post enctype=text/plain action=mailto:a@b.example>", "mailto:a@b.example?body=n=1%202%0D%0A%C3%A4%0D%0An=%0D%0A")]
    [InlineData("<form id=x method=post action='/a?b#c'>", "https://example.com/a?b#c")]
    [InlineData("<form id=x action='/a' accept-charset='unknown windows-1252'>", "https://example.com/a?n=1+2%0D%0A%E4&n=")]
    [InlineData("<form id=x action='/a' accept-charset='windows-1251'>", "https://example.com/a?n=1+2%0D%0A%26%23228%3B&n=")]
    [InlineData("<form id=x action='/a' accept-charset='utf-16'>", "https://example.com/a?n=1+2%0D%0A%C3%A4&n=")]
    [InlineData("<form id=x target=t action=/a><base target=u>", "https://example.com/a?n=1+2%0D%0A%C3%A4&n= t")]
    [InlineData("<base target=u><form id=x action=/a>", "https://example.com/a?n=1+2%0D%0A%C3%A4&n= u")]
    public void TheMethodDecidesWhereTheDataGoes(string form, string expected)
    {
        var page = new Page($"{form}<textarea name=n>1 2\n\u00E4</textarea><input name=n></form>");
        page.FindElement<FormElement>().Submit();
        Assert.Equal([$"submit {expected}"], page.Host.Requests);
        Assert.Equal("n=1 2\n\u00E4 n=", GetText(page.Host.Submission!.Data));
    }

    [Fact]
    public void ABodyHasOneOfThreeForms()
    {
        var page = new Page("<form id=x method=post action=/a><input name='a\"b' value='1 &amp; 2'><input type=file name=f id=f></form>");
        var form = page.FindElement<FormElement>();
        page.FindElement<InputElement>("f").Files = [new HostFile("c.txt", "text/plain", "content"u8.ToArray())];
        form.Submit();
        Assert.True(page.Host.Submission!.HasBody);
        Assert.Equal("application/x-www-form-urlencoded", page.Host.Submission.ContentType);
        Assert.Equal("a%22b=1+%26+2&f=c.txt", GetBody(page));

        form.Enctype = "text/plain";
        form.Submit();
        Assert.Equal("text/plain", page.Host.Submission.ContentType);
        Assert.Equal("a\"b=1 & 2\r\nf=c.txt\r\n", GetBody(page));

        form.Enctype = "multipart/form-data";
        form.Submit();
        var boundary = page.Host.Submission.ContentType!["multipart/form-data; boundary=".Length..];
        var expected = $"""
            --{boundary}
            Content-Disposition: form-data; name="a%22b"

            1 & 2
            --{boundary}
            Content-Disposition: form-data; name="f"; filename="c.txt"
            Content-Type: text/plain

            content
            --{boundary}--

            """;
        Assert.Equal(expected.ReplaceLineEndings("\r\n"), GetBody(page));
    }

    [Fact]
    public void AButtonCanReplaceTheSettings()
    {
        var page = new Page("<form id=x action=/a target=t><button id=b name=n value=1 formaction=/b formmethod=post formenctype=text/plain formtarget=u></button></form>");
        page.FindElement<ButtonElement>("b").Click();
        Assert.Equal(["submit https://example.com/b u"], page.Host.Requests);
        Assert.Equal("n=1\r\n", GetBody(page));
        Assert.Same(page.FindElement("b"), page.Host.Submission!.Submitter);
    }

    [Fact]
    public void OnlyAUserCausesEventsAndChecks()
    {
        var page = new Page("<form id=x action=/a><input id=i required><button id=b></button><button id=n formnovalidate></button></form>");
        page.Record("invalid", "submit", "formdata");
        page.FindElement<ButtonElement>("b").Click();
        Assert.Equal("invalid i", page.FlushEvents());
        Assert.Equal(["invalid i"], page.Host.Requests);

        page.FindElement<ButtonElement>("n").Click();
        Assert.Equal("submit x, formdata x", page.FlushEvents());
        page.FindElement<FormElement>().Submit();
        Assert.Equal("formdata x", page.FlushEvents());
        page.FindElement<FormElement>().RequestSubmit();
        Assert.Equal("invalid i", page.FlushEvents());
        Assert.Equal(4, page.Host.Requests.Count);
    }

    [Fact]
    public void AListenerCanPreventTheSubmission()
    {
        var page = new Page("<form id=x action=/a><button id=b></button></form>");
        Element? submitter = null;
        page.FindElement().AddEventListener("submit", dispatchedEvent =>
        {
            submitter = ((SubmitEvent)dispatchedEvent).Submitter;
            page.FindElement<FormElement>().RequestSubmit();
            dispatchedEvent.PreventDefault();
        });
        page.FindElement<ButtonElement>("b").Click();
        Assert.Same(page.FindElement("b"), submitter);
        Assert.Empty(page.Host.Requests);
    }

    [Theory]
    [InlineData("<form id=x action=javascript:a><button id=b></button></form>")]
    [InlineData("<form id=x action='http://['><button id=b></button></form>")]
    [InlineData("<form id=x><button id=b disabled></button></form>")]
    [InlineData("<form id=x><button id=b type=button></button></form>")]
    [InlineData("<button id=b></button>")]
    public void SomeClicksDoNotSubmitAnything(string markup)
    {
        var page = new Page(markup);
        page.FindElement<ButtonElement>("b").Click();
        Assert.Empty(page.Host.Requests);
    }

    [Fact]
    public void AFormOutsideOfTheDocumentIsNotSubmitted()
    {
        var page = new Page("<form id=x></form>");
        var form = page.FindElement<FormElement>();
        form.Remove();
        form.Submit();
        form.RequestSubmit();
        Assert.Empty(page.Host.Requests);
    }

    [Fact]
    public void ADialogBoxOnlyCloses()
    {
        var page = new Page("<dialog id=d open><form method=dialog><button id=b value=yes></button></form></dialog>");
        page.FindElement<ButtonElement>("b").Click();
        Assert.False(page.FindElement<DialogElement>("d").IsOpen);
        Assert.Equal("yes", page.FindElement<DialogElement>("d").ReturnValue);
        Assert.Null(page.Host.Submission);
    }

    [Fact]
    public void AResetReturnsToTheMarkup()
    {
        var page = new Page("<form id=x><input id=a value=1><textarea id=b>2</textarea><select id=c><option>3<option>4</select><output id=d>5</output><input type=reset id=r></form>");
        page.Record("reset");
        page.FindElement<InputElement>("a").Value = "x";
        page.FindElement<TextAreaElement>("b").Value = "x";
        page.FindElement<SelectElement>("c").SelectedIndex = 1;
        page.FindElement<OutputElement>("d").Value = "x";
        page.FindElement<InputElement>("r").Click();
        Assert.Equal("reset x", page.FlushEvents());
        Assert.Equal("1", page.FindElement<InputElement>("a").Value);
        Assert.Equal("2", page.FindElement<TextAreaElement>("b").Value);
        Assert.Equal("3", page.FindElement<SelectElement>("c").Value);
        Assert.Equal("5", page.FindElement<OutputElement>("d").Value);
    }

    [Fact]
    public void AFormFindsItsElements()
    {
        var page = new Page("<form id=x><input id=a><img name=i><input type=image id=m><fieldset id=f><button name=b></button></fieldset><label></label></form><input id=o form=x>");
        var form = page.FindElement<FormElement>();
        Assert.Equal(4, form.Count);
        Assert.Equal(["a", "f", "", "o"], form.Elements.Select(element => element.Id));
        Assert.IsType<ButtonElement>(form["b"]);
        Assert.IsType<ImageElement>(form["i"]);
        Assert.Null(form["m"]);
        Assert.Same(page.FindElement("o"), form[3]);
        Assert.Single(page.FindElement<FieldSetElement>("f").Elements);
    }

    [Fact]
    public void AReferenceToAFormOnlyCountsInADocument()
    {
        var page = new Page("<div id=d><form id=x></form><form id=y><input id=a form=x></form></div>");
        var root = page.FindElement("d");
        var target = page.FindElement("x");
        var ancestor = page.FindElement("y");
        var input = page.FindElement<InputElement>("a");
        Assert.Same(target, input.Form);
        root.Remove();
        Assert.Same(ancestor, input.Form);
        page.Document.Body!.AppendChild(root);
        Assert.Same(target, input.Form);
    }

    // The place of the click inside of an image button is a part of the data.
    [Fact]
    public void AnImageButtonSendsThePlaceOfTheClick()
    {
        var page = new Page("<form id=x action=/a><input type=image id=b></form>");
        var click = new MouseEvent("click")
        {
            OffsetX = 3.7,
            OffsetY = 4,
        };
        page.FindElement("b").DispatchEvent(click);
        Assert.Equal(["submit https://example.com/a?x=3&y=4"], page.Host.Requests);
    }

    private static string GetText(FormData data)
    {
        return string.Join(' ', data.Select(entry => $"{entry.Name}={entry.Value}"));
    }

    private static string GetBody(Page page)
    {
        return Encoding.UTF8.GetString(page.Host.Submission!.Body.Span);
    }
}
