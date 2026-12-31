using System;
using HyperText.Css.Selectors;
using HyperText.Dom.Elements;
using HyperText.Parsing;
using HyperText.Style.Environment;
using HyperText.Style.Selectors;
using HyperText.Style.Values;
using Xunit;

namespace HyperText.Style.Tests;

public sealed class StyleUpdateTests
{
    [Fact]
    public void SecondUpdateHasNothingToDo()
    {
        using var document = new StyledDocument("<p id=t>x");

        Assert.Equal(StyleChange.None, document.Update());
    }

    [Theory]
    [InlineData("color:blue", "Paint")]
    [InlineData("background-color:blue", "Paint")]
    [InlineData("width:5px", "Layout")]
    [InlineData("font-size:20px", "Layout")]
    [InlineData("cursor:pointer", "Invisible")]
    [InlineData("scroll-margin-top:3px", "Invisible")]
    [InlineData("--name:value", "Invisible")]
    [InlineData("cursor:auto", "None")]
    [InlineData("opacity:0.5", "Paint")]
    [InlineData("transform:scale(2)", "Layout")]
    [InlineData("filter:blur(1px)", "Layout")]
    public void ReportsEffectOfChange(string style, string expected)
    {
        using var document = new StyledDocument("<p id=t>x");

        document.Find("t").SetAttribute("style", style);

        Assert.Equal(Enum.Parse<StyleChange>(expected), document.Update());
    }

    // The fixed boxes in the element already belong to it.
    [Fact]
    public void OtherTransformOnlyNeedsDrawing()
    {
        using var document = new StyledDocument("<p id=t style='transform:scale(2)'>x");

        document.Find("t").SetAttribute("style", "rotate:10deg");

        Assert.Equal(StyleChange.Paint, document.Update());
    }

    [Fact]
    public void ClassChangesDescendants()
    {
        using var document = new StyledDocument("<style>.a p{color:red}</style><div id=d><p id=t>x</div>");

        document.Find("d").SetAttribute("class", "a");

        Assert.Equal("rgb(255, 0, 0)", document.GetValue("t", "color"));
    }

    [Fact]
    public void ClassChangesLaterSiblings()
    {
        using var document = new StyledDocument("<style>.a ~ p{color:red}</style><b id=d></b><p id=t>x");

        document.Find("d").SetAttribute("class", "a");

        Assert.Equal("rgb(255, 0, 0)", document.GetValue("t", "color"));
    }

    [Fact]
    public void DescendantChangesAncestor()
    {
        using var document = new StyledDocument("<style>div:has(.a){color:red}</style><div id=t><p id=d>x</div>");

        document.Find("d").SetAttribute("class", "a");

        Assert.Equal("rgb(255, 0, 0)", document.GetValue("t", "color"));
    }

    [Fact]
    public void InsertedElementChangesPositions()
    {
        using var document = new StyledDocument("<style>p:nth-child(2){color:red}</style><div id=d><p id=t>x</div>");
        var first = document.Document.CreateElement("p");

        document.Find("d").InsertBefore(first, document.Find("t"));

        Assert.Equal("rgb(255, 0, 0)", document.GetValue("t", "color"));
    }

    [Fact]
    public void RemovedElementChangesPositions()
    {
        using var document = new StyledDocument("<style>p:first-child{color:red}</style><div><p id=d>x<p id=t>x</div>");

        document.Find("d").Remove();

        Assert.Equal("rgb(255, 0, 0)", document.GetValue("t", "color"));
    }

    [Fact]
    public void TextChangesEmptyElement()
    {
        using var document = new StyledDocument("<style>p:empty{color:red}</style><p id=t></p>");
        Assert.Equal("rgb(255, 0, 0)", document.GetValue("t", "color"));

        document.Find("t").Append("x");

        Assert.Equal("rgb(0, 0, 0)", document.GetValue("t", "color"));
    }

    [Fact]
    public void InsertedContentHasStyle()
    {
        using var document = new StyledDocument("<style>div b{color:red}</style><div id=d></div>");

        document.Find("d").InnerHtml = "<i><b id=t>x</b></i>";

        Assert.Equal(StyleChange.Layout, document.Update());
        Assert.Equal("rgb(255, 0, 0)", document.GetValue("t", "color"));
    }

    [Fact]
    public void TextOfStyleSheetChangesEverything()
    {
        using var document = new StyledDocument("<style id=s>p{color:red}</style><p id=t>x");

        document.Find("s").TextContent = "p{color:blue}";

        Assert.Equal("rgb(0, 0, 255)", document.GetValue("t", "color"));
    }

    [Fact]
    public void RemovedStyleSheetHasNoEffect()
    {
        using var document = new StyledDocument("<style id=s>p{color:red}</style><p id=t>x");

        document.Find("s").Remove();

        Assert.Equal("rgb(0, 0, 0)", document.GetValue("t", "color"));
    }

    [Fact]
    public void ElementThatAppearsHasStyle()
    {
        using var document = new StyledDocument("<style>.a{color:red}</style><div id=d style='display:none'><p id=t class=a>x</div>");
        Assert.Equal("rgb(255, 0, 0)", document.GetValue("t", "color"));

        document.Find("t").RemoveAttribute("class");
        document.Find("d").RemoveAttribute("style");

        Assert.Equal(StyleChange.Layout, document.Update());
        Assert.Equal("rgb(0, 0, 0)", document.GetValue("t", "color"));
    }

    [Fact]
    public void ElementThatMovesOutOfSightHasNewStyle()
    {
        using var document = new StyledDocument("<style>div p{color:red}</style><section id=s hidden></section><div><p id=t><b id=u>x</b></div>");
        Assert.Equal("rgb(255, 0, 0)", document.GetValue("u", "color"));

        document.Find("s").Append(document.Find("t"));

        Assert.Equal("rgb(0, 0, 0)", document.GetValue("u", "color"));
    }

    [Fact]
    public void TextChangesAutomaticDirection()
    {
        using var document = new StyledDocument("<div id=t dir=auto><b id=d>x</b></div>");
        Assert.Equal("ltr", document.GetValue("t", "direction"));

        document.Find("d").TextContent = "\u05D0";

        Assert.Equal("rtl", document.GetValue("t", "direction"));
    }

    [Fact]
    public void ColorOfBodyChangesLinks()
    {
        using var document = new StyledDocument("<body link=red><a id=t href=x>x</a>");
        Assert.Equal("rgb(255, 0, 0)", document.GetValue("t", "color"));

        document.Document.Body!.SetAttribute("link", "lime");

        Assert.Equal("rgb(0, 255, 0)", document.GetValue("t", "color"));
    }

    [Fact]
    public void PointerChangesOnlyItsPath()
    {
        using var document = new StyledDocument("<style>div:hover{color:red}p:active{width:3px}</style><div id=a><p id=t>x</div><div id=b>x</div>");

        document.Engine.ChangePointerTargets(document.CreateTarget("t"), document.CreateTarget("t"));

        Assert.Equal(StyleChange.Layout, document.Update());
        Assert.Equal("rgb(255, 0, 0)", document.GetValue("a", "color"));
        Assert.Equal("rgb(0, 0, 0)", document.GetValue("b", "color"));
        Assert.Equal("3px", document.GetValue("t", "width"));

        document.Engine.ChangePointerTargets(document.CreateTarget("b"), null);

        Assert.Equal("rgb(0, 0, 0)", document.GetValue("a", "color"));
        Assert.Equal("rgb(255, 0, 0)", document.GetValue("b", "color"));
        Assert.Equal("auto", document.GetValue("t", "width"));
    }

    // If the document lacks rules for this state, moving the mouse must not cost anything.
    [Fact]
    public void PointerWithoutRulesChangesNothing()
    {
        using var document = new StyledDocument("<p id=t>x");

        document.Engine.ChangePointerTargets(document.CreateTarget("t"), null);

        Assert.Equal(StyleChange.None, document.Update());
    }

    // The part of a field under the mouse has a state of its own, and the parts around it have the
    // same state.
    [Fact]
    public void PointerChangesPartOfField()
    {
        const string Thumb = "-webkit-slider-thumb";
        const string Track = "-webkit-slider-runnable-track";
        const string Rules = "<style>input{color:black}::-webkit-slider-thumb:hover{color:red}::-webkit-slider-runnable-track:hover{width:3px}"
            + "::-webkit-slider-thumb:not(:hover):active{color:blue}::-webkit-slider-thumb:focus{color:lime}</style>";
        using var document = new StyledDocument($"{Rules}<input id=t type=range><input id=o type=range>");
        document.Document.HasFocus = true;
        ((HtmlElement)document.Find("t")).Focus();

        document.Engine.ChangePointerTargets(document.CreateTarget("t"), null);
        Assert.Equal("rgb(0, 0, 0)", document.FindPartValue("t", Thumb, "color"));

        document.Engine.ChangePointerTargets(document.CreateTarget("t", Track), null);
        Assert.Equal("rgb(0, 0, 0)", document.FindPartValue("t", Thumb, "color"));
        Assert.Equal("3px", document.FindPartValue("t", Track, "width"));

        document.Engine.ChangePointerTargets(document.CreateTarget("t", Thumb, Track), null);
        Assert.Equal("rgb(255, 0, 0)", document.FindPartValue("t", Thumb, "color"));
        Assert.Equal("3px", document.FindPartValue("t", Track, "width"));
        Assert.Equal("rgb(0, 0, 0)", document.FindPartValue("o", Thumb, "color"));

        document.Engine.ChangePointerTargets(null, document.CreateTarget("t", Thumb, Track));
        Assert.Equal("rgb(0, 0, 255)", document.FindPartValue("t", Thumb, "color"));
    }

    // Old documents use another name for this button.
    [Theory]
    [InlineData("::file-selector-button")]
    [InlineData("::-webkit-file-upload-button")]
    public void PointerChangesFileButton(string part)
    {
        using var document = new StyledDocument($"<style>{part}:hover{{color:red}}</style><input id=t type=file>");

        document.Engine.ChangePointerTargets(document.CreateTarget("t", FieldPartNames.FileButton), null);

        Assert.Equal("rgb(255, 0, 0)", document.FindPartValue("t", CssPseudoElement.FileSelectorButton, "color"));
    }

    // If the mouse points at a label, its field has the same state.
    [Fact]
    public void PointerAtLabelChangesField()
    {
        using var document = new StyledDocument(
            "<style>input:hover{color:red}input:active{width:3px}p:hover{color:blue}</style><label id=l for=t>x</label><p id=p><input id=t>");

        document.Engine.ChangePointerTargets(document.CreateTarget("l"), document.CreateTarget("l"));

        Assert.Equal("rgb(255, 0, 0)", document.GetValue("t", "color"));
        Assert.Equal("3px", document.GetValue("t", "width"));
        Assert.Equal("rgb(0, 0, 0)", document.GetValue("p", "color"));

        document.Engine.ChangePointerTargets(null, null);

        Assert.Equal("rgb(0, 0, 0)", document.GetValue("t", "color"));
    }

    // If the document switches the theme off, the bar has gradients. The document can always define
    // other colors.
    [Theory]
    [InlineData("", "none", "20px")]
    [InlineData("appearance: none", "linear-gradient", "0px")]
    [InlineData("border: 1px solid", "linear-gradient", "0px")]
    [InlineData("--x: 1", "url", "20px", "::-webkit-meter-bar{background:url(x)}")]
    public void ThemeDecidesAboutMeter(string style, string expectedImage, string expectedRadius, string rules = "")
    {
        const string Bar = "-webkit-meter-bar";
        using var document = new StyledDocument($"<style>{rules}</style><meter id=t style='{style}' value=1></meter>");
        Assert.StartsWith(expectedImage, document.FindPartValue("t", Bar, "background-image"), StringComparison.Ordinal);
        Assert.Equal(expectedRadius, document.FindPartValue("t", Bar, "border-top-left-radius"));
    }

    [Fact]
    public void FocusChangesStyle()
    {
        using var document = new StyledDocument("<style>input:focus{color:red}</style><input id=t>");
        document.Document.HasFocus = true;

        ((HtmlElement)document.Find("t")).Focus();

        Assert.Equal("rgb(255, 0, 0)", document.GetValue("t", "color"));
    }

    [Fact]
    public void StateOfFieldChangesStyle()
    {
        using var document = new StyledDocument("<style>input:checked + p{color:red}</style><input id=c type=checkbox><p id=t>x");

        ((InputElement)document.Find("c")).IsChecked = true;

        Assert.Equal("rgb(255, 0, 0)", document.GetValue("t", "color"));
    }

    [Fact]
    public void WindowChangesConditionsAndUnits()
    {
        using var document = new StyledDocument("<style>@media (max-width:500px){p{color:red}}</style><p id=t style='width:50vw'>x");
        Assert.Equal("400px", document.GetValue("t", "width"));

        document.Engine.ChangeEnvironment(new StyleEnvironment(new MediaEnvironment(400, 600)));

        Assert.Equal("200px", document.GetValue("t", "width"));
        Assert.Equal("rgb(255, 0, 0)", document.GetValue("t", "color"));
    }

    [Fact]
    public void WindowDoesNotChangeOtherStyles()
    {
        using var document = new StyledDocument("<style>@media (max-width:500px){p{color:red}}</style><p id=t>x");

        document.Engine.ChangeEnvironment(new StyleEnvironment(new MediaEnvironment(700, 600)));

        Assert.Equal(StyleChange.None, document.Update());
    }

    // A finished layout belongs to the object, so it is only useful if the object stays.
    [Fact]
    public void EqualStyleKeepsItsObject()
    {
        using var document = new StyledDocument("<style>.a{color:red;--name:x}</style><p id=t class=a>x<b id=c>y");
        var style = document.Engine.GetStyle(document.Find("t"));
        var childStyle = document.Engine.GetStyle(document.Find("c"));

        document.Find("t").SetAttribute("class", "a b");

        Assert.Equal(StyleChange.None, document.Update());
        Assert.Same(style, document.Engine.GetStyle(document.Find("t")));
        Assert.Same(childStyle, document.Engine.GetStyle(document.Find("c")));
    }

    [Theory]
    [InlineData("cursor:pointer", "cursor", "pointer")]
    [InlineData("scroll-margin-top:3px", "scroll-margin-top", "3px")]
    [InlineData("resize:both", "resize", "both")]
    [InlineData("--name:4px;padding-left:var(--name)", "padding-left", "4px")]
    public void InvisibleChangeReplacesStyle(string style, string property, string expected)
    {
        using var document = new StyledDocument("<p id=t>x");

        document.Find("t").SetAttribute("style", style);

        Assert.Equal(expected, document.GetValue("t", property));
    }

    [Fact]
    public void ChildUsesNewCustomProperty()
    {
        using var document = new StyledDocument("<style>b{width:var(--name)}</style><p id=t style='--name:1px'>x<b id=c>y");

        document.Find("t").SetAttribute("style", "--name:2px");

        Assert.Equal("2px", document.GetValue("c", "width"));
    }

    [Fact]
    public void ChangeEndsFinishedLayoutOfAncestors()
    {
        using var document = new StyledDocument("<div id=o><p id=t>x</p><p id=n>y</p></div>");
        var outer = document.Engine.GetStyle(document.Find("o"));
        var neighbor = document.Engine.GetStyle(document.Find("n"));
        outer.LayoutData = new TestLayoutData();
        neighbor.LayoutData = new TestLayoutData();

        document.Find("t").TextContent = "z";

        Assert.True(outer.LayoutData.IsOutdated);
        Assert.False(neighbor.LayoutData.IsOutdated);
    }

    [Fact]
    public void SizeOfUserChangesText()
    {
        using var document = new StyledDocument("<p id=t style='width:2em'>x");

        document.Engine.ChangeEnvironment(new StyleEnvironment(fontSize: 20));

        Assert.Equal("20px", document.GetValue("t", "font-size"));
        Assert.Equal("40px", document.GetValue("t", "width"));
    }

    private sealed class TestLayoutData : ElementLayoutData
    {
    }
}
