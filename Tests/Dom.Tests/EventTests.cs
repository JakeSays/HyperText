using System;
using System.Collections.Generic;
using System.Threading;
using HyperText.Dom.Events;
using Xunit;

namespace HyperText.Dom.Tests;

public sealed class EventTests
{
    private readonly Document _document = new();
    private readonly Element _outer;
    private readonly Element _inner;
    private readonly List<string> _calls = [];

    public EventTests()
    {
        _outer = _document.CreateElement("div");
        _inner = _document.CreateElement("b");
        _document.AppendChild(_outer);
        _outer.AppendChild(_inner);
    }

    [Fact]
    public void AnEventGoesDownAndBackUp()
    {
        Listen(_document, "document");
        Listen(_outer, "outer");
        Listen(_inner, "inner");
        Assert.True(_inner.DispatchEvent(CreateEvent()));
        Assert.Equal(
            [
                "document Capturing capture", "outer Capturing capture", "inner AtTarget capture",
                "inner AtTarget", "outer Bubbling", "document Bubbling",
            ],
            _calls);

        _calls.Clear();
        _inner.DispatchEvent(new Event("x"));
        Assert.Equal(["document Capturing capture", "outer Capturing capture", "inner AtTarget capture", "inner AtTarget"], _calls);
    }

    [Fact]
    public void AnEventKnowsItsTargets()
    {
        var text = _document.CreateText("a");
        _inner.AppendChild(text);
        Event? received = null;
        _outer.AddEventListener("x", current =>
        {
            received = current;
            Assert.Same(text, current.Target);
            Assert.Same(_outer, current.CurrentTarget);
            Assert.Equal<EventTarget>([text, _inner, _outer, _document], current.GetComposedPath());
        });
        var dispatched = CreateEvent();
        text.DispatchEvent(dispatched);
        Assert.Same(dispatched, received);
        Assert.Same(text, dispatched.Target);
        Assert.Null(dispatched.CurrentTarget);
        Assert.Equal(EventPhase.None, dispatched.Phase);
        Assert.Empty(dispatched.GetComposedPath());
        Assert.False(dispatched.IsTrusted);
        Assert.True(dispatched.TimeStamp >= TimeSpan.Zero);
    }

    [Fact]
    public void TheSameListenerIsAddedOnce()
    {
        void Listener(Event current)
        {
            _calls.Add(current.Type);
        }

        _inner.AddEventListener("x", Listener);
        _inner.AddEventListener("x", Listener, new EventListenerOptions(isOnce: true));
        _inner.AddEventListener("x", Listener, new EventListenerOptions(isCapture: true));
        _inner.DispatchEvent(CreateEvent());
        Assert.Equal(2, _calls.Count);

        _inner.RemoveEventListener("x", Listener);
        _inner.DispatchEvent(CreateEvent());
        Assert.Equal(3, _calls.Count);
        _inner.RemoveEventListener("x", Listener, true);
        _inner.RemoveEventListener("y", Listener);
        _inner.DispatchEvent(CreateEvent());
        Assert.Equal(3, _calls.Count);
    }

    [Fact]
    public void AListenerCanEndAfterOneEvent()
    {
        _inner.AddEventListener("x", current =>
        {
            _calls.Add("once");
            if (_calls.Count == 1)
            {
                // The listener is gone already, so this does not call it again.
                _inner.DispatchEvent(CreateEvent());
            }
        }, new EventListenerOptions(isOnce: true));
        _inner.DispatchEvent(CreateEvent());
        Assert.Single(_calls);
    }

    [Fact]
    public void ATokenRemovesAListener()
    {
        using var source = new CancellationTokenSource();
        var options = new EventListenerOptions(cancellationToken: source.Token);
        _inner.AddEventListener("x", _ => _calls.Add("a"), options);
        _inner.DispatchEvent(CreateEvent());
        source.Cancel();
        _inner.DispatchEvent(CreateEvent());
        _inner.AddEventListener("x", _ => _calls.Add("b"), options);
        _inner.DispatchEvent(CreateEvent());
        Assert.Equal(["a"], _calls);
    }

    [Fact]
    public void ListenersCanChangeTheList()
    {
        void Second(Event current)
        {
            _calls.Add("second");
        }

        _inner.AddEventListener("x", _ =>
        {
            _calls.Add("first");
            _inner.RemoveEventListener("x", Second);
            _inner.AddEventListener("x", _ => _calls.Add("new"));
        });
        _inner.AddEventListener("x", Second);
        _inner.DispatchEvent(CreateEvent());
        Assert.Equal(["first"], _calls);
    }

    [Fact]
    public void TheTreeCanChangeDuringTheDispatch()
    {
        Listen(_document, "document");
        _inner.AddEventListener("x", _ => _outer.Remove());
        _inner.DispatchEvent(CreateEvent());
        Assert.Equal(["document Capturing capture", "document Bubbling"], _calls);
    }

    [Fact]
    public void AListenerCanStopTheEvent()
    {
        _inner.AddEventListener("x", current =>
        {
            _calls.Add("first");
            current.StopPropagation();
        });
        _inner.AddEventListener("x", _ => _calls.Add("second"));
        Listen(_outer, "outer");
        var stopped = CreateEvent();
        _inner.DispatchEvent(stopped);
        Assert.Equal(["outer Capturing capture", "first", "second"], _calls);

        // The next dispatch starts again from the beginning.
        Assert.False(stopped.IsPropagationStopped);

        _calls.Clear();
        _document.AddEventListener("x", current =>
        {
            Assert.False(current.IsPropagationStopped);
            current.StopImmediatePropagation();
            Assert.True(current.IsPropagationStopped);
        }, new EventListenerOptions(isCapture: true));
        _document.AddEventListener("x", _ => _calls.Add("other"), new EventListenerOptions(isCapture: true));
        _inner.DispatchEvent(CreateEvent());
        Assert.Empty(_calls);
    }

    [Fact]
    public void OnlyACancelableEventCanBePrevented()
    {
        _inner.AddEventListener("x", current => current.PreventDefault());
        Assert.True(_inner.DispatchEvent(CreateEvent()));
        var cancelable = new Event("x", new EventOptions
        {
            IsCancelable = true,
        });
        Assert.False(_inner.DispatchEvent(cancelable));
        Assert.True(cancelable.IsDefaultPrevented);
    }

    [Theory]
    [InlineData(null, "x", false, true)]
    [InlineData(true, "x", false, false)]
    [InlineData(null, "wheel", false, true)]
    [InlineData(null, "wheel", true, false)]
    [InlineData(false, "wheel", true, true)]
    [InlineData(null, "touchmove", true, false)]
    public void APassiveListenerCannotPreventAnything(bool? isPassive, string type, bool usesDocument, bool isPrevented)
    {
        EventTarget target = usesDocument
            ? _document
            : _inner;
        target.AddEventListener(type, current => current.PreventDefault(), new EventListenerOptions(isPassive: isPassive));
        var cancelable = new Event(type, new EventOptions
        {
            IsCancelable = true,
        });
        Assert.Equal(!isPrevented, target.DispatchEvent(cancelable));
    }

    [Fact]
    public void AnErrorDoesNotStopTheOtherListeners()
    {
        _inner.AddEventListener("x", _ => throw new InvalidOperationException("first"));
        _inner.AddEventListener("x", _ => throw new InvalidOperationException("second"));
        Listen(_outer, "outer");
        var failing = CreateEvent();
        Assert.Equal("first", Assert.Throws<InvalidOperationException>(() => _inner.DispatchEvent(failing)).Message);
        Assert.Equal(2, _calls.Count);
        Assert.Equal(EventPhase.None, failing.Phase);

        var errors = new List<string>();
        _document.Microtasks.ErrorHandler = error => errors.Add(error.Message);
        Assert.True(_inner.DispatchEvent(failing));
        Assert.Equal(["first", "second"], errors);
    }

    [Fact]
    public void AnEventIsDispatchedOnceAtATime()
    {
        _inner.AddEventListener("x", current =>
        {
            Assert.Equal(DomErrorKind.InvalidState, Assert.Throws<DomException>(() => _outer.DispatchEvent(current)).Kind);
            current.Initialize("y");
            Assert.Equal("x", current.Type);
        });
        _inner.DispatchEvent(CreateEvent());
    }

    [Fact]
    public void ATargetDoesNotHaveToBeANode()
    {
        var target = new EventTarget();
        target.AddEventListener("x", current =>
        {
            Assert.Same(target, current.Target);
            _calls.Add("x");
        });
        Assert.True(target.DispatchEvent(CreateEvent()));
        Assert.Single(_calls);
        target.AddEventListener("x", _ => throw new InvalidOperationException());
        Assert.Throws<InvalidOperationException>(() => target.DispatchEvent(CreateEvent()));
    }

    [Fact]
    public void OldNamesOfAnimationEventsStillWork()
    {
        _inner.AddEventListener("webkitAnimationEnd", current => _calls.Add(current.Type));
        _outer.AddEventListener("webkitAnimationEnd", current => _calls.Add($"outer {current.Type}"));
        _outer.AddEventListener("animationend", current => _calls.Add($"outer {current.Type}"));
        var options = new AnimationEventOptions
        {
            Bubbles = true,
            AnimationName = "a",
        };
        _inner.DispatchTrustedEvent(new AnimationEvent("animationend", options));
        Assert.Equal(["webkitAnimationEnd", "outer animationend"], _calls);

        _calls.Clear();
        _inner.DispatchEvent(new AnimationEvent("animationend", options));
        Assert.Equal(["outer animationend"], _calls);
    }

    [Fact]
    public void OldCodeCreatesEventsInTwoSteps()
    {
        var created = _document.CreateEvent("HTMLEvents");
        Assert.Equal("", created.Type);
        Assert.Equal(DomErrorKind.InvalidState, Assert.Throws<DomException>(() => _inner.DispatchEvent(created)).Kind);
        created.Initialize("x", new EventOptions
        {
            Bubbles = true,
            IsCancelable = true,
        });
        Listen(_outer, "outer");
        _inner.DispatchEvent(created);
        Assert.Equal(2, _calls.Count);

        Assert.IsType<MouseEvent>(_document.CreateEvent("mouseevents"));
        Assert.IsType<UiEvent>(_document.CreateEvent("UIEvent"));
        Assert.Equal(DomErrorKind.NotSupported, Assert.Throws<DomException>(() => _document.CreateEvent("x")).Kind);
    }

    [Fact]
    public void AChangedEventKeepsValuesThatAreNotMentioned()
    {
        var mouse = new MouseEvent("click", new MouseEventOptions
        {
            ClientX = 3,
            Button = EventButton.Secondary,
            Modifiers = EventModifiers.Shift | EventModifiers.CapsLock,
            Detail = 2,
            RelatedTarget = _outer,
        });
        Assert.Equal(3, mouse.ClientX);
        Assert.Equal(2, mouse.Detail);
        Assert.True(mouse.IsShiftPressed);
        Assert.False(mouse.IsAltPressed);
        Assert.True(mouse.GetModifierState("CapsLock"));
        Assert.False(mouse.GetModifierState("x"));

        mouse.Initialize("a", new EventOptions());
        Assert.Equal(EventButton.Secondary, mouse.Button);
        Assert.Same(_outer, mouse.RelatedTarget);
        mouse.Initialize("a", new MouseEventOptions());
        Assert.Equal(EventButton.Main, mouse.Button);
        Assert.Equal(0, mouse.Detail);
        Assert.Null(mouse.RelatedTarget);
        Assert.Equal(EventModifiers.None, mouse.Modifiers);
    }

    [Theory]
    [InlineData(0, 0, 90, 0)]
    [InlineData(0, 45, 45, 90)]
    [InlineData(0, -45, 45, 270)]
    [InlineData(45, 0, 45, 0)]
    [InlineData(-45, 0, 45, 180)]
    [InlineData(90, 0, 0, 0)]
    [InlineData(0, 90, 0, 90)]
    [InlineData(-90, 0, 0, 180)]
    [InlineData(0, -90, 0, 270)]
    [InlineData(45, 45, 35.2644, 45)]
    [InlineData(-45, -45, 35.2644, 225)]
    public void ThePenHasTwoFormsOfItsDirection(int tiltX, int tiltY, double altitude, double azimuth)
    {
        const double DegreesPerRadian = 180 / Math.PI;
        var tilted = new PointerEvent("x", new PointerEventOptions
        {
            TiltX = tiltX,
            TiltY = tiltY,
        });
        Assert.Equal(altitude, tilted.AltitudeAngle * DegreesPerRadian, 3);
        Assert.Equal(azimuth, tilted.AzimuthAngle * DegreesPerRadian, 3);

        var angled = new PointerEvent("x", new PointerEventOptions
        {
            AltitudeAngle = tilted.AltitudeAngle,
            AzimuthAngle = tilted.AzimuthAngle,
        });
        Assert.Equal(tiltX, angled.TiltX);
        Assert.Equal(tiltY, angled.TiltY);
    }

    [Fact]
    public void ADeepTreeIsNotAProblem()
    {
        const int Depth = 200_000;
        ContainerNode node = _inner;
        for (var i = 0; i < Depth; i++)
        {
            node = node.AppendChild(_document.CreateElement("i"));
        }

        var count = 0;
        _document.AddEventListener("x", current => count = current.GetComposedPath().Length);
        node.DispatchEvent(CreateEvent());
        Assert.Equal(Depth + 3, count);
    }

    private static Event CreateEvent()
    {
        return new Event("x", new EventOptions
        {
            Bubbles = true,
        });
    }

    private void Listen(EventTarget target, string name)
    {
        target.AddEventListener("x", current => _calls.Add($"{name} {current.Phase}"));
        target.AddEventListener("x", current => _calls.Add($"{name} {current.Phase} capture"), new EventListenerOptions(isCapture: true));
    }
}
