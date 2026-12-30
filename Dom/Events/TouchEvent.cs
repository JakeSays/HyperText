using System;
using System.Collections.Immutable;

namespace HyperText.Dom.Events;

/// <summary>Fingers touched the screen, moved, or left it.</summary>
public class TouchEvent : InputDeviceEvent
{
    /// <summary>All fingers on the screen.</summary>
    public ImmutableArray<Touch> Touches { get; private set; }

    /// <summary>The fingers that started at the target of the event.</summary>
    public ImmutableArray<Touch> TargetTouches { get; private set; }

    /// <summary>The fingers that the event is about.</summary>
    public ImmutableArray<Touch> ChangedTouches { get; private set; }

    // The targets of the three lists, one after another.
    internal override ImmutableArray<EventTarget> TouchTargets
    {
        get
        {
            var targets = ImmutableArray.CreateBuilder<EventTarget>(Touches.Length + TargetTouches.Length + ChangedTouches.Length);
            ReadOnlySpan<ImmutableArray<Touch>> lists = [Touches, TargetTouches, ChangedTouches];
            foreach (var list in lists)
            {
                foreach (var touch in list)
                {
                    targets.Add(touch.Target);
                }
            }

            return targets.MoveToImmutable();
        }
    }

    /// <summary>Creates an event.</summary>
    /// <param name="type">The type.</param>
    /// <param name="options">The other properties, or null for the default values.</param>
    public TouchEvent(string type, TouchEventOptions? options = null)
        : base(type, options)
    {
        SetOwnValues(options ?? new TouchEventOptions());
    }

    internal override void SetTouchTargets(ImmutableArray<EventTarget> targets)
    {
        if (targets.IsEmpty)
        {
            Touches = [];
            TargetTouches = [];
            ChangedTouches = [];
            return;
        }

        var remaining = targets.AsSpan();
        Touches = ReplaceTargets(Touches, remaining);
        remaining = remaining[Touches.Length..];
        TargetTouches = ReplaceTargets(TargetTouches, remaining);
        remaining = remaining[TargetTouches.Length..];
        ChangedTouches = ReplaceTargets(ChangedTouches, remaining);
    }

    private protected override void SetValues(EventOptions options)
    {
        base.SetValues(options);
        if (options is TouchEventOptions values)
        {
            SetOwnValues(values);
        }
    }

    private static ImmutableArray<Touch> ReplaceTargets(ImmutableArray<Touch> touches, ReadOnlySpan<EventTarget> targets)
    {
        var changed = ImmutableArray.CreateBuilder<Touch>(touches.Length);
        for (var i = 0; i < touches.Length; i++)
        {
            changed.Add(touches[i].ReplaceTarget(targets[i]));
        }

        return changed.MoveToImmutable();
    }

    private void SetOwnValues(TouchEventOptions options)
    {
        Touches = options.Touches;
        TargetTouches = options.TargetTouches;
        ChangedTouches = options.ChangedTouches;
    }
}
