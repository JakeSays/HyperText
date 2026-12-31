using System;
using System.Collections.Generic;
using System.Linq;
using HyperText.Dom.CustomElements;
using HyperText.Dom.Elements;
using HyperText.Parsing;
using Xunit;

namespace HyperText.Dom.Tests;

// When custom elements get their behavior, and when they learn about changes. Most cases come from
// the Web Platform Tests.
public sealed class CustomElementTests
{
    private const string TreeOrder = "root shadow nested light leaf";

    [Fact]
    public void UpgradeCompletesOneElementBeforeTheNext()
    {
        var page = new Page("<a-b id=x></a-b><a-b id=y></a-b>");
        var recorder = Connect(page);
        recorder.Define("a-b", "id");
        Assert.Equal("x constructed, x id(->x), x connected, y constructed, y id(->y), y connected", recorder.FlushCalls());
        Assert.IsType<RecordingElement>(page.FindElement().CustomElement);
    }

    [Fact]
    public void ChangesInTheFactoryAreNotReported()
    {
        var page = new Page("<a-b id=x></a-b>");
        var recorder = Connect(page);
        recorder.Reaction = (element, call) =>
        {
            if (call is "constructed")
            {
                element.SetAttribute("title", "one");
                element.RemoveAttribute("title");
                element.Remove();
            }
        };
        recorder.Define("a-b", "title");
        Assert.Equal("x constructed, x connected", recorder.FlushCalls());
    }

    [Fact]
    public void InsertionInTheFactoryIsNotReported()
    {
        var page = new Page("");
        var recorder = Connect(page);
        var element = page.Document.CreateElement("a-b");
        recorder.Reaction = (_, _) => page.Document.Body!.AppendChild(element);
        recorder.Define("a-b");
        recorder.Registry.Upgrade(element);
        Assert.Equal("constructed", recorder.FlushCalls());
        Assert.NotNull(element.CustomElement);
    }

    [Fact]
    public void ElementsThatWaitForTheirUpgradeOnlyReportTheirAttributesAtThatTime()
    {
        var page = new Page("<a-b id=x></a-b><a-b id=y></a-b>");
        var recorder = Connect(page);
        var second = page.FindElement("y");
        recorder.Reaction = (element, call) =>
        {
            if (element.Id is "x" && call is "constructed")
            {
                second.SetAttribute("title", "hi");
                second.RemoveAttribute("title");
                second.SetAttribute("class", "foo");
            }
        };
        recorder.Define("a-b", "id", "class", "title");
        Assert.Equal("x constructed, x id(->x), x connected, y constructed, y id(->y), y class(->foo), y connected", recorder.FlushCalls());
    }

    [Fact]
    public void AnUpgradeInTheFactoryDoesNotRepeatIt()
    {
        var page = new Page("<a-b id=x></a-b>");
        var recorder = Connect(page);
        recorder.Reaction = (element, _) => recorder.Registry.Upgrade(element);
        recorder.Define("a-b");
        Assert.Equal("x constructed, x connected", recorder.FlushCalls());
    }

    [Fact]
    public void AnInsertionInTheFactoryUpgradesTheOtherElementFirst()
    {
        var page = new Page("<a-b id=x></a-b><a-b id=y></a-b>");
        var recorder = Connect(page);
        var second = page.FindElement<HtmlElement>("y");
        recorder.Reaction = (element, call) =>
        {
            if (element.Id is "x" && call is "constructed")
            {
                second.Remove();
                page.Document.Body!.AppendChild(second);
                recorder.Record(element, "end");
            }
        };
        recorder.Define("a-b");
        Assert.Equal("x constructed, y constructed, y connected, x end, x connected", recorder.FlushCalls());
    }

    [Theory]
    [InlineData("connected", "p connected, c connected, c disconnected, p end")]
    [InlineData("disconnected", "p disconnected, c disconnected, c connected, p end")]
    public void AnOperationMakesTheOlderCallsOfItsElementFirst(string trigger, string expectedCalls)
    {
        var page = new Page("");
        var recorder = Connect(page);
        recorder.Define("p-p");
        recorder.Define("c-c");
        var parent = page.Document.CreateElement("p-p");
        parent.Id = "p";
        var child = parent.AppendChild(page.Document.CreateElement("c-c"));
        child.Id = "c";
        if (trigger is "disconnected")
        {
            page.Document.Body!.AppendChild(parent);
        }

        recorder.FlushCalls();
        recorder.Reaction = (element, call) =>
        {
            if (element == parent && call == trigger)
            {
                if (trigger is "connected")
                {
                    child.Remove();
                }
                else
                {
                    page.Document.Body!.AppendChild(child);
                }

                recorder.Record(element, "end");
            }
        };
        if (trigger is "connected")
        {
            page.Document.Body!.AppendChild(parent);
        }
        else
        {
            parent.Remove();
        }

        Assert.Equal(expectedCalls, recorder.FlushCalls());
    }

    [Theory]
    [InlineData("title", "p connected, c connected, c title(->foo), p end")]
    [InlineData("lang", "p connected, p end, c connected")]
    public void OnlyAnObservedAttributeMakesTheOlderCalls(string attribute, string expectedCalls)
    {
        var page = new Page("");
        var recorder = Connect(page);
        recorder.Define("p-p");
        recorder.Define("c-c", "title");
        var parent = page.Document.CreateElement("p-p");
        parent.Id = "p";
        var child = parent.AppendChild(page.Document.CreateElement("c-c"));
        child.Id = "c";
        recorder.FlushCalls();
        recorder.Reaction = (element, call) =>
        {
            if (element == parent && call is "connected")
            {
                child.SetAttribute(attribute, "foo");
                recorder.Record(element, "end");
            }
        };
        page.Document.Body!.AppendChild(parent);
        Assert.Equal(expectedCalls, recorder.FlushCalls());
    }

    [Fact]
    public void AShadowTreeComesBeforeTheChildren()
    {
        var page = new Page("");
        var recorder = Connect(page);
        var root = page.Document.CreateElement("a-b");
        root.Id = "root";
        root.InnerHtml = "<a-b id=light><a-b id=leaf></a-b></a-b>";
        var shadowRoot = root.AttachShadow(new ShadowRootOptions(ShadowRootMode.Closed));
        shadowRoot.InnerHtml = "<a-b id=shadow></a-b>";
        var innerRoot = shadowRoot.FirstElementChild!.AttachShadow(new ShadowRootOptions(ShadowRootMode.Open));
        innerRoot.InnerHtml = "<a-b id=nested></a-b>";
        recorder.Define("a-b");
        Assert.Equal("", recorder.FlushCalls());

        recorder.Registry.Upgrade(root);
        Assert.Equal(GetCallsInTreeOrder("constructed"), recorder.FlushCalls());
        page.Document.Body!.AppendChild(root);
        Assert.Equal(GetCallsInTreeOrder("connected"), recorder.FlushCalls());
        root.Remove();
        Assert.Equal(GetCallsInTreeOrder("disconnected"), recorder.FlushCalls());
        page.Document.Implementation.CreateHtmlDocument("other").AdoptNode(root);
        Assert.Equal(GetCallsInTreeOrder("adopted"), recorder.FlushCalls());
    }

    [Fact]
    public void AnErrorOfOneFactoryDoesNotStopTheOthers()
    {
        var page = new Page("<a-b id=x></a-b><a-b id=y></a-b>");
        page.FindElement().AttachShadow(new ShadowRootOptions(ShadowRootMode.Open)).InnerHtml = "<a-b id=shadow></a-b>";
        var recorder = Connect(page);
        var errors = RecordErrors(page);
        recorder.Reaction = (element, call) =>
        {
            if (element.Id is "x" && call is "constructed")
            {
                throw new InvalidOperationException("one");
            }
        };
        recorder.Define("a-b");
        Assert.Equal("x constructed, shadow constructed, shadow connected, y constructed, y connected", recorder.FlushCalls());
        Assert.Equal("one", Assert.Single(errors).Message);

        // A second attempt never happens.
        Assert.Null(page.FindElement().CustomElement);
        recorder.Registry.Upgrade(page.Document);
        Assert.Equal("", recorder.FlushCalls());
    }

    [Fact]
    public void WithoutAnErrorHandlerTheMicrotasksThrowTheError()
    {
        var page = new Page("<a-b id=x></a-b>");
        var recorder = Connect(page);
        recorder.Reaction = (_, _) => throw new InvalidOperationException("one");
        recorder.Define("a-b");
        var error = Assert.Throws<InvalidOperationException>(page.Document.Microtasks.Run);
        Assert.Equal("one", error.Message);
    }

    [Fact]
    public void AnErrorInOneCallDoesNotStopTheNext()
    {
        var page = new Page("<a-b id=x></a-b>");
        var recorder = Connect(page);
        recorder.Define("a-b", "title");
        recorder.FlushCalls();
        var errors = RecordErrors(page);
        recorder.Reaction = (_, call) => throw new InvalidOperationException(call);
        var parent = page.FindElement().Parent!;
        parent.ReplaceChildren(page.FindElement());
        Assert.Equal("x disconnected, x connected", recorder.FlushCalls());
        Assert.Equal(["disconnected", "connected"], errors.Select(error => error.Message));
    }

    [Fact]
    public void AnOperationThatFailsStillMakesTheCallsForWhatItDid()
    {
        var page = new Page("<a-b id=x></a-b>");
        var recorder = Connect(page);
        recorder.Define("a-b");
        recorder.FlushCalls();
        var text = page.Document.Body!.AppendChild(page.Document.CreateText(""));

        // The items first move to a fragment, so that the custom element leaves the document.
        Assert.Throws<DomException>(() => text.Before(page.FindElement(), page.Document.DocumentElement!));
        Assert.Equal("x disconnected", recorder.FlushCalls());
    }

    [Fact]
    public void AnotherDocumentReportsTheFormerOne()
    {
        var page = new Page("<div id=d><a-b id=x></a-b></div>");
        var recorder = Connect(page);
        recorder.Define("a-b");
        recorder.FlushCalls();
        var other = page.Document.Implementation.CreateHtmlDocument("other");
        var element = page.FindElement();
        other.Body!.AppendChild(page.FindElement("d"));
        Assert.Equal("x disconnected, x adopted, x connected", recorder.FlushCalls());
        Assert.Same(page.Document, Assert.IsType<RecordingElement>(element.CustomElement).PreviousDocument);

        // The definition stays, although the other document does not have a registry.
        element.Remove();
        Assert.Equal("x disconnected", recorder.FlushCalls());
    }

    [Theory]
    [InlineData(false, "x disconnected, x connected")]
    [InlineData(true, "x moved")]
    public void AMoveCanKeepTheState(bool handlesMoves, string expectedCalls)
    {
        var page = new Page("<p id=p></p><div id=d><a-b id=x></a-b></div>");
        var recorder = Connect(page);
        recorder.HandlesMoves = handlesMoves;
        recorder.Define("a-b");
        recorder.FlushCalls();
        page.FindElement("p").MoveBefore(page.FindElement("d"), null);
        Assert.Equal(expectedCalls, recorder.FlushCalls());
    }

    [Fact]
    public void ANewElementHasItsBehaviorAtOnce()
    {
        var page = new Page("");
        var recorder = Connect(page);
        recorder.Define("a-b", "title");
        var element = page.Document.CreateElement("A-B");
        Assert.Equal("constructed", recorder.FlushCalls());
        Assert.Same(element, element.CustomElement!.Element);
        element.SetAttribute("title", "one");
        element.SetAttribute("title", "one");
        element.ToggleAttribute("title");
        Assert.Equal("title(->one), title(one>one), title(one>-)", recorder.FlushCalls());
    }

    [Theory]
    [InlineData("attribute")]
    [InlineData("child")]
    [InlineData("parent")]
    [InlineData("error")]
    public void AFactoryThatChangesANewElementIsAnError(string change)
    {
        var page = new Page("");
        var recorder = Connect(page);
        var errors = RecordErrors(page);
        recorder.Reaction = (element, _) =>
        {
            switch (change)
            {
                case "attribute":
                    element.Id = "x";
                    break;
                case "child":
                    element.TextContent = "text";
                    break;
                case "parent":
                    page.Document.Body!.AppendChild(element);
                    break;
                case "error":
                    throw new InvalidOperationException();
                default:
                    throw new ArgumentOutOfRangeException(nameof(change), change, "The change is not defined.");
            }
        };
        recorder.Define("a-b");
        var element = page.Document.CreateElement("a-b");
        Assert.Single(errors);
        Assert.Equal("<a-b></a-b>", element.OuterHtml);
        Assert.Null(element.Parent);
        Assert.Null(element.CustomElement);

        // The element does not get a second chance.
        page.Document.Body!.AppendChild(element);
        Assert.Null(element.CustomElement);
    }

    [Fact]
    public void AFactoryMustReturnTheObjectOfItsElement()
    {
        var page = new Page("<a-b id=x></a-b><a-b id=y></a-b>");
        var recorder = Connect(page);
        var errors = RecordErrors(page);
        var first = page.FindElement<HtmlElement>();
        recorder.Registry.Define("a-b", _ => new RecordingElement(first, recorder, "a-b"));
        Assert.Single(errors);
        Assert.NotNull(first.CustomElement);
        Assert.Null(page.FindElement("y").CustomElement);
    }

    [Fact]
    public void AListenerInsideOfAnOperationSeesItsOwnCalls()
    {
        var page = new Page("<form id=f><a-b id=x></a-b></form>");
        var recorder = Connect(page);
        recorder.DefineField("a-b");
        recorder.FlushCalls();
        var callsInListener = "";
        page.Document.AddEventListener("reset", _ =>
        {
            page.FindElement().Remove();
            callsInListener = recorder.FlushCalls();
        });
        page.FindElement<FormElement>("f").Reset();
        Assert.Equal("x disconnected, x form(-)", callsInListener);
        Assert.Equal("", recorder.FlushCalls());
    }

    [Fact]
    public void ACopyGetsItsOwnBehavior()
    {
        var page = new Page("<div id=d><a-b title=one></a-b></div>");
        var recorder = Connect(page);
        recorder.Define("a-b", "title");
        recorder.FlushCalls();
        var copy = (Element)page.FindElement("d").Clone(true);
        Assert.Equal("constructed, title(->one)", recorder.FlushCalls());
        Assert.NotNull(copy.FirstElementChild!.CustomElement);
        var import = (Element)page.Document.ImportNode(page.FindElement("d"), true);
        Assert.Equal("constructed, title(->one)", recorder.FlushCalls());
        Assert.NotNull(import.FirstElementChild!.CustomElement);
        page.FindElement("d").Clone(false);
        Assert.Equal("", recorder.FlushCalls());
    }

    [Fact]
    public void MarkupCreatesElementsWithBehavior()
    {
        var page = new Page("<div id=d></div>");
        var recorder = Connect(page);
        recorder.Define("a-b", "id");
        var container = page.FindElement("d");
        container.InnerHtml = "<a-b id=x></a-b>";
        Assert.Equal("x constructed, x id(->x), x connected", recorder.FlushCalls());
        container.InsertAdjacentHtml(AdjacentPosition.BeforeEnd, "<a-b id=y></a-b>");
        Assert.Equal("y constructed, y id(->y), y connected", recorder.FlushCalls());
        page.FindElement("y").OuterHtml = "<a-b id=z></a-b>";
        Assert.Equal("z constructed, z id(->z), z connected, y disconnected", recorder.FlushCalls());
        container.InnerHtml = "";
        Assert.Equal("x disconnected, z disconnected", recorder.FlushCalls());

        // The markup does not need a place in the document.
        var detached = page.Document.CreateElement("div");
        detached.InnerHtml = "<a-b></a-b>";
        Assert.Equal("constructed", recorder.FlushCalls());
    }

    [Fact]
    public void ANoticeReachesTheElementsOfOperationsWithSeveralChanges()
    {
        var page = new Page("<table id=t><caption><a-b id=x></a-b></caption></table><p id=p></p>");
        var recorder = Connect(page);
        recorder.Define("a-b");
        recorder.FlushCalls();
        var table = page.FindElement<TableElement>("t");
        var caption = (TableCaptionElement)page.Document.CreateElement(HtmlTag.Caption);
        caption.InnerHtml = "<a-b id=y></a-b>";
        Assert.Equal("y constructed", recorder.FlushCalls());
        recorder.Reaction = (_, _) => Assert.Same(caption, table.Caption);
        table.Caption = caption;
        Assert.Equal("x disconnected, y connected", recorder.FlushCalls());

        recorder.Reaction = null;
        table.TextContent = "text";
        Assert.Equal("y disconnected", recorder.FlushCalls());
    }

    [Fact]
    public void RangesReportTheirChanges()
    {
        var page = new Page("<p id=p><a-b id=x></a-b></p>");
        var recorder = Connect(page);
        recorder.Define("a-b");
        recorder.FlushCalls();
        var paragraph = page.FindElement("p");
        var element = page.FindElement();
        var range = page.Document.CreateRange();
        range.SelectNode(element);
        range.CloneContents();
        Assert.Equal("x constructed", recorder.FlushCalls());
        range.DeleteContents();
        Assert.Equal("x disconnected", recorder.FlushCalls());
        range.SelectContents(paragraph);
        range.InsertNode(element);
        Assert.Equal("x connected", recorder.FlushCalls());
        range.SelectNode(element);
        range.ExtractContents();
        Assert.Equal("x disconnected", recorder.FlushCalls());
        range.SelectContents(paragraph);
        range.SurroundContents(element);
        Assert.Equal("x connected", recorder.FlushCalls());
    }

    [Fact]
    public void AnExtensionNeedsTheRightTag()
    {
        var page = new Page("<p is=a-b id=x></p><div is=a-b id=y></div><a-b id=z></a-b>");
        var recorder = Connect(page);
        DefineParagraph(recorder);
        Assert.Equal("x constructed, x connected", recorder.FlushCalls());

        var options = new ElementCreationOptions
        {
            Is = "a-b",
        };
        var element = page.Document.CreateElement("p", options);
        Assert.IsType<ParagraphElement>(element);
        Assert.NotNull(element.CustomElement);
        Assert.Null(page.Document.CreateElement("div", options).CustomElement);
        Assert.Null(page.Document.CreateElement("p").CustomElement);
    }

    [Fact]
    public void OnlyTheFirstExtensionNameCounts()
    {
        var page = new Page("<p id=x></p><p is=a-b id=y></p>");
        var recorder = Connect(page);
        page.FindElement().SetAttribute("is", "a-b");
        page.FindElement("y").SetAttribute("is", "other");
        DefineParagraph(recorder);
        Assert.Equal("y constructed, y connected", recorder.FlushCalls());
        Assert.Null(page.FindElement().CustomElement);

        // A copy is created with the attributes, but the names of the originals count.
        var copy = (Element)page.Document.Body!.Clone(true);
        Assert.Equal("y constructed", recorder.FlushCalls());
        Assert.Null(copy.FirstElementChild!.CustomElement);
    }

    [Fact]
    public void AnExtensionNameIsPartOfTheMarkup()
    {
        var page = new Page("<div id=d></div>");
        var recorder = Connect(page);
        DefineParagraph(recorder);
        var options = new ElementCreationOptions
        {
            Is = "a-b",
        };
        var element = page.Document.CreateElement("p", options);
        element.ClassName = "foo";
        Assert.Equal("""<p is="a-b" class="foo"></p>""", element.OuterHtml);
        Assert.Equal("""<p is="a-b" class="foo"></p>""", ((Element)element.Clone(false)).OuterHtml);

        var container = page.FindElement("d");
        container.AppendChild(element);
        container.InnerHtml = container.InnerHtml;
        Assert.NotSame(element, container.FirstChild);
        Assert.NotNull(container.FirstElementChild!.CustomElement);

        element.SetAttribute("is", "foo\"bar\n");
        Assert.Equal("<p class=\"foo\" is=\"foo&quot;bar\n\"></p>", element.OuterHtml);
        element.RemoveAttribute("is");
        Assert.Equal("""<p is="a-b" class="foo"></p>""", element.OuterHtml);

        options.Is = "unknown-name";
        Assert.Equal("""<div is="unknown-name"></div>""", page.Document.CreateElement("div", options).OuterHtml);

        // A tag with a definition of its own does not extend anything.
        recorder.Define("c-d");
        Assert.Equal("<c-d></c-d>", page.Document.CreateElement("c-d", options).OuterHtml);
    }

    [Fact]
    public void ASecondBodyTagDoesNotExtendTheElement()
    {
        var page = new Page("<body is=a-b>");
        var recorder = Connect(page);
        var options = new ElementDefinitionOptions
        {
            Extends = "body",
        };
        recorder.Define("a-b", options);
        Assert.Equal("a-b", page.Document.Body!.GetAttribute("is"));
        Assert.Equal("", recorder.FlushCalls());
    }

    private static ElementRecorder Connect(Page page)
    {
        var recorder = new ElementRecorder();
        page.Document.CustomElementRegistry = recorder.Registry;
        return recorder;
    }

    private static List<Exception> RecordErrors(Page page)
    {
        var errors = new List<Exception>();
        page.Document.Microtasks.ErrorHandler = errors.Add;
        return errors;
    }

    private static void DefineParagraph(ElementRecorder recorder)
    {
        var options = new ElementDefinitionOptions
        {
            Extends = "p",
        };
        recorder.Define("a-b", options);
    }

    private static string GetCallsInTreeOrder(string call)
    {
        var calls = TreeOrder.Split(' ').Select(id => $"{id} {call}");
        return string.Join(", ", calls);
    }
}
