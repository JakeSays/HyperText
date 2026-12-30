using System;
using HyperText.Dom.Elements;
using Xunit;

namespace HyperText.Dom.Tests;

// The properties of elements whose value depends on several attributes.
public sealed class HtmlElementTests
{
    [Theory]
    [InlineData("<p id=x>", true)]
    [InlineData("<div translate=no><p id=x></div>", false)]
    [InlineData("<div translate=no><p id=x translate></div>", true)]
    [InlineData("<div translate=NO><p id=x translate=unknown></div>", false)]
    public void TheClosestAttributeDecidesAboutTranslation(string markup, bool expected)
    {
        Assert.Equal(expected, new Page(markup).FindElement<HtmlElement>().IsTranslated);
    }

    [Theory]
    [InlineData("<p id=x>", true)]
    [InlineData("<div spellcheck=false><p id=x></div>", false)]
    [InlineData("<div spellcheck=false><p id=x spellcheck></div>", true)]
    public void TheClosestAttributeDecidesAboutSpelling(string markup, bool expected)
    {
        Assert.Equal(expected, new Page(markup).FindElement<HtmlElement>().IsSpellChecked);
    }

    [Theory]
    [InlineData("<div writingsuggestions=false><p id=x></div>", false)]
    [InlineData("<div writingsuggestions=false><p id=x writingsuggestions=unknown></div>", true)]
    public void TheClosestAttributeDecidesAboutSuggestions(string markup, bool expected)
    {
        Assert.Equal(expected, new Page(markup).FindElement<HtmlElement>().AllowsWritingSuggestions);
    }

    [Theory]
    [InlineData("<p id=x>", false)]
    [InlineData("<img id=x>", true)]
    [InlineData("<a id=x>", false)]
    [InlineData("<a id=x href=a>", true)]
    [InlineData("<a id=x href=a draggable=false>", false)]
    [InlineData("<p id=x draggable=true>", true)]
    public void ImagesAndLinksCanBeDragged(string markup, bool expected)
    {
        Assert.Equal(expected, new Page(markup).FindElement<HtmlElement>().IsDraggable);
    }

    [Theory]
    [InlineData("<p id=x>", EditingMode.Inherit, false)]
    [InlineData("<div contenteditable><p id=x></div>", EditingMode.Inherit, true)]
    [InlineData("<div contenteditable><p id=x contenteditable=false></div>", EditingMode.ReadOnly, false)]
    [InlineData("<div contenteditable=false><p id=x contenteditable=plaintext-only></div>", EditingMode.PlainText, true)]
    [InlineData("<p id=x contenteditable=TRUE>", EditingMode.Editable, true)]
    [InlineData("<p id=x contenteditable=unknown>", EditingMode.Inherit, false)]
    public void TheClosestAttributeDecidesAboutEditing(string markup, EditingMode expected, bool isEditable)
    {
        var page = new Page(markup);
        var element = page.FindElement<HtmlElement>();
        Assert.Equal(expected, element.ContentEditable);
        Assert.Equal(isEditable, element.IsContentEditable);
        page.Document.IsDesignMode = true;
        Assert.Equal(isEditable || expected is EditingMode.Inherit, element.IsContentEditable);
    }

    [Fact]
    public void ANewValueBecomesAnAttribute()
    {
        var element = new Page("<p id=x>").FindElement<HtmlElement>();
        element.ContentEditable = EditingMode.PlainText;
        Assert.Equal("plaintext-only", element.GetAttribute("contenteditable"));
        element.ContentEditable = EditingMode.Inherit;
        Assert.False(element.HasAttribute("contenteditable"));
        element.Hidden = HiddenState.UntilFound;
        Assert.Equal("until-found", element.GetAttribute("hidden"));
        Assert.Equal(HiddenState.UntilFound, element.Hidden);
        element.SetAttribute("hidden", "x");
        Assert.Equal(HiddenState.Hidden, element.Hidden);
        element.Hidden = HiddenState.Visible;
        Assert.False(element.HasAttribute("hidden"));
        element.IsTranslated = false;
        Assert.Equal("no", element.GetAttribute("translate"));
        element.IsDraggable = false;
        Assert.Equal("false", element.GetAttribute("draggable"));
        Assert.Throws<ArgumentOutOfRangeException>(() => element.Hidden = (HiddenState)17);
    }

    [Theory]
    [InlineData("<p id=x>", "")]
    [InlineData("<p id=x autocapitalize=off>", "none")]
    [InlineData("<p id=x autocapitalize=on>", "sentences")]
    [InlineData("<p id=x autocapitalize=unknown>", "sentences")]
    [InlineData("<form autocapitalize=words><input id=x></form>", "words")]
    [InlineData("<form autocapitalize=words><input id=x autocapitalize=characters></form>", "characters")]
    [InlineData("<form autocapitalize=words><p id=x></form>", "")]
    public void AFormCanDecideAboutUpperCase(string markup, string expected)
    {
        Assert.Equal(expected, new Page(markup).FindElement<HtmlElement>().Capitalization);
    }

    [Theory]
    [InlineData("<input id=x>", true)]
    [InlineData("<input id=x type=email autocorrect=on>", false)]
    [InlineData("<form autocorrect=off><input id=x></form>", false)]
    [InlineData("<form autocorrect=off><input id=x autocorrect></form>", true)]
    public void AFormCanDecideAboutCorrections(string markup, bool expected)
    {
        Assert.Equal(expected, new Page(markup).FindElement<HtmlElement>().IsAutocorrected);
    }

    [Theory]
    [InlineData("<meter id=x>", 0, 1, 0, 0, 1, 0.5)]
    [InlineData("<meter id=x min=10 max=5 value=7>", 10, 10, 10, 10, 10, 10)]
    [InlineData("<meter id=x min=0 max=10 value=11 low=2 high=1 optimum=-1>", 0, 10, 10, 2, 2, 0)]
    [InlineData("<meter id=x min=a max=.5 value=2e-1 low=.1 high=.4 optimum=.3>", 0, 0.5, 0.2, 0.1, 0.4, 0.3)]
    public void TheValuesOfAMeterStayInOrder(string markup, double minimum, double maximum, double value, double low, double high, double optimum)
    {
        var meter = new Page(markup).FindElement<MeterElement>();
        Assert.Equal(minimum, meter.Minimum);
        Assert.Equal(maximum, meter.Maximum);
        Assert.Equal(value, meter.Value);
        Assert.Equal(low, meter.Low);
        Assert.Equal(high, meter.High);
        Assert.Equal(optimum, meter.Optimum);
    }

    [Theory]
    [InlineData("<progress id=x>", 0, -1)]
    [InlineData("<progress id=x value=5 max=10>", 5, 0.5)]
    [InlineData("<progress id=x value=20 max=10>", 10, 1)]
    [InlineData("<progress id=x value=-1>", 0, 0)]
    public void AProgressBarHasAPosition(string markup, double value, double position)
    {
        var progress = new Page(markup).FindElement<ProgressElement>();
        Assert.Equal(value, progress.Value);
        Assert.Equal(position, progress.Position);
    }

    [Fact]
    public void AScriptOfTheParserIsNotAsynchronous()
    {
        var page = new Page("<script id=x>a<!--b--></script>");
        var parsed = page.FindElement<ScriptElement>();
        Assert.False(parsed.IsAsynchronous);
        Assert.Equal("a<!--b-->", parsed.Text);
        var created = (ScriptElement)page.Document.CreateElement(HtmlTag.Script);
        Assert.True(created.IsAsynchronous);
        created.IsAsynchronous = false;
        Assert.False(created.IsAsynchronous);
        created.SetAttribute("async", "");
        Assert.True(created.IsAsynchronous);
        created.AppendChild(page.Document.CreateElement(HtmlTag.B)).TextContent = "c";
        Assert.Equal("", created.Text);
        created.Text = "d";
        Assert.Equal("d", created.TextContent);
    }

    [Fact]
    public void ATextAreaKeepsItsTextAndItsValueApart()
    {
        var area = new Page("<textarea id=x>\na\r\nb</textarea>").FindElement<TextAreaElement>();
        Assert.Equal("a\nb", area.Value);
        Assert.Equal(3, area.TextLength);
        area.DefaultValue = "c";
        Assert.Equal("c", area.Value);
        area.Value = "d\r\ne\rf";
        Assert.Equal("d\ne\nf", area.Value);
        area.DefaultValue = "g";
        Assert.Equal("d\ne\nf", area.Value);
        Assert.Equal("d\ne\nf", ((TextAreaElement)area.Clone(true)).Value);
        area.Reset();
        Assert.Equal("g", area.Value);
    }

    [Fact]
    public void AnOutputRemembersItsDefault()
    {
        var output = new Page("<output id=x>a</output>").FindElement<OutputElement>();
        output.DefaultValue = "b";
        Assert.Equal("b", output.Value);
        output.Value = "c";
        output.DefaultValue = "d";
        Assert.Equal("c", output.TextContent);
        output.Reset();
        Assert.Equal("d", output.Value);
        output.DefaultValue = "e";
        Assert.Equal("e", output.Value);
    }

    [Fact]
    public void ALegendKnowsTheFormOfItsGroup()
    {
        var page = new Page("<form id=f><fieldset><legend id=x></legend></fieldset><legend id=y></legend></form>");
        Assert.Same(page.FindElement("f"), page.FindElement<LegendElement>().Form);
        Assert.Null(page.FindElement<LegendElement>("y").Form);
    }

    [Fact]
    public void ANonceDoesNotFollowTheMarkup()
    {
        var page = new Page("<script id=x nonce=a></script>");
        var script = page.FindElement();
        Assert.Equal("a", script.Nonce);
        script.Nonce = "b";
        Assert.Equal("a", script.GetAttribute("nonce"));
        Assert.Equal("b", ((Element)script.Clone(false)).Nonce);
        script.SetAttribute("nonce", "c");
        Assert.Equal("c", script.Nonce);
    }

    [Fact]
    public void TheDocumentHasATitle()
    {
        var document = new Page("<title> a\n b </title>").Document;
        Assert.Equal("a b", document.Title);
        document.Title = "c";
        Assert.Equal("c", document.Head!.TextContent + document.Body!.TextContent);
        document.Body.ReplaceChildren();
        document.Head.ReplaceChildren();
        document.Title = "d";
        Assert.Equal("d", document.Head.TextContent);
        document.Head.Remove();
        document.Title = "e";
        Assert.Equal("", document.Title);
        Assert.Equal("", new Document().Title);
    }

    [Fact]
    public void TheDocumentShowsAttributesOfItsBody()
    {
        var document = new Page("").Document;
        document.BackgroundColor = "red";
        document.TextColor = "blue";
        document.TextDirection = "RTL";
        Assert.Equal("red", document.Body!.GetAttribute("bgcolor"));
        Assert.Equal("blue", document.TextColor);
        Assert.Equal("", document.LinkColor);
        Assert.Equal("rtl", document.TextDirection);
        document.Body.Remove();
        document.LinkColor = "a";
        Assert.Equal("", document.BackgroundColor);
    }
}
