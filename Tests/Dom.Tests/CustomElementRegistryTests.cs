using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using HyperText.Dom.CustomElements;
using HyperText.Dom.Elements;
using HyperText.Parsing;
using Xunit;

namespace HyperText.Dom.Tests;

// The definitions themselves, and which registry an element uses. Most cases come from the Web
// Platform Tests.
public sealed class CustomElementRegistryTests
{
    private const string WaitingHost = "<div id=h><template shadowrootmode=open shadowrootclonable shadowrootserializable shadowrootcustomelementregistry><p><a-b></a-b></p></template></div>";

    private static readonly HtmlSerializerOptions WithShadowRoots = new(includesSerializableShadowRoots: true);

    private readonly ElementRecorder _global = new();
    private readonly ElementRecorder _scoped = new();

    public CustomElementRegistryTests()
    {
        _global.Define("a-b");
        _scoped.Define("a-b");
    }

    [Theory]
    [InlineData("ab")]
    [InlineData("A-b")]
    [InlineData("1-b")]
    [InlineData("a-B")]
    [InlineData("font-face")]
    [InlineData("")]
    public async Task ANameHasToBeValid(string name)
    {
        var registry = new CustomElementRegistry();
        var error = Assert.Throws<DomException>(() => registry.Define(name, CreateBehavior));
        Assert.Equal(DomErrorKind.Syntax, error.Kind);
        var waitingError = await Assert.ThrowsAsync<DomException>(() => registry.WhenDefined(name));
        Assert.Equal(DomErrorKind.Syntax, waitingError.Kind);
    }

    [Theory]
    [InlineData("a-b")]
    [InlineData("nothing")]
    [InlineData("bgsound")]
    public void OnlyAKnownTagCanBeExtended(string tag)
    {
        var options = new ElementDefinitionOptions
        {
            Extends = tag,
        };
        var error = Assert.Throws<DomException>(() => new CustomElementRegistry().Define("c-d", CreateBehavior, options));
        Assert.Equal(DomErrorKind.NotSupported, error.Kind);
    }

    [Fact]
    public void ANameAndAFactoryBelongTogether()
    {
        var registry = new CustomElementRegistry();
        Assert.Null(registry.GetFactory("a-b"));
        Assert.Null(registry.GetName(CreateBehavior));
        registry.Define("a-b", CreateBehavior);
        Assert.Equal(CreateBehavior, registry.GetFactory("a-b"));
        Assert.Equal("a-b", registry.GetName(CreateBehavior));
        Assert.Throws<DomException>(() => registry.Define("a-b", element => new RecordingElement(element, _global, "other")));
        Assert.Throws<DomException>(() => registry.Define("c-d", CreateBehavior));

        // Another registry can use the same factory.
        new CustomElementRegistry().Define("c-d", CreateBehavior);
    }

    [Fact]
    public async Task ATaskWaitsForTheDefinition()
    {
        var registry = new CustomElementRegistry();
        var task = registry.WhenDefined("a-b");
        Assert.Same(task, registry.WhenDefined("a-b"));
        registry.Define("c-d", element => new RecordingElement(element, _global, "c-d"));
        Assert.False(task.IsCompleted);
        registry.Define("a-b", CreateBehavior);
        Assert.Equal(CreateBehavior, await task);
        Assert.Equal(CreateBehavior, await registry.WhenDefined("a-b"));
    }

    [Fact]
    public void ADefinitionOnlyReachesConnectedElements()
    {
        var page = new Page("<c-d id=x></c-d>");
        page.Document.CustomElementRegistry = _global.Registry;
        var detached = page.Document.CreateElement("c-d");
        _global.Define("c-d");
        Assert.NotNull(page.FindElement().CustomElement);
        Assert.Null(detached.CustomElement);
        page.Document.Body!.AppendChild(detached);
        Assert.NotNull(detached.CustomElement);
    }

    [Fact]
    public void WithoutARegistryNothingIsUpgraded()
    {
        var page = new Page("<a-b id=x></a-b>");
        Assert.Null(page.Document.CustomElementRegistry);
        Assert.Null(page.FindElement().CustomElement);
        Assert.Null(page.FindElement().CustomElementRegistry);
        page.Document.CustomElementRegistry = _global.Registry;
        Assert.NotNull(page.FindElement().CustomElement);
        Assert.Same(_global.Registry, page.FindElement().CustomElementRegistry);
    }

    [Fact]
    public void SeveralDocumentsCanShareARegistry()
    {
        var first = CreatePage("<c-d id=x></c-d>");
        var second = CreatePage("<c-d id=x></c-d>");
        _global.Define("c-d");
        Assert.NotNull(first.FindElement().CustomElement);
        Assert.NotNull(second.FindElement().CustomElement);
    }

    [Theory]
    [InlineData("<div customelementregistry><a-b id=x></a-b></div>")]
    [InlineData("<a-b id=x customelementregistry></a-b>")]
    [InlineData("<div customelementregistry><p><b><a-b id=x></a-b></b></p></div>")]
    [InlineData("<table customelementregistry><tr><td><a-b id=x></a-b></table>")]
    [InlineData("text<body customelementregistry><a-b id=x></a-b>")]
    public void AnAttributeInTheMarkupKeepsTheRegistryAway(string body)
    {
        var page = CreatePage(body);
        Assert.Null(page.FindElement().CustomElementRegistry);
        Assert.Null(page.FindElement().CustomElement);

        // This includes copies and later markup inside of the element.
        Assert.Null(((Element)page.FindElement().Clone(true)).CustomElement);
        page.FindElement().InnerHtml = "<a-b></a-b>";
        Assert.Null(page.FindElement().FirstElementChild!.CustomElement);
        _scoped.Registry.Initialize(page.Document);
        Assert.Same(_scoped.Registry, page.FindElement().CustomElementRegistry);
        Assert.NotNull(page.FindElement().CustomElement);
    }

    // The expected texts are those of Chrome. An element that cannot stay in a table uses the
    // registry of the element that was open at its place in the markup, and not the one of its
    // parent.
    [Theory]
    [InlineData("<table><tr customelementregistry><td></td><a-b></a-b></table>", "a-b:null table:global tbody:global tr:null td:null")]
    [InlineData("<div customelementregistry><table><tr><a-b></a-b></table></div>", "div:null a-b:null table:null tbody:null tr:null")]
    [InlineData("<p><b customelementregistry>1</p>2<a-b></a-b>", "p:global b:null b:null a-b:null")]
    [InlineData("<b><p customelementregistry>1</b><a-b></a-b></p>", "b:global p:null b:null a-b:null")]
    [InlineData("<b><p customelementregistry>1</b>2</p><i></i>", "b:global p:null b:null i:global")]
    [InlineData("<a href=1><p customelementregistry>1<a href=2>2</a></p>", "a:global p:null a:null a:null")]
    [InlineData("text<body customelementregistry><a-b></a-b>", "a-b:null")]
    [InlineData("text<a-b></a-b><body customelementregistry>", "a-b:global")]
    [InlineData("<div customelementregistry><template shadowrootmode=open><a-b></a-b></template></div>", "div:null a-b:global")]
    public void TheParserAssignsRegistries(string body, string expected)
    {
        var descriptions = new List<string>();
        foreach (var node in new NodesWithShadows(CreatePage(body).Document.Body!))
        {
            if (node is Element element and not BodyElement)
            {
                descriptions.Add($"{element.Name.LocalName}:{GetRegistryName(element)}");
            }
        }

        Assert.Equal(expected, string.Join(" ", descriptions));
    }

    [Fact]
    public void TheAttributeDoesNotCountLater()
    {
        var page = CreatePage("<a-b id=x></a-b>");
        page.FindElement().SetAttribute("customelementregistry", "");
        Assert.Same(_global.Registry, page.FindElement().CustomElementRegistry);
        page.FindElement().InnerHtml = "<a-b></a-b>";
        Assert.NotNull(page.FindElement().FirstElementChild!.CustomElement);
    }

    [Fact]
    public void AnElementCanHaveItsOwnRegistry()
    {
        var page = CreatePage("");
        var options = new ElementCreationOptions
        {
            CustomElementRegistry = _scoped.Registry,
        };
        var element = page.Document.CreateElement("a-b", options);
        Assert.Same(_scoped.Registry, element.CustomElementRegistry);
        Assert.Equal("constructed", _scoped.FlushCalls());
        element.InnerHtml = "<a-b></a-b>";
        Assert.Equal("constructed", _scoped.FlushCalls());
        page.Document.Body!.AppendChild(element);
        Assert.Equal("connected, connected", _scoped.FlushCalls());

        // A null value is different from the default.
        options.CustomElementRegistry = null;
        var other = page.Document.CreateElementWithNamespace(NamespaceUris.Html, "a-b", options);
        Assert.Null(other.CustomElementRegistry);
        page.Document.Body.AppendChild(other);
        Assert.Null(((Element)other.Clone(false)).CustomElementRegistry);
        Assert.Equal("", _global.FlushCalls());
        _scoped.Registry.Initialize(other);
        Assert.Equal("constructed, connected", _scoped.FlushCalls());
    }

    [Fact]
    public void AShadowTreeCanHaveItsOwnRegistry()
    {
        var page = CreatePage("<div id=d></div>");
        var shadowRoot = page.FindElement("d").AttachShadow(new ShadowRootOptions(ShadowRootMode.Open, _scoped.Registry));
        Assert.Same(_scoped.Registry, shadowRoot.CustomElementRegistry);
        shadowRoot.InnerHtml = "<p><a-b></a-b></p>";
        Assert.Equal("constructed, connected", _scoped.FlushCalls());

        // Elements keep their registry when they come from somewhere else.
        var element = page.Document.CreateElement("a-b");
        shadowRoot.AppendChild(element);
        Assert.Same(_global.Registry, element.CustomElementRegistry);
        var inner = shadowRoot.FirstElementChild!;
        page.Document.Body!.AppendChild(inner);
        Assert.Same(_scoped.Registry, inner.CustomElementRegistry);

        // A later definition counts for all elements that use the registry, wherever they are.
        inner.InnerHtml = "<c-d id=x></c-d>";
        _global.FlushCalls();
        _scoped.FlushCalls();
        _scoped.Define("c-d");
        Assert.Equal("x constructed, x connected", _scoped.FlushCalls());
        _global.Define("c-d");
        Assert.Equal("", _global.FlushCalls());
    }

    [Fact]
    public void AShadowTreeCanWaitForItsRegistry()
    {
        var page = CreatePage(WaitingHost);
        var shadowRoot = page.FindElement("h").ShadowRoot!;
        var element = shadowRoot.FirstElementChild!.FirstElementChild!;
        Assert.Null(shadowRoot.CustomElementRegistry);
        Assert.Null(element.CustomElementRegistry);

        // Neither a removal nor another place assigns one.
        var copy = ((Element)page.FindElement("h").Clone(true)).ShadowRoot!;
        Assert.Null(copy.CustomElementRegistry);
        var candidate = copy.FirstElementChild!.FirstElementChild!;
        candidate.Remove();
        Assert.Null(candidate.CustomElementRegistry);
        page.Document.Body!.AppendChild(candidate);
        Assert.Null(candidate.CustomElementRegistry);
        shadowRoot.AppendChild(candidate);
        Assert.Equal("", _global.FlushCalls());

        _scoped.Registry.Initialize(shadowRoot);
        Assert.Same(_scoped.Registry, shadowRoot.CustomElementRegistry);
        Assert.Same(_scoped.Registry, element.CustomElementRegistry);
        Assert.Same(_scoped.Registry, candidate.CustomElementRegistry);
        Assert.Equal("constructed, connected, constructed, connected", _scoped.FlushCalls());
        Assert.Null(copy.CustomElementRegistry);
    }

    [Fact]
    public void AnInitializationOnlyFillsGaps()
    {
        var page = CreatePage(WaitingHost);
        var shadowRoot = page.FindElement("h").ShadowRoot!;
        _scoped.Registry.Initialize(page.FindElement("h"));
        Assert.Same(_global.Registry, page.FindElement("h").CustomElementRegistry);

        // The method does not go into shadow trees.
        Assert.Null(shadowRoot.CustomElementRegistry);
        _global.Registry.Initialize(shadowRoot);
        _scoped.Registry.Initialize(shadowRoot);
        Assert.Same(_global.Registry, shadowRoot.CustomElementRegistry);
    }

    [Fact]
    public void TheContentsOfATemplateLackARegistry()
    {
        var page = CreatePage("<template id=t><a-b><template><a-b></a-b></template></a-b></template><div id=d></div>");
        var contents = page.FindElement<TemplateElement>("t").Contents;
        Assert.Null(contents.FirstElementChild!.CustomElementRegistry);
        Assert.Equal("", _global.FlushCalls());

        // A copy gets its registry together with its place.
        var copy = (Element)contents.FirstElementChild.Clone(true);
        Assert.Null(copy.CustomElementRegistry);
        var shadowRoot = page.FindElement("d").AttachShadow(new ShadowRootOptions(ShadowRootMode.Open, _scoped.Registry));
        shadowRoot.AppendChild(copy);
        Assert.Same(_global.Registry, copy.CustomElementRegistry);
        Assert.Equal("constructed, connected", _global.FlushCalls());

        var adopted = page.Document.AdoptNode((Element)contents.FirstElementChild.Clone(true));
        Assert.Same(_global.Registry, adopted.CustomElementRegistry);

        // The template inside of the copy is still one.
        var inner = ((TemplateElement)copy.FirstElementChild!).Contents;
        Assert.Null(inner.FirstElementChild!.CustomElementRegistry);

        // The same happens for the originals.
        page.Document.Body!.AppendChild(contents);
        Assert.Equal("constructed, connected", _global.FlushCalls());
    }

    [Fact]
    public void AShadowTreeInATemplateGetsItsRegistryLater()
    {
        var page = CreatePage("<template id=t><p><template shadowrootmode=open shadowrootclonable><a-b></a-b></template></p></template>");
        var contents = page.FindElement<TemplateElement>("t").Contents;
        var copy = (DocumentFragment)contents.Clone(true);
        var shadowRoot = copy.FirstElementChild!.ShadowRoot!;
        Assert.Null(shadowRoot.CustomElementRegistry);
        page.Document.Body!.AppendChild(copy);
        Assert.Same(_global.Registry, shadowRoot.CustomElementRegistry);
        Assert.Equal("constructed, connected", _global.FlushCalls());

        page.Document.Body.AppendChild(contents);
        Assert.Equal("constructed, connected", _global.FlushCalls());
    }

    [Fact]
    public void AnImportFillsGaps()
    {
        var page = CreatePage($"{WaitingHost}<template id=t><p><a-b><template><a-b></a-b></template></a-b></p></template>");
        var contents = page.FindElement<TemplateElement>("t").Contents;
        var import = (DocumentFragment)page.Document.ImportNode(contents, true);
        Assert.Equal("constructed", _global.FlushCalls());
        Assert.Same(_global.Registry, import.FirstElementChild!.CustomElementRegistry);

        var options = new ImportNodeOptions
        {
            CustomElementRegistry = _scoped.Registry,
        };
        var scopedImport = (DocumentFragment)page.Document.ImportNode(contents, options);
        Assert.Equal("constructed", _scoped.FlushCalls());
        Assert.Same(_scoped.Registry, scopedImport.FirstElementChild!.CustomElementRegistry);
        var inner = (TemplateElement)scopedImport.FirstElementChild.FirstElementChild!.FirstElementChild!;
        Assert.Null(inner.Contents.FirstElementChild!.CustomElementRegistry);

        // An element keeps the registry that it has, and a shadow tree keeps waiting.
        var host = (Element)page.Document.ImportNode(page.FindElement("h"), options);
        Assert.Same(_global.Registry, host.CustomElementRegistry);
        Assert.Null(host.ShadowRoot!.CustomElementRegistry);
        Assert.Null(host.ShadowRoot.FirstElementChild!.CustomElementRegistry);
        var waiting = page.FindElement("h").ShadowRoot!.FirstElementChild!;
        Assert.Same(_scoped.Registry, ((Element)page.Document.ImportNode(waiting, options)).CustomElementRegistry);
        Assert.Same(_global.Registry, ((Element)page.Document.ImportNode(waiting, true)).CustomElementRegistry);

        options.ExcludesDescendants = true;
        Assert.Null(page.Document.ImportNode(waiting, options).FirstChild);
    }

    [Fact]
    public void AnImportKeepsTheRegistriesInBetween()
    {
        var page = CreatePage("");
        var missing = new ElementCreationOptions
        {
            CustomElementRegistry = null,
        };
        var scoped = new ElementCreationOptions
        {
            CustomElementRegistry = _scoped.Registry,
        };
        var outer = page.Document.CreateElement("div", missing);
        outer.AppendChild(page.Document.CreateElement("a-b", scoped)).AppendChild(page.Document.CreateElement("a-b", missing));
        var third = new ElementRecorder();
        third.Define("a-b");
        var options = new ImportNodeOptions
        {
            CustomElementRegistry = third.Registry,
        };
        var import = (Element)page.Document.ImportNode(outer, options);
        Assert.Same(third.Registry, import.CustomElementRegistry);
        Assert.Same(_scoped.Registry, import.FirstElementChild!.CustomElementRegistry);
        Assert.Same(third.Registry, import.FirstElementChild.FirstElementChild!.CustomElementRegistry);
        Assert.Equal("constructed", third.FlushCalls());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void InAnotherDocumentItsRegistryCounts(bool hasRegistry)
    {
        var page = CreatePage("");
        var target = new Page("");
        var expected = hasRegistry
            ? new CustomElementRegistry()
            : null;
        target.Document.CustomElementRegistry = expected;
        var body = target.Document.Body!;

        var ordinary = page.Document.CreateElement("div");
        var shadowRoot = ordinary.AttachShadow(new ShadowRootOptions(ShadowRootMode.Open));
        body.AppendChild(ordinary);
        Assert.Same(expected, ordinary.CustomElementRegistry);
        Assert.Same(expected, shadowRoot.CustomElementRegistry);

        // This registry belongs to the first document, so code did not choose anything special.
        var options = new ElementCreationOptions
        {
            CustomElementRegistry = _global.Registry,
        };
        var same = page.Document.CreateElement("div", options);
        var sameRoot = same.AttachShadow(new ShadowRootOptions(ShadowRootMode.Open, _global.Registry));
        body.AppendChild(same);
        Assert.Same(expected, same.CustomElementRegistry);
        Assert.Same(expected, sameRoot.CustomElementRegistry);

        options.CustomElementRegistry = null;
        var missing = page.Document.CreateElement("div", options);
        var missingRoot = missing.AttachShadow(new ShadowRootOptions(ShadowRootMode.Open, null));
        body.AppendChild(missing);
        Assert.Same(expected, missing.CustomElementRegistry);
        Assert.Same(expected, missingRoot.CustomElementRegistry);

        options.CustomElementRegistry = _scoped.Registry;
        var scoped = page.Document.CreateElement("div", options);
        var scopedRoot = scoped.AttachShadow(new ShadowRootOptions(ShadowRootMode.Open, _scoped.Registry));
        body.AppendChild(scoped);
        Assert.Same(_scoped.Registry, scoped.CustomElementRegistry);
        Assert.Same(_scoped.Registry, scopedRoot.CustomElementRegistry);

        // A later definition also counts for the new document.
        scoped.InnerHtml = "<c-d></c-d>";
        _scoped.Define("c-d");
        Assert.NotNull(scoped.FirstElementChild!.CustomElement);
    }

    // Chrome does not pass all of these cases of the Web Platform Tests.
    [Theory]
    [InlineData("element", "null", "null", "global", "global")]
    [InlineData("element", "null", "global", "global", "global")]
    [InlineData("element", "null", "scoped", "global", "scoped")]
    [InlineData("element", "global", "null", "global", "global")]
    [InlineData("element", "global", "global", "global", "global")]
    [InlineData("element", "global", "scoped", "global", "scoped")]
    [InlineData("element", "scoped", "null", "scoped", "null")]
    [InlineData("element", "scoped", "global", "scoped", "global")]
    [InlineData("element", "scoped", "scoped", "scoped", "scoped")]
    [InlineData("shadow root", "null", "null", "global", "global")]
    [InlineData("shadow root", "null", "global", "global", "global")]
    [InlineData("shadow root", "null", "scoped", "global", "scoped")]
    [InlineData("shadow root", "global", "null", "global", "global")]
    [InlineData("shadow root", "global", "global", "global", "global")]
    [InlineData("shadow root", "global", "scoped", "global", "scoped")]
    [InlineData("shadow root", "scoped", "null", "scoped", "null")]
    [InlineData("shadow root", "scoped", "global", "scoped", "global")]
    [InlineData("shadow root", "scoped", "scoped", "scoped", "scoped")]
    [InlineData("waiting shadow root", "null", "null", "null", "null")]
    [InlineData("waiting shadow root", "null", "global", "null", "global")]
    [InlineData("waiting shadow root", "null", "scoped", "null", "scoped")]
    [InlineData("waiting shadow root", "scoped", "null", "scoped", "null")]
    [InlineData("waiting shadow root", "scoped", "global", "scoped", "global")]
    [InlineData("waiting shadow root", "scoped", "scoped", "scoped", "scoped")]
    [InlineData("fragment", "null", "null", "null", "global")]
    [InlineData("fragment", "null", "global", "null", "global")]
    [InlineData("fragment", "null", "scoped", "null", "scoped")]
    public void AParentDecidesInAnotherDocument(string parentKind, string parentRegistry, string childRegistry, string expectedParent, string expectedChild)
    {
        var page = CreatePage(WaitingHost.Replace("<p><a-b></a-b></p>", ""));
        ContainerNode parent;
        switch (parentKind)
        {
            case "element":
                parent = CreateDivision(page, parentRegistry);
                break;
            case "shadow root":
                parent = CreateDivision(page, "global").AttachShadow(new ShadowRootOptions(ShadowRootMode.Open, FindRegistry(parentRegistry)));
                break;
            case "waiting shadow root":
                parent = page.FindElement("h").ShadowRoot!;
                FindRegistry(parentRegistry)?.Initialize(parent);
                break;
            case "fragment":
                parent = page.Document.CreateFragment();
                break;
            default:
                throw new InvalidOperationException($"The kind '{parentKind}' is not defined.");
        }

        var child = parent.AppendChild(CreateDivision(page, childRegistry));
        var root = (parent as ShadowRoot)?.Host ?? parent;
        var target = new Page("");
        target.Document.CustomElementRegistry = new CustomElementRegistry();
        target.Document.AdoptNode(root);
        Assert.Equal(expectedParent, GetRegistryName(parent));
        Assert.Equal(expectedChild, GetRegistryName(child));
    }

    [Fact]
    public void NodesFromATemplateLackARegistryUntilTheyHaveAnotherPlace()
    {
        var page = CreatePage("<template id=t><div><a-b>text</a-b></div></template>");
        var contents = page.FindElement<TemplateElement>("t").Contents;
        var outer = contents.FirstElementChild!;
        var element = outer.FirstElementChild!;
        element.Remove();
        Assert.Null(element.CustomElementRegistry);

        // Everything that is created there also lacks one.
        element.InnerHtml = "<a-b></a-b>";
        Assert.Null(element.FirstElementChild!.CustomElementRegistry);
        Assert.Null(element.AttachShadow(new ShadowRootOptions(ShadowRootMode.Open)).CustomElementRegistry);
        var range = page.Document.CreateRange();
        range.SelectContents(element);
        var extracted = range.ExtractContents();
        Assert.Null(extracted.FirstElementChild!.CustomElementRegistry);
        Assert.Null(((DocumentFragment)extracted.Clone(true)).FirstElementChild!.CustomElementRegistry);

        // An element from the document loses its registry in a template.
        var moved = page.Document.CreateElement("a-b");
        element.AppendChild(moved);
        Assert.Null(moved.CustomElementRegistry);
        _global.FlushCalls();

        page.Document.Body!.AppendChild(element);
        Assert.Same(_global.Registry, element.CustomElementRegistry);
        Assert.Same(_global.Registry, element.ShadowRoot!.CustomElementRegistry);
        Assert.Same(_global.Registry, moved.CustomElementRegistry);
        Assert.Equal("constructed, connected, connected", _global.FlushCalls());
    }

    [Fact]
    public void AnUpgradeOnlyReachesTheElementsOfTheRegistry()
    {
        var page = CreatePage("");
        var element = page.Document.CreateElement("c-d");
        _global.Define("c-d");
        _scoped.Registry.Upgrade(element);
        Assert.Null(element.CustomElement);
        _global.Registry.Upgrade(element);
        Assert.NotNull(element.CustomElement);
    }

    [Fact]
    public void AnInsertionFromAnotherDocumentUpgradesTheElement()
    {
        var page = CreatePage("");
        var element = new Page("<a-b id=x></a-b>").FindElement();
        page.Document.Body!.AppendChild(element);
        Assert.Equal("x constructed, x connected", _global.FlushCalls());
    }

    [Fact]
    public void MarkupTellsWhetherAShadowTreeHasItsOwnRegistry()
    {
        const string PlainMarkup = """<template shadowrootmode="open" shadowrootserializable=""></template>""";
        const string ScopedMarkup = """<template shadowrootmode="open" shadowrootserializable="" shadowrootcustomelementregistry=""></template>""";
        var page = CreatePage("<div id=d></div>");
        Assert.Equal(PlainMarkup, GetMarkup(page.Document, new ShadowRootOptions(ShadowRootMode.Open, isSerializable: true)));
        Assert.Equal(PlainMarkup, GetMarkup(page.Document, new ShadowRootOptions(ShadowRootMode.Open, _global.Registry, isSerializable: true)));
        Assert.Equal(ScopedMarkup, GetMarkup(page.Document, new ShadowRootOptions(ShadowRootMode.Open, _scoped.Registry, isSerializable: true)));
        Assert.Equal(ScopedMarkup, GetMarkup(page.Document, new ShadowRootOptions(ShadowRootMode.Open, null, isSerializable: true)));

        // If all registries are missing, both cases are equal.
        var other = new Document();
        Assert.Equal(PlainMarkup, GetMarkup(other, new ShadowRootOptions(ShadowRootMode.Open, null, isSerializable: true)));
        Assert.Equal(ScopedMarkup, GetMarkup(other, new ShadowRootOptions(ShadowRootMode.Open, _scoped.Registry, isSerializable: true)));

        page.FindElement("d").SetHtmlUnsafe($"<p>{ScopedMarkup}</p>");
        Assert.Equal($"<p>{ScopedMarkup}</p>", page.FindElement("d").GetHtml(WithShadowRoots));
    }

    [Fact]
    public void ADefinitionCanForbidAShadowRoot()
    {
        var page = CreatePage("<c-d id=x></c-d><c-d id=y></c-d>");
        page.FindElement().AttachShadow(new ShadowRootOptions(ShadowRootMode.Open));
        Exception? error = null;
        page.Document.Microtasks.ErrorHandler = exception => error = exception;
        var options = new ElementDefinitionOptions
        {
            ForbidsShadowRoot = true,
        };
        _global.Define("c-d", options);
        Assert.Equal(DomErrorKind.NotSupported, Assert.IsType<DomException>(error).Kind);
        Assert.Null(page.FindElement().CustomElement);
        Assert.NotNull(page.FindElement("y").CustomElement);
        Assert.Throws<DomException>(() => page.FindElement("y").AttachShadow(new ShadowRootOptions(ShadowRootMode.Open)));
    }

    private static string GetMarkup(Document document, ShadowRootOptions options)
    {
        var element = document.CreateElement("div");
        element.AttachShadow(options);
        return element.GetHtml(WithShadowRoots);
    }

    // The global registry comes from the document that the node belongs to.
    private string GetRegistryName(ContainerNode node)
    {
        var registry = node switch
        {
            Element element => element.CustomElementRegistry,
            ShadowRoot shadowRoot => shadowRoot.CustomElementRegistry,
            _ => null,
        };
        if (registry is null)
        {
            return "null";
        }

        if (registry == _scoped.Registry)
        {
            return "scoped";
        }

        Assert.Same(node.Document.CustomElementRegistry, registry);
        return "global";
    }

    private CustomElementRegistry? FindRegistry(string name)
    {
        return name switch
        {
            "null" => null,
            "global" => _global.Registry,
            "scoped" => _scoped.Registry,
            _ => throw new InvalidOperationException($"The registry '{name}' is not defined."),
        };
    }

    private Element CreateDivision(Page page, string registry)
    {
        var options = new ElementCreationOptions
        {
            CustomElementRegistry = FindRegistry(registry),
        };
        return page.Document.CreateElement("div", options);
    }

    private RecordingElement CreateBehavior(HtmlElement element)
    {
        return new RecordingElement(element, _global, "a-b");
    }

    private Page CreatePage(string body)
    {
        var page = new Page(body);
        page.Document.CustomElementRegistry = _global.Registry;
        return page;
    }
}
