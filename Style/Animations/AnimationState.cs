using System.Collections.Generic;

namespace HyperText.Style.Animations;

// The animations and transitions of an element or of a part of it
internal sealed class AnimationState
{
    // The transitions before the last update
    private Dictionary<PropertyKey, RunningTransition> _earlierTransitions = [];

    // In the order of the property "animation-name". A later one changes the result of an earlier
    // one.
    public List<RunningAnimation> Animations { get; } = [];

    public Dictionary<PropertyKey, RunningTransition> Transitions { get; private set; } = [];

    // The result of the last update, and its time
    public AnimationEffects? Effects { get; set; }

    public double Time { get; set; }

    // When the effects change again. It is null if they stay as they are.
    public double? NextTime { get; set; }

    // Whether the last layout has changed the position of a timeline, or started an animation.
    public bool HasNewPosition { get; set; }

    public bool DependsOnLayout
    {
        get
        {
            foreach (var animation in Animations)
            {
                if (animation.DependsOnLayout)
                {
                    return true;
                }
            }

            return false;
        }
    }

    public bool IsEmpty => Animations.Count == 0 && Transitions.Count == 0;

    // Prepares an update. Another one for the same frame replaces the one before it.
    public void Start(bool isRepeated)
    {
        if (isRepeated)
        {
            Transitions = new Dictionary<PropertyKey, RunningTransition>(_earlierTransitions);
        }
        else
        {
            _earlierTransitions = new Dictionary<PropertyKey, RunningTransition>(Transitions);
        }
    }
}
