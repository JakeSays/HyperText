using System;
using HyperText.Css.Selectors;
using Xunit;

namespace HyperText.Style.Tests;

// The styles of elements in a form that does not need the style sheets of the document
public sealed class StyleInlinerTests
{
    [Theory]
    // If rules do not apply to an element, its text stays, even if we do not understand all of it.
    [InlineData("<p id=t>", null)]
    [InlineData("<p id=t style='COLOR:red;mso-a:b'>", "COLOR:red;mso-a:b")]
    [InlineData("<style>a{color:red}</style><p id=t style='color:red;;x'>", "color:red;;x")]
    // Rules become declarations.
    [InlineData("<style>p{color:red;margin:1px 2px}</style><p id=t>", "margin: 1px 2px; color: red")]
    [InlineData("<style>p{color:red;top:1px}</style><p id=t style='color:blue;left:2px'>", "color: blue; left: 2px; top: 1px")]
    [InlineData("<style>p{color:red!important}</style><p id=t style='color:blue'>", "color: red")]
    [InlineData("<style>p{color:red}@media print{p{color:blue}}p:hover{color:lime}</style><p id=t>", "color: red")]
    // What an element inherits belongs to the element around it.
    [InlineData("<style>div{color:red}</style><div><p id=t>", null)]
    // Attributes stay attributes.
    [InlineData("<table><tr><td id=t bgcolor=red width=50>", null)]
    // Variables only exist in this document.
    [InlineData("<style>:root{--a:5px}p{width:var(--a);height:calc(var(--a) * 2)}</style><p id=t>", "height: 10px; width: 5px")]
    [InlineData("<style>:root{--a:5px}</style><p id=t style='width:var(--a)'>", "width: 5px")]
    [InlineData("<style>:root{--a:5px}</style><p id=t style='width:var(--b);height:1px'>", "height: 1px")]
    // Not all programs understand calculations, so only those that need the layout or the font
    // remain.
    [InlineData("<p id=t style='width:calc(1in + 4px);height:calc(1em + 2px);margin-left:calc(5% + 1px)'>", "height: calc(1em + 2px); margin-left: calc(5% + 1px); width: 100px")]
    // Units that relate to the document or to the window
    [InlineData("<style>html{font-size:20px}p{width:2rem}</style><p id=t>", "width: 40px")]
    [InlineData("<style>html{font-size:20px}p{font-size:2rem;width:2em}</style><p id=t>", "font-size: 40px; width: 2em")]
    // URIs are complete, except those of this document.
    [InlineData("<style>p{background-image:url(a.png)}</style><p id=t>", "background-image: url(\"https://example.com/a.png\")")]
    [InlineData("<p id=t style='background-image:url(a.png)'>", "background-image: url(\"https://example.com/a.png\")")]
    [InlineData("<p id=t style='background-image:url(https://a.example/a.png)'>", "background-image:url(https://a.example/a.png)")]
    [InlineData("<p id=t style='clip-path:url(#a)'>", "clip-path:url(#a)")]
    // Some old properties for backgrounds and masks have other words for the boxes.
    [InlineData("<style>p{-webkit-background-clip:padding;-webkit-background-origin:content}</style><p id=t>", "background-origin: content-box")]
    [InlineData("<style>p{-webkit-mask-clip:padding;-webkit-mask-origin:border}</style><p id=t>", "mask-clip: padding-box; mask-origin: border-box")]
    public void TextNeedsNoStyleSheet(string markup, string? expected)
    {
        using var document = new StyledDocument(markup);
        Assert.Equal(expected, new StyleInliner(document.Engine).FindStyleText(document.Find("t")));
    }

    // The word "menu" stands for a font that other computers do not have.
    [Fact]
    public void FontOfSystemHasNoWord()
    {
        using var document = new StyledDocument("<style>p{font:menu}</style><p id=t>");
        var text = new StyleInliner(document.Engine).FindStyleText(document.Find("t"))!;
        Assert.DoesNotContain("menu", text, StringComparison.Ordinal);
        Assert.Contains("px", text, StringComparison.Ordinal);
    }

    // The copy looks like the original, so its computed values are equal.
    [Theory]
    [InlineData("p{font:italic 700 20px/1.5 Arial;letter-spacing:.1em}", "font-style,font-weight,font-size,line-height,font-family,letter-spacing")]
    [InlineData("p{background:url(a.png) 1px 2px/50% no-repeat,red;border:1em solid}", "background-image,background-size,background-color,border-top-width")]
    [InlineData("p{mask:linear-gradient(red,blue) content-box;clip-path:circle(1em)}", "mask-image,mask-clip,mask-origin,clip-path")]
    [InlineData("p{display:grid;grid:auto/1fr 2em;gap:1vw}", "display,grid-template-columns,column-gap,row-gap")]
    [InlineData("p{all:unset;color:red}", "display,color,margin-top")]
    public void CopyHasSameValues(string rule, string properties)
    {
        using var original = new StyledDocument($"<style>{rule}</style><p id=t>");
        var text = new StyleInliner(original.Engine).FindStyleText(original.Find("t"))!;
        using var copy = new StyledDocument("<p id=t>");
        copy.Find("t").SetAttribute("style", text);
        copy.Update();
        foreach (var property in properties.Split(','))
        {
            Assert.Equal($"{property}: {original.GetValue("t", property)}", $"{property}: {copy.GetValue("t", property)}");
        }
    }

    [Fact]
    public void PartsHaveDeclarations()
    {
        using var document = new StyledDocument("<style>:root{--a:red}p::before{content:'a';color:var(--a)}</style><p id=t>");
        var inliner = new StyleInliner(document.Engine);
        Assert.Equal("color: red; content: \"a\"", StyleInliner.Write(inliner.FindDeclarations(document.Find("t"), CssPseudoElement.Before)));
        Assert.Empty(inliner.FindDeclarations(document.Find("t"), CssPseudoElement.After));
    }

    // Another kind of element does not understand the attributes.
    [Fact]
    public void AttributesCanBecomeDeclarations()
    {
        using var document = new StyledDocument("<table><tr><td id=t bgcolor=red width=50 style='color:blue'>");
        var inliner = new StyleInliner(document.Engine);
        var text = StyleInliner.Write(inliner.FindDeclarations(document.Find("t"), true))!;
        Assert.Equal("padding: 1px; background-color: #ff0000; color: blue; width: 50px", text);
    }
}
