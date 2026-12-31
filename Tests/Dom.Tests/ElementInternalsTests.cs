using System;
using System.Linq;
using HyperText.Dom.CustomElements;
using HyperText.Dom.Elements;
using HyperText.Dom.Forms;
using HyperText.Parsing;
using Xunit;

namespace HyperText.Dom.Tests;

// Custom elements that are form fields, and their states. Most cases come from the Web Platform
// Tests.
public sealed class ElementInternalsTests
{
    private readonly ElementRecorder _recorder = new();

    public ElementInternalsTests()
    {
        _recorder.DefineField("my-field");
        _recorder.Define("my-element");
    }

    [Fact]
    public void OnlyACustomElementHasInternalsAndOnlyOnce()
    {
        var page = CreatePage("<my-element id=x></my-element><div id=d></div><un-defined id=u></un-defined><p is=my-p id=p></p>");
        Assert.NotNull(page.FindElement<HtmlElement>().AttachInternals());
        AssertNotSupported(() => page.FindElement<HtmlElement>().AttachInternals());
        AssertNotSupported(() => page.FindElement<HtmlElement>("d").AttachInternals());
        AssertNotSupported(() => page.FindElement<HtmlElement>("u").AttachInternals());

        var extension = new ElementDefinitionOptions
        {
            Extends = "p",
        };
        _recorder.Define("my-p", extension);
        Assert.NotNull(page.FindElement("p").CustomElement);
        AssertNotSupported(() => page.FindElement<HtmlElement>("p").AttachInternals());

        var forbidden = new ElementDefinitionOptions
        {
            ForbidsInternals = true,
        };
        _recorder.Define("un-defined", forbidden);
        AssertNotSupported(() => page.FindElement<HtmlElement>("u").AttachInternals());
    }

    [Fact]
    public void TheFactoryCanUseTheInternals()
    {
        var page = CreatePage("");
        _recorder.Reaction = (element, call) =>
        {
            if (call is "constructed")
            {
                element.AttachInternals().SetFormValue("one");
            }
        };
        page.Document.Body!.InnerHtml = "<form id=f><my-field name=a></my-field></form>";
        Assert.Equal("a=one", GetEntries(page.FindElement<FormElement>("f")));
    }

    [Fact]
    public void OtherElementsDoNotHaveTheMembersOfAField()
    {
        var internals = CreatePage("<my-element id=x></my-element>").FindElement<HtmlElement>().AttachInternals();
        AssertNotSupported(() => internals.SetFormValue("one"));
        AssertNotSupported(() => internals.Form);
        AssertNotSupported(() => internals.SetValidity(ValidityProblems.BadInput, "one"));
        AssertNotSupported(() => internals.WillValidate);
        AssertNotSupported(() => internals.Validity);
        AssertNotSupported(() => internals.ValidationMessage);
        AssertNotSupported(() => internals.CheckValidity());
        AssertNotSupported(() => internals.ReportValidity());
        AssertNotSupported(() => internals.Labels);
    }

    [Fact]
    public void AFieldBelongsToItsForm()
    {
        var page = CreatePage("""
            <fieldset id=s1><form id=f1><input><my-field id=a></my-field><select></select></form></fieldset>
            <fieldset id=s2><my-field id=b form=f2></my-field><form id=f2><input><select></select></form></fieldset>
            <my-field id=c form=f2></my-field>
            """);
        Assert.Equal("a constructed, a form(f1), b constructed, b form(f2), c constructed, c form(f2)", FlushFormCalls());
        var first = page.FindElement<FormElement>("f1");
        Assert.Equal(3, first.Count);
        Assert.Same(page.FindElement("a"), first[1]);
        Assert.Same(first, page.FindElement<HtmlElement>("a").AttachInternals().Form);
        Assert.Same(page.FindElement("a"), page.FindElement<FieldSetElement>("s1").Elements[1]);
        var second = page.FindElement<FormElement>("f2");
        Assert.Equal(4, second.Count);
        Assert.Same(page.FindElement("b"), second[0]);
        Assert.Same(page.FindElement("c"), second[3]);
        Assert.Equal(3, page.FindElement<FieldSetElement>("s2").Elements.Count);

        page.FindElement("a").Remove();
        Assert.Equal("a form(-)", FlushFormCalls());
        page.FindElement("f2").Remove();
        Assert.Equal("b form(-), c form(-)", FlushFormCalls());
    }

    [Fact]
    public void AFieldLearnsAboutAnotherForm()
    {
        var page = CreatePage("<form id=f1></form><my-field id=x></my-field><form id=f2></form><form id=f3></form>");
        FlushFormCalls();
        var field = page.FindElement();
        field.SetAttribute("form", "f1");
        field.SetAttribute("form", "invalid");
        field.SetAttribute("form", "f2");
        field.SetAttribute("form", "f3");
        Assert.Equal("x form(f1), x form(-), x form(f2), x form(f3)", FlushFormCalls());
        page.Document.Body!.InnerHtml = "";
        Assert.Equal("x form(-)", FlushFormCalls());
    }

    [Fact]
    public void AFieldLearnsAboutTheIdentifierOfAForm()
    {
        var page = CreatePage("<form></form><my-field id=x form=target></my-field><form></form><form></form>");
        FlushFormCalls();
        var internals = page.FindElement<HtmlElement>().AttachInternals();
        var forms = page.Document.Forms;
        forms[0]!.Id = "target";
        Assert.Same(forms[0], internals.Form);
        Assert.Equal("x form(target)", FlushFormCalls());
        forms[2]!.Id = "target";
        Assert.Equal("", FlushFormCalls());
        forms[0]!.RemoveAttribute("id");
        Assert.Same(forms[2], internals.Form);
        Assert.Equal("x form(target)", FlushFormCalls());
        forms[1]!.Id = "target";
        Assert.Same(forms[1], internals.Form);
        Assert.Equal("x form(target)", FlushFormCalls());
        forms[2]!.RemoveAttribute("id");
        Assert.Equal("", FlushFormCalls());
        forms[1]!.RemoveAttribute("id");
        Assert.Null(internals.Form);
        Assert.Equal("x form(-)", FlushFormCalls());
    }

    [Fact]
    public void AFieldCanBeDisabled()
    {
        var page = CreatePage("<fieldset id=a><legend><my-field id=l></my-field></legend><fieldset id=b><fieldset><my-field id=x></my-field></fieldset></fieldset></fieldset>");
        _recorder.FlushCalls();
        var outer = page.FindElement<FieldSetElement>("a");
        var middle = page.FindElement<FieldSetElement>("b");
        var field = page.FindElement<HtmlElement>();
        middle.IsDisabled = true;
        Assert.Equal("x disabled", _recorder.FlushCalls());

        // The own attribute does not make a difference now.
        field.SetAttribute("disabled", "");
        middle.IsDisabled = false;
        Assert.Equal("", _recorder.FlushCalls());
        field.RemoveAttribute("disabled");
        Assert.Equal("x enabled", _recorder.FlushCalls());
        outer.IsDisabled = true;
        Assert.Equal("x disabled", _recorder.FlushCalls());
        field.Remove();
        Assert.Equal("x disconnected, x enabled", _recorder.FlushCalls());
        middle.AppendChild(field);
        Assert.Equal("x disabled, x connected", _recorder.FlushCalls());
    }

    [Theory]
    [InlineData("<my-field id=x disabled></my-field>")]
    [InlineData("<fieldset disabled><my-field id=x></my-field></fieldset>")]
    public void AnUpgradeReportsADisabledField(string markup)
    {
        var page = CreatePage("");
        var body = page.Document.Body!;
        body.InnerHtml = markup;
        Assert.Equal("x constructed, x connected, x disabled", _recorder.FlushCalls());
        var template = (TemplateElement)page.Document.CreateElement(HtmlTag.Template);
        template.InnerHtml = markup;
        body.AppendChild(template.Contents.Clone(true));
        Assert.Equal("x constructed, x connected, x disabled", _recorder.FlushCalls());
    }

    [Fact]
    public void ADisabledFieldCannotHaveTheFocus()
    {
        var page = CreatePage("<my-field id=x tabindex=0 disabled></my-field>");
        var field = page.FindElement<HtmlElement>();
        field.Focus();
        Assert.NotSame(field, page.Document.FocusedElement);
        field.RemoveAttribute("disabled");
        field.Focus();
        Assert.Same(field, page.Document.FocusedElement);
    }

    [Fact]
    public void AResetReachesTheFieldsAtTheEnd()
    {
        var page = CreatePage("<form id=f><my-field id=x></my-field><output id=o>default</output><input type=reset id=i><button type=reset id=b></button></form>");
        _recorder.FlushCalls();
        var output = page.FindElement<OutputElement>("o");
        output.Value = "changed";
        var valueInCall = "";
        _recorder.Reaction = (_, _) => valueInCall = output.Value;
        page.FindElement<FormElement>("f").Reset();
        Assert.Equal("x reset", _recorder.FlushCalls());
        Assert.Equal("default", valueInCall);

        // After a click, the call comes a little later.
        page.FindElement<HtmlElement>("i").Click();
        page.FindElement<HtmlElement>("b").Click();
        Assert.Equal("", _recorder.FlushCalls());
        page.Document.Microtasks.Run();
        Assert.Equal("x reset, x reset", _recorder.FlushCalls());
    }

    [Fact]
    public void AFieldSubmitsItsValue()
    {
        var page = CreatePage("<form id=f><input name=a value=1><my-field id=x></my-field></form>");
        var form = page.FindElement<FormElement>("f");
        var field = page.FindElement<HtmlElement>();
        var internals = field.AttachInternals();
        internals.SetFormValue("2");
        Assert.Equal("a=1", GetEntries(form));
        field.SetAttribute("name", "");
        Assert.Equal("a=1", GetEntries(form));
        field.SetAttribute("name", "b");
        Assert.Equal("a=1 b=2", GetEntries(form));
        internals.SetFormValue(new HostFile("c.txt", "text/plain", ReadOnlyMemory<byte>.Empty));
        Assert.Equal("a=1 b=c.txt", GetEntries(form));

        // Each of several entries has a name of its own. Later changes of the list do not count.
        var data = new FormData();
        data.Append("c", "3");
        data.Append("d", "4");
        internals.SetFormValue(data);
        data.Append("e", "5");
        Assert.Equal("a=1 c=3 d=4", GetEntries(form));
        field.SetAttribute("disabled", "");
        Assert.Equal("a=1", GetEntries(form));
        field.RemoveAttribute("disabled");
        internals.SetFormValue(null);
        Assert.Equal("a=1", GetEntries(form));
        internals.SetFormValue(new FormData());
        Assert.Equal("a=1", GetEntries(form));
    }

    [Fact]
    public void AHostCanRestoreAState()
    {
        var page = CreatePage("<my-field id=x></my-field><div id=d></div>");
        var field = page.FindElement<HtmlElement>();
        Assert.Null(field.GetFormState());
        var internals = field.AttachInternals();
        internals.SetFormValue("value");
        Assert.Equal("value", field.GetFormState()!.Text);
        internals.SetFormValue("value", "state");
        var state = field.GetFormState()!;
        Assert.Equal("state", state.Text);
        _recorder.FlushCalls();
        field.RestoreFormState(state, FormRestoreReason.Restore);
        Assert.Equal("x restored(Restore)", _recorder.FlushCalls());
        Assert.Same(state, ((RecordingElement)field.CustomElement!).RestoredState);
        page.FindElement<HtmlElement>("d").RestoreFormState(state, FormRestoreReason.Autocomplete);
        Assert.Equal("", _recorder.FlushCalls());
    }

    [Fact]
    public void SomeFieldsAreNotChecked()
    {
        var page = CreatePage("""
            <my-field id=x></my-field><my-field disabled></my-field><my-field readonly></my-field>
            <datalist><my-field></my-field></datalist><fieldset disabled><my-field></my-field></fieldset>
            """);
        var results = page.Document.Body!.FindElementsByTagName("my-field").Select(field => ((HtmlElement)field).AttachInternals().WillValidate);
        Assert.Equal([true, false, false, false, false], results);
    }

    [Fact]
    public void AFieldDeclaresItsProblems()
    {
        var page = CreatePage("<form id=f><my-field id=x></my-field></form>");
        page.Record("invalid");
        var form = page.FindElement<FormElement>("f");
        var internals = page.FindElement<HtmlElement>().AttachInternals();
        Assert.Equal(ValidityProblems.None, internals.Validity);
        Assert.Equal("", internals.ValidationMessage);
        Assert.True(internals.CheckValidity());
        Assert.True(form.CheckValidity());

        internals.SetValidity(ValidityProblems.BadInput | ValidityProblems.TooLong, "one\r\ntwo");
        Assert.Equal(ValidityProblems.BadInput | ValidityProblems.TooLong, internals.Validity);
        Assert.Equal("one\ntwo", internals.ValidationMessage);
        Assert.False(internals.CheckValidity());
        Assert.False(form.CheckValidity());
        Assert.Equal("invalid x, invalid x", page.FlushEvents());
        Assert.Empty(page.Host.Requests);
        Assert.False(internals.ReportValidity());
        Assert.False(form.ReportValidity());
        Assert.Equal(["invalid x", "invalid x"], page.Host.Requests);

        Assert.Throws<ArgumentException>(() => internals.SetValidity(ValidityProblems.BadInput));
        internals.SetValidity(ValidityProblems.None, "not necessary");
        Assert.Equal("", internals.ValidationMessage);
        Assert.True(form.CheckValidity());
    }

    [Fact]
    public void AListenerCanHandleAProblem()
    {
        var page = CreatePage("<form id=f><my-field id=x></my-field></form>");
        var field = page.FindElement<HtmlElement>();
        var internals = field.AttachInternals();
        internals.SetValidity(ValidityProblems.CustomError, "one");
        field.AddEventListener("invalid", dispatchedEvent => dispatchedEvent.PreventDefault());
        Assert.False(internals.ReportValidity());
        Assert.False(page.FindElement<FormElement>("f").ReportValidity());
        Assert.Empty(page.Host.Requests);
    }

    [Fact]
    public void AMessageCanBelongToAPart()
    {
        var page = CreatePage("<my-field id=x><b id=c></b></my-field>");
        var field = page.FindElement<HtmlElement>();
        var internals = field.AttachInternals();
        var outside = Assert.Throws<DomException>(() => internals.SetValidity(ValidityProblems.BadInput, "one", page.Document.Body));
        Assert.Equal(DomErrorKind.NotFound, outside.Kind);
        Assert.Throws<DomException>(() => internals.SetValidity(ValidityProblems.BadInput, "one", field));

        internals.SetValidity(ValidityProblems.BadInput, "one", page.FindElement<HtmlElement>("c"));
        internals.ReportValidity();
        var shadowRoot = field.AttachShadow(new ShadowRootOptions(ShadowRootMode.Closed));
        shadowRoot.InnerHtml = "<i id=s></i>";
        Assert.Same(shadowRoot, internals.ShadowRoot);
        internals.SetValidity(ValidityProblems.BadInput, "two", (HtmlElement)shadowRoot.FirstElementChild!);
        internals.ReportValidity();
        Assert.Equal(["invalid x at c: one", "invalid x at s: two"], page.Host.Requests);
    }

    [Fact]
    public void AFieldHasLabels()
    {
        var page = CreatePage("<label id=a for=x></label><label id=b><my-field id=x></my-field></label><label id=c><my-element></my-element></label>");
        var field = page.FindElement<HtmlElement>();
        var labels = field.AttachInternals().Labels;
        Assert.Equal(["a", "b"], labels.Select(label => ((Element)label).Id));
        Assert.Same(field, page.FindElement<LabelElement>("a").Control);
        Assert.Null(page.FindElement<LabelElement>("c").Control);
        page.Record("click");
        page.FindElement<HtmlElement>("a").Click();
        Assert.Equal("click a, click x", page.FlushEvents());
    }

    [Fact]
    public void AnElementHasStates()
    {
        var page = CreatePage("<my-element id=x></my-element>");
        var states = page.FindElement<HtmlElement>().AttachInternals().States;
        var changeCount = page.Document.ChangeCount;
        Assert.True(states.Add("checked"));
        Assert.True(states.Add("open"));
        Assert.False(states.Add("checked"));
        Assert.Equal(["checked", "open"], states);
        Assert.Equal(2, states.Count);
        Assert.True(states.Contains("open"));
        Assert.True(states.Remove("checked"));
        Assert.False(states.Remove("checked"));
        states.Clear();
        states.Clear();
        Assert.Empty(states);
        Assert.Equal(changeCount + 4, page.Document.ChangeCount);
    }

    [Fact]
    public void AccessibilityPropertiesDoNotCreateAttributes()
    {
        var page = CreatePage("<my-element id=x></my-element><p id=p></p><p id=q></p>");
        var internals = page.FindElement<HtmlElement>().AttachInternals();
        Assert.Null(internals.Role);
        internals.Role = "button";
        internals.AriaLabel = "one";
        internals.AriaActiveDescendantElement = page.FindElement("p");
        internals.AriaLabelledByElements = [page.FindElement("p"), page.FindElement("q")];
        Assert.Equal("button", internals.Role);
        Assert.Equal("one", internals.AriaLabel);
        Assert.Same(page.FindElement("p"), internals.AriaActiveDescendantElement);
        Assert.Equal([page.FindElement("p"), page.FindElement("q")], internals.AriaLabelledByElements!.Value);
        Assert.Equal("""<my-element id="x"></my-element>""", page.FindElement().OuterHtml);
        internals.Role = null;
        internals.AriaActiveDescendantElement = null;
        internals.AriaLabelledByElements = null;
        Assert.Null(internals.Role);
        Assert.Null(internals.AriaActiveDescendantElement);
        Assert.Null(internals.AriaLabelledByElements);
    }

    private static void AssertNotSupported(Func<object?> action)
    {
        var error = Assert.Throws<DomException>(action);
        Assert.Equal(DomErrorKind.NotSupported, error.Kind);
    }

    private static void AssertNotSupported(Action action)
    {
        var error = Assert.Throws<DomException>(action);
        Assert.Equal(DomErrorKind.NotSupported, error.Kind);
    }

    private static string GetEntries(FormElement form)
    {
        var entries = new FormData(form).Select(entry => $"{entry.Name}={entry.Value}");
        return string.Join(" ", entries);
    }

    // Only the calls about the creation and the form.
    private string FlushFormCalls()
    {
        var calls = _recorder.FlushCalls().Split(", ").Where(call => !call.EndsWith("connected", StringComparison.Ordinal));
        return string.Join(", ", calls);
    }

    private Page CreatePage(string body)
    {
        var page = new Page(body);
        page.Document.CustomElementRegistry = _recorder.Registry;
        return page;
    }
}
