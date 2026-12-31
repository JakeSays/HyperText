using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using HyperText.Dom.Events;
using Xunit;

namespace HyperText.Dom.Tests;

// Each node has an ID, and the shadow tree of "host" is: #root(p.box(slot.slot) b.inner). The host
// contains i.child.
public sealed class ShadowEventTests
{
    private readonly Document _document = new();
    private readonly Element _outer;
    private readonly Element _host;
    private readonly Element _child;
    private readonly Element _box;
    private readonly Element _slot;
    private readonly Element _inner;
    private readonly List<string> _calls = [];

    public ShadowEventTests()
    {
        _outer = Create("div", "outer");
        _host = Create("div", "host");
        _child = Create("i", "child");
        _box = Create("p", "box");
        _slot = Create("slot", "slot");
        _inner = Create("b", "inner");
        _document.AppendChild(_outer);
        _outer.AppendChild(_host);
        _host.AppendChild(_child);
        _box.AppendChild(_slot);
    }

    [Theory]
    [InlineData(ShadowRootMode.Open)]
    [InlineData(ShadowRootMode.Closed)]
    public void TheOutsideSeesTheHost(ShadowRootMode mode)
    {
        AttachShadow(mode);
        ListenEverywhere();
        var composed = CreateEvent(true);
        _inner.DispatchEvent(composed);
        Assert.Equal(
            [
                "document Capturing host", "outer Capturing host", "host AtTarget host", "#root Capturing inner", "inner AtTarget inner",
                "inner AtTarget inner", "#root Bubbling inner", "host AtTarget host", "outer Bubbling host", "document Bubbling host",
            ],
            _calls);
        Assert.Same(_host, composed.Target);
    }

    [Fact]
    public void AnOrdinaryEventStaysInside()
    {
        AttachShadow(ShadowRootMode.Open);
        ListenEverywhere();
        var inside = CreateEvent(false);
        _inner.DispatchEvent(inside);
        Assert.Equal(["#root Capturing inner", "inner AtTarget inner", "inner AtTarget inner", "#root Bubbling inner"], _calls);

        // Nobody can get hold of the inside later.
        Assert.Null(inside.Target);
    }

    [Fact]
    public void AnEventOfAnAssignedNodeVisitsTheSlot()
    {
        AttachShadow(ShadowRootMode.Open);
        ListenEverywhere();
        _child.DispatchEvent(CreateEvent(false));
        Assert.Equal(
            [
                "child AtTarget child", "slot Bubbling child", "box Bubbling child", "#root Bubbling child", "host Bubbling child",
                "outer Bubbling child", "document Bubbling child",
            ],
            _calls[7..]);
    }

    [Theory]
    [InlineData(ShadowRootMode.Open, "child slot box #root host outer document", "child slot box #root host outer document")]
    [InlineData(ShadowRootMode.Closed, "child host outer document", "child slot box #root host outer document")]
    public void APathHidesClosedTrees(ShadowRootMode mode, string outsidePath, string insidePath)
    {
        AttachShadow(mode);
        var paths = new Dictionary<EventTarget, string>();
        foreach (var target in GetTargets())
        {
            target.AddEventListener("x", current => paths[target] = Describe(current.GetComposedPath()));
        }

        _child.DispatchEvent(CreateEvent(true));
        Assert.Equal(outsidePath, paths[_child]);
        Assert.Equal(outsidePath, paths[_document]);
        Assert.Equal(insidePath, paths[_slot]);
        Assert.Equal(insidePath, paths[_host.ShadowRoot!]);

        _inner.DispatchEvent(CreateEvent(true));
        Assert.Equal("inner #root host outer document", paths[_inner]);
        var outerPath = mode is ShadowRootMode.Closed
            ? "host outer document"
            : "inner #root host outer document";
        Assert.Equal(outerPath, paths[_outer]);
    }

    [Fact]
    public void ARelatedTargetIsAdjusted()
    {
        AttachShadow(ShadowRootMode.Open);
        foreach (var target in GetTargets())
        {
            target.AddEventListener("x", current => _calls.Add($"{Describe(target)} {Describe(((MouseEvent)current).RelatedTarget)}"));
        }

        // The pointer moves between two nodes of the shadow tree, so it does not leave the host.
        _inner.DispatchEvent(CreateMouseEvent(_box));
        Assert.Equal(["inner box", "#root box"], _calls);

        // From the outside, a move into the shadow tree goes to the host.
        _calls.Clear();
        _outer.DispatchEvent(CreateMouseEvent(_inner));
        Assert.Equal(["outer host", "document host"], _calls);

        // This move does not concern the host at all.
        _calls.Clear();
        Assert.True(_host.DispatchEvent(CreateMouseEvent(_inner)));
        Assert.Empty(_calls);

        _calls.Clear();
        _host.DispatchEvent(CreateMouseEvent(_host));
        Assert.Equal(["host host", "outer host", "document host"], _calls);

        // In the tree of the slot, the related node keeps its identity.
        _calls.Clear();
        _child.DispatchEvent(CreateMouseEvent(_inner));
        Assert.Equal(["child host", "slot inner", "box inner", "#root inner", "host host", "outer host", "document host"], _calls);
    }

    [Fact]
    public void TheTargetsOfFingersAreAdjusted()
    {
        AttachShadow(ShadowRootMode.Open);
        foreach (var target in GetTargets())
        {
            target.AddEventListener("x", current =>
            {
                var touch = (TouchEvent)current;
                _calls.Add($"{Describe(target)} {Describe(touch.Touches[0].Target)} {Describe(touch.ChangedTouches[0].Target)} {touch.TargetTouches.Length}");
            });
        }

        var options = new TouchEventOptions
        {
            Bubbles = true,
            IsComposed = true,
            Touches = [new Touch(1, _inner)],
            ChangedTouches = [new Touch(1, _child)],
        };
        var touched = new TouchEvent("x", options);
        _inner.DispatchEvent(touched);
        Assert.Equal(["inner inner child 0", "#root inner child 0", "host host child 0", "outer host child 0", "document host child 0"], _calls);
        Assert.Equal(1, touched.Touches[0].Identifier);
    }

    [Fact]
    public void ManyNestedShadowTreesAreNotAProblem()
    {
        const int Depth = 20_000;
        var otherHost = _outer.AppendChild(_document.CreateElement("div"));
        var target = AttachNested(_host, Depth);
        var relatedTarget = AttachNested(otherHost, Depth);
        var count = 0;
        target.AddEventListener("x", current => count = current.GetComposedPath().Length);
        _document.AddEventListener("x", current =>
        {
            Assert.Same(_host, current.Target);
            Assert.Same(otherHost, ((MouseEvent)current).RelatedTarget);
        });
        target.DispatchEvent(CreateMouseEvent(relatedTarget));
        Assert.Equal((2 * Depth) + 3, count);

        // Two nodes in the same tree: the event does not leave it.
        target.DispatchEvent(CreateMouseEvent(target.Parent!));
        Assert.Equal(2, count);
    }

    private static Event CreateEvent(bool isComposed)
    {
        return new Event("x", new EventOptions
        {
            Bubbles = true,
            IsComposed = isComposed,
        });
    }

    private static MouseEvent CreateMouseEvent(EventTarget relatedTarget)
    {
        return new MouseEvent("x", new MouseEventOptions
        {
            Bubbles = true,
            IsComposed = true,
            RelatedTarget = relatedTarget,
        });
    }

    private static string Describe(ImmutableArray<EventTarget> path)
    {
        return string.Join(' ', path.Select(Describe));
    }

    private static string Describe(EventTarget? target)
    {
        return target switch
        {
            null => "none",
            Element element => element.Id,
            ShadowRoot => "#root",
            Document => "document",
            _ => throw new ArgumentOutOfRangeException(nameof(target), target, "The target is not a part of the sample."),
        };
    }

    // The result is in the innermost shadow tree.
    private Element AttachNested(Element host, int depth)
    {
        for (var i = 0; i < depth; i++)
        {
            var root = host.AttachShadow(new ShadowRootOptions(ShadowRootMode.Closed));
            host = root.AppendChild(_document.CreateElement("div"));
        }

        return host;
    }

    private Element Create(string tag, string id)
    {
        var element = _document.CreateElement(tag);
        element.Id = id;
        return element;
    }

    private void AttachShadow(ShadowRootMode mode)
    {
        _host.AttachShadow(new ShadowRootOptions(mode)).Append(_box, _inner);
    }

    private EventTarget[] GetTargets()
    {
        return [_document, _outer, _host, _host.ShadowRoot!, _box, _slot, _inner, _child];
    }

    private void ListenEverywhere()
    {
        foreach (var target in GetTargets())
        {
            void Listener(Event current)
            {
                _calls.Add($"{Describe(target)} {current.Phase} {Describe(current.Target)}");
            }

            target.AddEventListener("x", Listener);
            target.AddEventListener("x", Listener, new EventListenerOptions(isCapture: true));
        }
    }
}
