using System;
using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using HyperText.Dom;
using HyperText.Dom.Elements;
using Xunit;

namespace HyperText.Parsing.Tests;

// Most of the rows come from the Web Platform Tests for sanitizer configurations.
public sealed class HtmlSanitizerTests
{
    private const string Markup = "<div data-a=1 title=2>a<!-- b --><?c d?><a href='javascript:e'>f</a><script>g</script></div>";

    // Each configuration is the state before a change, and the expected one lists the parts to compare.
    [Theory]
    [InlineData("""{ "attributes": [] }""", "allowAttribute", "\"id\"", true, """{ "attributes": ["id"] }""")]
    [InlineData("""{ "attributes": ["id"] }""", "allowAttribute", "\"id\"", false, """{ "attributes": ["id"] }""")]
    [InlineData("""{ "attributes": [], "dataAttributes": true }""", "allowAttribute", "\"data-a\"", false, """{ "attributes": [] }""")]
    [InlineData("""{ "attributes": [], "dataAttributes": false }""", "allowAttribute", "\"data-a\"", true, """{ "attributes": ["data-a"] }""")]
    [InlineData("""{ "removeAttributes": ["title"] }""", "allowAttribute", "\"id\"", false, """{ "removeAttributes": ["title"] }""")]
    [InlineData("""{ "removeAttributes": ["title"] }""", "allowAttribute", "\"title\"", true, """{ "removeAttributes": [] }""")]
    [InlineData("""{ "attributes": [], "elements": [{ "name": "p", "attributes": ["id", "dir"] }] }""", "allowAttribute", "\"id\"", true, """{ "attributes": ["id"], "elements": [{ "name": "p", "attributes": ["dir"] }] }""")]
    [InlineData("""{ "attributes": ["id"] }""", "removeAttribute", "\"title\"", false, """{ "attributes": ["id"] }""")]
    [InlineData("""{ "attributes": ["id"] }""", "removeAttribute", "\"id\"", true, """{ "attributes": [] }""")]
    [InlineData("""{ "removeAttributes": ["id"] }""", "removeAttribute", "\"title\"", true, """{ "removeAttributes": ["id", "title"] }""")]
    [InlineData("""{ "removeAttributes": ["id"] }""", "removeAttribute", "\"id\"", false, """{ "removeAttributes": ["id"] }""")]
    [InlineData("""{ "attributes": ["id"], "elements": [{ "name": "p", "attributes": ["dir"], "removeAttributes": ["id"] }] }""", "removeAttribute", "\"dir\"", true, """{ "attributes": ["id"], "elements": [{ "name": "p", "attributes": [], "removeAttributes": ["id"] }] }""")]
    [InlineData("""{ "attributes": ["id"], "elements": [{ "name": "p", "attributes": ["dir"], "removeAttributes": ["id"] }] }""", "removeAttribute", "\"id\"", true, """{ "attributes": [], "elements": [{ "name": "p", "attributes": ["dir"], "removeAttributes": [] }] }""")]
    [InlineData("""{ "removeAttributes": ["id"], "elements": [{ "name": "p", "attributes": ["dir"] }] }""", "removeAttribute", "\"dir\"", true, """{ "removeAttributes": ["dir", "id"], "elements": [{ "name": "p", "attributes": [] }] }""")]
    [InlineData("""{ "elements": ["p"], "replaceWithChildrenElements": ["b"] }""", "removeElement", "\"span\"", false, """{ "elements": ["p"], "replaceWithChildrenElements": ["b"] }""")]
    [InlineData("""{ "elements": ["p"], "replaceWithChildrenElements": ["b"] }""", "removeElement", "\"b\"", true, """{ "elements": ["p"], "replaceWithChildrenElements": [] }""")]
    [InlineData("""{ "elements": ["p"] }""", "removeElement", "\"p\"", true, """{ "elements": [] }""")]
    [InlineData("""{ "removeElements": ["p"] }""", "removeElement", "\"p\"", false, """{ "removeElements": ["p"] }""")]
    [InlineData("""{ "removeElements": ["p"], "replaceWithChildrenElements": ["b"] }""", "removeElement", "\"b\"", true, """{ "removeElements": ["b", "p"], "replaceWithChildrenElements": [] }""")]
    [InlineData("""{ "elements": ["b"], "replaceWithChildrenElements": ["a"] }""", "replaceElementWithChildren", "\"a\"", false, """{ "elements": ["b"], "replaceWithChildrenElements": ["a"] }""")]
    [InlineData("""{ "elements": ["b"], "replaceWithChildrenElements": ["a"] }""", "replaceElementWithChildren", "\"b\"", true, """{ "elements": [], "replaceWithChildrenElements": ["a", "b"] }""")]
    [InlineData("""{ "removeElements": ["b"] }""", "replaceElementWithChildren", "\"b\"", true, """{ "removeElements": [], "replaceWithChildrenElements": ["b"] }""")]
    [InlineData("""{ "elements": ["html"] }""", "replaceElementWithChildren", "\"html\"", false, """{ "elements": ["html"], "replaceWithChildrenElements": [] }""")]
    [InlineData("""{ "removeElements": ["a"], "replaceWithChildrenElements": ["b"] }""", "allowElement", "\"b\"", true, """{ "removeElements": ["a"], "replaceWithChildrenElements": [] }""")]
    [InlineData("""{ "removeElements": ["a"] }""", "allowElement", """{ "name": "a", "attributes": ["dir"] }""", false, """{ "removeElements": ["a"] }""")]
    [InlineData("""{ "removeElements": ["a"] }""", "allowElement", """{ "name": "a", "removeAttributes": ["dir"] }""", false, """{ "removeElements": ["a"] }""")]
    [InlineData("""{ "removeElements": ["a"] }""", "allowElement", """{ "name": "a", "removeAttributes": [] }""", true, """{ "removeElements": [] }""")]
    [InlineData("""{ "elements": [], "attributes": ["id"] }""", "allowElement", """{ "name": "p", "attributes": ["id", "title"] }""", true, """{ "elements": [{ "name": "p", "attributes": ["title"] }] }""")]
    [InlineData("""{ "elements": [{ "name": "p", "attributes": ["title"] }], "attributes": ["id"] }""", "allowElement", """{ "name": "p", "attributes": ["id", "title"] }""", false, """{ "elements": [{ "name": "p", "attributes": ["title"] }] }""")]
    [InlineData("""{ "elements": [], "attributes": ["id"] }""", "allowElement", """{ "name": "p", "removeAttributes": ["id", "class"] }""", true, """{ "elements": [{ "name": "p", "removeAttributes": ["id"] }] }""")]
    [InlineData("""{ "elements": [], "attributes": [], "dataAttributes": true }""", "allowElement", """{ "name": "p", "attributes": ["id", "data-a"] }""", true, """{ "elements": [{ "name": "p", "attributes": ["id"] }] }""")]
    [InlineData("""{ "elements": [], "removeAttributes": ["id"] }""", "allowElement", """{ "name": "p", "attributes": ["id", "dir", "lang"], "removeAttributes": ["id", "lang"] }""", true, """{ "elements": [{ "name": "p", "attributes": ["dir"] }] }""")]
    [InlineData("""{ "elements": [{ "name": "p", "attributes": ["dir"] }] }""", "allowElement", "\"p\"", true, """{ "elements": [{ "name": "p", "removeAttributes": [] }] }""")]
    [InlineData("""{ "processingInstructions": ["a"] }""", "allowProcessingInstruction", "\"b\"", true, """{ "processingInstructions": ["a", "b"] }""")]
    [InlineData("""{ "processingInstructions": ["a"] }""", "removeProcessingInstruction", "\"b\"", false, """{ "processingInstructions": ["a"] }""")]
    [InlineData("""{ "processingInstructions": ["a"] }""", "removeProcessingInstruction", "\"a\"", true, """{ "processingInstructions": [] }""")]
    [InlineData("""{ "removeProcessingInstructions": ["a"] }""", "removeProcessingInstruction", "\"b\"", true, """{ "removeProcessingInstructions": ["a", "b"] }""")]
    [InlineData("""{ "removeProcessingInstructions": ["a"] }""", "allowProcessingInstruction", "\"a\"", true, """{ "removeProcessingInstructions": [] }""")]
    [InlineData("""{ "attributes": [], "dataAttributes": true }""", "setDataAttributes", "true", false, """{ "attributes": [], "dataAttributes": true }""")]
    [InlineData("""{ "attributes": [], "dataAttributes": true }""", "setDataAttributes", "false", true, """{ "attributes": [], "dataAttributes": false }""")]
    [InlineData("""{ "attributes": ["id", "data-a"], "dataAttributes": false }""", "setDataAttributes", "true", true, """{ "attributes": ["id"], "dataAttributes": true }""")]
    [InlineData("""{ "removeAttributes": [] }""", "setDataAttributes", "true", false, """{ "removeAttributes": [] }""")]
    [InlineData("""{ "comments": false }""", "setComments", "true", true, """{ "comments": true }""")]
    [InlineData("""{ "comments": true }""", "setComments", "true", false, """{ "comments": true }""")]
    [InlineData("""{ "javascriptURLs": true }""", "setJavascriptURLs", "false", true, """{ "javascriptURLs": false }""")]
    [InlineData("""{ "javascriptURLs": false }""", "setJavascriptURLs", "false", false, """{ "javascriptURLs": false }""")]
    public void AChangeLeadsToOtherRules(string configuration, string change, string argument, bool isChanged, string expected)
    {
        var sanitizer = Create(configuration, true)!;
        Assert.Equal(isChanged, Apply(sanitizer, change, argument));
        AssertRules(expected, sanitizer.GetConfiguration());

        // The rules after each change have to be valid again.
        Assert.NotNull(HtmlSanitizer.Create(sanitizer.GetConfiguration(), true));
    }

    [Theory]
    [InlineData("""{ "elements": [], "removeElements": [] }""")]
    [InlineData("""{ "attributes": [], "removeAttributes": [] }""")]
    [InlineData("""{ "processingInstructions": [], "removeProcessingInstructions": [] }""")]
    [InlineData("""{ "elements": ["a", "a"] }""")]
    [InlineData("""{ "removeElements": ["a", { "name": "a" }] }""")]
    [InlineData("""{ "replaceWithChildrenElements": ["a", { "name": "a", "namespace": "http://www.w3.org/1999/xhtml" }] }""")]
    [InlineData("""{ "attributes": ["a", "a"] }""")]
    [InlineData("""{ "removeAttributes": ["a", { "name": "a", "namespace": null }] }""")]
    [InlineData("""{ "processingInstructions": ["a", { "target": "a" }] }""")]
    [InlineData("""{ "removeProcessingInstructions": ["a", "a"] }""")]
    [InlineData("""{ "elements": [{ "name": "a", "attributes": ["b", "b"] }] }""")]
    [InlineData("""{ "elements": [{ "name": "a", "removeAttributes": ["b", "b"] }] }""")]
    [InlineData("""{ "replaceWithChildrenElements": ["html"] }""")]
    [InlineData("""{ "replaceWithChildrenElements": [{ "name": "svg", "namespace": "http://www.w3.org/2000/svg" }] }""")]
    [InlineData("""{ "replaceWithChildrenElements": [{ "name": "math", "namespace": "http://www.w3.org/1998/Math/MathML" }] }""")]
    [InlineData("""{ "elements": ["a"], "replaceWithChildrenElements": ["a"] }""")]
    [InlineData("""{ "removeElements": ["a"], "replaceWithChildrenElements": ["a"] }""")]
    [InlineData("""{ "attributes": ["b"], "elements": [{ "name": "a", "attributes": ["b"] }] }""")]
    [InlineData("""{ "attributes": ["b"], "elements": [{ "name": "a", "removeAttributes": ["c"] }] }""")]
    [InlineData("""{ "attributes": [], "dataAttributes": true, "elements": [{ "name": "a", "attributes": ["data-b"] }] }""")]
    [InlineData("""{ "attributes": ["data-b"], "dataAttributes": true }""")]
    [InlineData("""{ "removeAttributes": [], "elements": [{ "name": "a", "attributes": [], "removeAttributes": [] }] }""")]
    [InlineData("""{ "removeAttributes": ["b"], "elements": [{ "name": "a", "attributes": ["b"] }] }""")]
    [InlineData("""{ "removeAttributes": ["b"], "elements": [{ "name": "a", "removeAttributes": ["b"] }] }""")]
    [InlineData("""{ "removeAttributes": [], "dataAttributes": true }""")]
    [InlineData("""{ "removeAttributes": [], "dataAttributes": false }""")]
    public void AContradictionIsInvalid(string configuration)
    {
        Assert.Null(Create(configuration, true));
        Assert.Null(Create(configuration, false));
    }

    [Theory]
    [InlineData("{}", true, """{ "comments": true, "javascriptURLs": true, "removeElements": [], "removeAttributes": [], "removeProcessingInstructions": [] }""")]
    [InlineData("{}", false, """{ "comments": false, "javascriptURLs": false, "removeElements": [], "removeAttributes": [], "processingInstructions": [] }""")]
    [InlineData("""{ "attributes": [] }""", true, """{ "attributes": [], "dataAttributes": true }""")]
    [InlineData("""{ "attributes": [] }""", false, """{ "attributes": [], "dataAttributes": false }""")]
    public void TheCallerDecidesAboutTheRest(string configuration, bool keepsUnspecified, string expected)
    {
        var rules = Create(configuration, keepsUnspecified)!.GetConfiguration();
        AssertRules(expected, rules);
        Assert.Equal(configuration.Contains("attributes", StringComparison.Ordinal), rules.KeepsDataAttributes is not null);
    }

    [Fact]
    public void TheDefaultRulesAreSafe()
    {
        var sanitizer = new HtmlSanitizer();
        Assert.False(sanitizer.RemoveUnsafe());
        Assert.Equal("""
            | <div>
            |   title="2"
            |   "a"
            |   <a>
            |     "f"
            """, Parse(sanitizer));
    }

    [Fact]
    public void RemoveUnsafeKeepsEverythingElse()
    {
        var sanitizer = Create("{}", true)!;
        Assert.True(sanitizer.RemoveUnsafe());
        Assert.Equal("""
            | <div>
            |   data-a="1"
            |   title="2"
            |   "a"
            |   <!--  b  -->
            |   <?c d?>
            |   <a>
            |     "f"
            """, Parse(sanitizer));
    }

    [Fact]
    public void ACopyIsIndependent()
    {
        var sanitizer = new HtmlSanitizer();
        var options = new HtmlParserOptions(sanitizer: sanitizer);
        var copy = sanitizer.Clone();
        sanitizer.RemoveElement(ElementName.Create(MarkupNamespace.Html, "div"));
        AssertEqual(new HtmlSanitizer().GetConfiguration(), copy.GetConfiguration());
        Assert.StartsWith("| <div>", Parse(options), StringComparison.Ordinal);
        Assert.Equal("", Parse(sanitizer));
    }

    // A text file is not markup, so its display does not depend on the rules.
    [Fact]
    public void ATextDocumentStaysAsItIs()
    {
        var plain = new HtmlParser(new HtmlParserOptions()).ParseText("<b>", CancellationToken.None).Document;
        var sanitizingOptions = new HtmlParserOptions(sanitizer: new HtmlSanitizer());
        var sanitized = new HtmlParser(sanitizingOptions).ParseText("<b>", CancellationToken.None).Document;
        Assert.Equal(TreeLog.Describe(plain), TreeLog.Describe(sanitized));
    }

    // The element with the shadow root disappears, so the template stays an ordinary one.
    [Fact]
    public void AReplacedElementHasNoShadowRoot()
    {
        var sanitizer = Create("""{ "replaceWithChildrenElements": ["div"] }""", true)!;
        var parser = new HtmlParser(new HtmlParserOptions(sanitizer: sanitizer));
        var context = new Document().CreateElement(HtmlTag.Section);
        var fragment = parser.ParseFragment("<div><template shadowrootmode=open>a</template>b</div>", context, CancellationToken.None).Fragment;
        Assert.IsType<TemplateElement>(fragment.FirstChild);
        Assert.IsType<Text>(fragment.LastChild);
    }

    private static HtmlSanitizer? Create(string configuration, bool keepsUnspecified)
    {
        return HtmlSanitizer.Create(SanitizerConfigurationReader.Read(configuration), keepsUnspecified);
    }

    private static bool Apply(HtmlSanitizer sanitizer, string change, string argument)
    {
        // The argument is an entry of a list, or a flag.
        var element = SanitizerConfigurationReader.Read($$"""{ "elements": [{{argument}}] }""").AllowedElements![0];
        var attribute = AttributeName.Create(MarkupNamespace.None, element.Name.LocalName);
        var flag = argument is "true";
        return change switch
        {
            "allowElement" => sanitizer.AllowElement(element),
            "removeElement" => sanitizer.RemoveElement(element.Name),
            "replaceElementWithChildren" => sanitizer.ReplaceElement(element.Name),
            "allowAttribute" => sanitizer.AllowAttribute(attribute),
            "removeAttribute" => sanitizer.RemoveAttribute(attribute),
            "allowProcessingInstruction" => sanitizer.AllowInstruction(element.Name.LocalName),
            "removeProcessingInstruction" => sanitizer.RemoveInstruction(element.Name.LocalName),
            "setComments" => sanitizer.SetKeepsComments(flag),
            "setDataAttributes" => sanitizer.SetKeepsDataAttributes(flag),
            "setJavascriptURLs" => sanitizer.SetKeepsJavaScriptAddresses(flag),
            _ => throw new ArgumentOutOfRangeException(nameof(change), change, "The change is unknown."),
        };
    }

    private static string Parse(HtmlSanitizer sanitizer)
    {
        return Parse(new HtmlParserOptions(sanitizer: sanitizer));
    }

    private static string Parse(HtmlParserOptions options)
    {
        var context = new Document().CreateElement(HtmlTag.Div);
        return TreeLog.Describe(new HtmlParser(options).ParseFragment(Markup, context, CancellationToken.None).Fragment);
    }

    // Compares only what the expected rules contain.
    private static void AssertRules(string expected, HtmlSanitizerConfiguration actual)
    {
        var rules = SanitizerConfigurationReader.Read(expected);
        AssertEqual(rules, new HtmlSanitizerConfiguration(
            Select(rules.AllowedElements, actual.AllowedElements),
            Select(rules.RemovedElements, actual.RemovedElements),
            Select(rules.ReplacedElements, actual.ReplacedElements),
            Select(rules.AllowedAttributes, actual.AllowedAttributes),
            Select(rules.RemovedAttributes, actual.RemovedAttributes),
            Select(rules.AllowedInstructions, actual.AllowedInstructions),
            Select(rules.RemovedInstructions, actual.RemovedInstructions),
            Select(rules.KeepsComments, actual.KeepsComments),
            Select(rules.KeepsDataAttributes, actual.KeepsDataAttributes),
            Select(rules.KeepsJavaScriptAddresses, actual.KeepsJavaScriptAddresses)));
    }

    private static bool? Select(bool? expected, bool? actual)
    {
        return expected is null
            ? null
            : actual;
    }

    private static ImmutableList<TItem>? Select<TItem>(ImmutableList<TItem>? expected, ImmutableList<TItem>? actual)
    {
        return expected is null
            ? null
            : actual;
    }

    private static void AssertEqual(HtmlSanitizerConfiguration expected, HtmlSanitizerConfiguration actual)
    {
        Assert.Equal(expected.AllowedElements?.Select(element => element.Name), actual.AllowedElements?.Select(element => element.Name));
        foreach (var (expectedElement, actualElement) in (expected.AllowedElements ?? []).Zip(actual.AllowedElements ?? []))
        {
            Assert.Equal(expectedElement.AllowedAttributes, actualElement.AllowedAttributes);

            // An element that lacks both lists has an empty list of removed attributes in the result.
            Assert.Equal(expectedElement.RemovedAttributes ?? [], actualElement.RemovedAttributes ?? []);
        }

        Assert.Equal(expected.RemovedElements, actual.RemovedElements);
        Assert.Equal(expected.ReplacedElements, actual.ReplacedElements);
        Assert.Equal(expected.AllowedAttributes, actual.AllowedAttributes);
        Assert.Equal(expected.RemovedAttributes, actual.RemovedAttributes);
        Assert.Equal(expected.AllowedInstructions, actual.AllowedInstructions);
        Assert.Equal(expected.RemovedInstructions, actual.RemovedInstructions);
        Assert.Equal(expected.KeepsComments, actual.KeepsComments);
        Assert.Equal(expected.KeepsDataAttributes, actual.KeepsDataAttributes);
        Assert.Equal(expected.KeepsJavaScriptAddresses, actual.KeepsJavaScriptAddresses);
    }
}
