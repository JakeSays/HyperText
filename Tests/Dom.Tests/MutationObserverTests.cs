using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace HyperText.Dom.Tests;

public sealed class MutationObserverTests
{
    private readonly TreeSample _sample = new("div(p('a') b i)");
    private readonly List<MutationRecord> _records = [];
    private readonly MutationObserver _observer;

    private Element Root => (Element)_sample.Root;

    public MutationObserverTests()
    {
        _observer = new MutationObserver((records, _) => _records.AddRange(records));
    }

    [Fact]
    public void ReportsWaitForTheQueue()
    {
        _observer.Observe(Root, new MutationObserverOptions(observesChildren: true));
        var bold = _sample.Find(HtmlTag.B);
        bold.Remove();
        Root.Append("x", _sample.Document.CreateElement("u"));
        Assert.Empty(_records);
        _sample.Document.Microtasks.Run();
        Assert.Equal(2, _records.Count);

        var removal = _records[0];
        Assert.Equal(MutationKind.ChildList, removal.Kind);
        Assert.Same(Root, removal.Target);
        Assert.Equal([bold], removal.RemovedNodes);
        Assert.Empty(removal.AddedNodes);
        Assert.Same(_sample.Find(HtmlTag.P), removal.PreviousSibling);
        Assert.Same(_sample.Find(HtmlTag.I), removal.NextSibling);

        var insertion = _records[1];
        Assert.Equal(2, insertion.AddedNodes.Length);
        Assert.Same(_sample.Find(HtmlTag.I), insertion.PreviousSibling);
        Assert.Null(insertion.NextSibling);

        _sample.Document.Microtasks.Run();
        Assert.Equal(2, _records.Count);
    }

    [Fact]
    public void OneRecordDescribesAReplacement()
    {
        _observer.Observe(Root, new MutationObserverOptions(observesChildren: true));
        var bold = _sample.Find(HtmlTag.B);
        bold.ReplaceWith("1", "2");
        Root.ReplaceChildren("3");
        var records = _observer.TakeRecords();
        Assert.Equal(2, records.Length);
        Assert.Equal([bold], records[0].RemovedNodes);
        Assert.Equal(2, records[0].AddedNodes.Length);
        Assert.Equal(4, records[1].RemovedNodes.Length);
        Assert.Single(records[1].AddedNodes);
        Assert.Null(records[1].PreviousSibling);

        _sample.Document.Microtasks.Run();
        Assert.Empty(_records);
    }

    [Fact]
    public void OnlyTheRequestedChangesAreReported()
    {
        _observer.Observe(Root, new MutationObserverOptions(attributeFilter: ["class"], keepsAttributeValues: true));
        Root.Id = "a";
        Root.ClassName = "b";
        Root.ClassName = "c";
        Root.FirstChild!.Remove();
        _sample.Find(HtmlTag.B).ClassName = "d";
        Assert.Equal([null, "b"], _observer.TakeRecords().Select(record => record.OldValue));

        // The new options replace the former ones.
        _observer.Observe(Root, new MutationObserverOptions(observesAttributes: true, observesSubtree: true));
        Root.ClassName = "e";
        _sample.Find(HtmlTag.B).ClassName = "f";
        var records = _observer.TakeRecords();
        Assert.Equal([null, null], records.Select(record => record.OldValue));
        Assert.Equal("class", records[0].AttributeName!.LocalName);
    }

    [Fact]
    public void TextChangesContainTheOldText()
    {
        _observer.Observe(Root, new MutationObserverOptions(keepsText: true, observesSubtree: true));
        var text = (Text)_sample.Find(HtmlTag.P).FirstChild!;
        text.AppendText("b");
        text.Data = "c";
        Assert.Equal(["a", "ab"], _observer.TakeRecords().Select(record => record.OldValue));
    }

    [Fact]
    public void ARemovedNodeIsObservedUntilTheNextReport()
    {
        _observer.Observe(Root, new MutationObserverOptions(observesAttributes: true, observesSubtree: true));
        var paragraph = _sample.Find(HtmlTag.P);
        paragraph.Remove();
        paragraph.Id = "a";
        _sample.Document.Microtasks.Run();
        Assert.Single(_records);
        paragraph.Id = "b";
        _sample.Document.Microtasks.Run();
        Assert.Single(_records);
    }

    [Fact]
    public void ADisconnectedObserverIsSilent()
    {
        _observer.Observe(Root, new MutationObserverOptions(observesAttributes: true));
        Root.Id = "a";
        _observer.Disconnect();
        Root.Id = "b";
        _sample.Document.Microtasks.Run();
        Assert.Empty(_records);
    }

    [Fact]
    public void ACallbackCanChangeTheTree()
    {
        var count = 0;
        var observer = new MutationObserver((_, _) =>
        {
            count++;
            if (count < 3)
            {
                Root.Append("x");
            }
        });
        observer.Observe(Root, new MutationObserverOptions(observesChildren: true));
        Root.Append("x");
        _sample.Document.Microtasks.Run();
        Assert.Equal(3, count);
        Assert.True(_sample.Document.Microtasks.IsEmpty);
    }

    [Fact]
    public void ARemovedNodeIsForgottenEvenWithoutARecord()
    {
        _observer.Observe(Root, new MutationObserverOptions(observesAttributes: true, observesSubtree: true));
        var paragraph = _sample.Find(HtmlTag.P);
        paragraph.Remove();
        _sample.Document.Microtasks.Run();
        paragraph.Id = "a";
        _sample.Document.Microtasks.Run();
        Assert.Empty(_records);
    }

    [Fact]
    public void ObserversReportInTheOrderOfTheirCreation()
    {
        var calls = new List<string>();
        var first = new MutationObserver((_, _) => calls.Add("first"));
        var second = new MutationObserver((_, _) => calls.Add("second"));
        first.Observe(Root, new MutationObserverOptions(observesChildren: true));
        second.Observe(Root, new MutationObserverOptions(observesAttributes: true));
        Root.Id = "a";
        Root.Append("x");
        Root.Id = "b";
        _sample.Document.Microtasks.Run();
        Assert.Equal(["first", "second"], calls);
    }

    [Fact]
    public void AnErrorDoesNotStopTheOtherObservers()
    {
        var failing = new MutationObserver((_, _) => throw new InvalidOperationException("first"));
        var isCalled = false;
        var other = new MutationObserver((_, _) => isCalled = true);
        failing.Observe(Root, new MutationObserverOptions(observesAttributes: true));
        other.Observe(Root, new MutationObserverOptions(observesAttributes: true));
        Root.Id = "a";
        Assert.Equal("first", Assert.Throws<InvalidOperationException>(_sample.Document.Microtasks.Run).Message);
        Assert.True(isCalled);
    }

    [Fact]
    public void AnErrorDoesNotStopTheOtherTasks()
    {
        var queue = _sample.Document.Microtasks;
        var isDone = false;
        queue.Enqueue(() => throw new InvalidOperationException("first"));
        queue.Enqueue(() => isDone = true);
        Assert.Equal("first", Assert.Throws<InvalidOperationException>(queue.Run).Message);
        Assert.True(isDone);

        var errors = new List<Exception>();
        queue.ErrorHandler = errors.Add;
        queue.Enqueue(() => throw new InvalidOperationException("second"));
        queue.Run();
        Assert.Equal("second", Assert.Single(errors).Message);
    }

    [Fact]
    public void OptionsMustMakeSense()
    {
        CheckError(() => new MutationObserverOptions());
        CheckError(() => new MutationObserverOptions(observesSubtree: true));
        CheckError(() => new MutationObserverOptions(observesChildren: true, observesAttributes: false, keepsAttributeValues: true));
        CheckError(() => new MutationObserverOptions(observesChildren: true, observesAttributes: false, attributeFilter: []));
        CheckError(() => new MutationObserverOptions(observesChildren: true, observesText: false, keepsText: true));
    }

    private static void CheckError(Func<MutationObserverOptions> create)
    {
        Assert.Equal(DomErrorKind.InvalidModification, Assert.Throws<DomException>(create).Kind);
    }
}
