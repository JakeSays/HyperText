using System.Linq;
using System.Threading;
using HyperText.Dom;
using HyperText.Dom.Elements;
using Xunit;

namespace HyperText.Parsing.Tests;

public sealed class FormOwnerTests
{
    // Each result is the ID of the form that the element with the ID "x" belongs to.
    [Theory]
    [InlineData("<form id=f><input id=x></form>", "f")]
    [InlineData("<form id=f></form><input id=x>", null)]
    [InlineData("<table><form id=f><tr><td><input id=x></table>", "f")]
    [InlineData("<table><form id=f></form><tr><td><input id=x></table>", null)]
    [InlineData("<table><form id=f><tr><td><img id=x></table>", "f")]
    [InlineData("<table><form id=f><tr><td><p id=x></table>", null)]
    [InlineData("<div><form id=f></div><select id=x></select>", "f")]
    [InlineData("<form id=f></form><input id=x form=f>", "f")]
    [InlineData("<form id=g></form><form id=f><input id=x form=g></form>", "g")]
    [InlineData("<form id=f><input id=x form=g></form>", null)]
    [InlineData("<div id=g></div><form id=f><input id=x form=g></form>", null)]
    [InlineData("<form id=g></form><form id=f><img id=x form=g></form>", "f")]
    [InlineData("<table><form id=f><tr><td><b><p><input id=x></b></table>", null)]
    [InlineData("<table><form id=f><tr><td><b><p></b><input id=x></table>", "f")]
    [InlineData("<b><p><table><form id=f><tr><td><input id=x></table></b>", "f")]
    public void AFieldBelongsToAForm(string markup, string? expected)
    {
        var document = Parse(markup);
        Assert.Equal(expected, FindForm(document.FindElementById("x")!)?.Attributes.Id);
    }

    // A label for a custom element can mean a field inside of it, and so can the "form" attribute
    // mean a form inside.
    [Fact]
    public void AReferenceTargetLeadsIntoAShadowTree()
    {
        var document = Parse("<my-form id=f><template shadowrootmode=open shadowrootreferencetarget=inner><form id=inner></form></template></my-form><input id=x form=f>");
        Assert.Equal("inner", FindForm(document.FindElementById("x")!)?.Attributes.Id);
    }

    [Theory]
    [InlineData("<form><template><input></template></form>")]
    [InlineData("<form><div><template shadowrootmode=open><input></template></div></form>")]
    public void AFormDoesNotContainOtherTrees(string markup)
    {
        var body = Parse(markup).Body!;
        var template = body.FirstChild!.FirstChild;
        var tree = template is TemplateElement { Contents: var contents }
            ? contents
            : ((Element)template!).ShadowRoot!;
        Assert.Null(FindForm(tree.FirstChild!));
    }

    [Fact]
    public void AFragmentHasOnlyFormsAmongTheAncestors()
    {
        var parser = new HtmlParser(new HtmlParserOptions());
        var context = new Document().CreateElement(HtmlTag.Div);
        var fragment = parser.ParseFragment("<table><form><tr><td><input></table>", context, CancellationToken.None).Fragment;
        var field = TreeSearch.FindAll(fragment, HtmlTag.Input).Single();
        Assert.Null(FindForm(field));
    }

    private static FormElement? FindForm(Node node)
    {
        return node switch
        {
            FormFieldElement field => field.Form,
            ImageElement image => image.Form,
            _ => null,
        };
    }

    private static Document Parse(string markup)
    {
        var parser = new HtmlParser(new HtmlParserOptions());
        var document = parser.ParseDocument($"<!DOCTYPE html>{markup}", CancellationToken.None).Document;
        TreeCheck.Run(document);
        return document;
    }
}
