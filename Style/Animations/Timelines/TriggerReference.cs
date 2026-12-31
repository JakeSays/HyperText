using System;
using HyperText.Css;
using HyperText.Css.Values;

namespace HyperText.Style.Animations.Timelines;

// An item of the property "animation-trigger": the name of a trigger, and what it does with the
// animation
internal sealed class TriggerReference : IEquatable<TriggerReference>
{
    public string Name { get; }

    // What the trigger does when its element comes into view, for example "play-forwards"
    public CssValueKeyword FirstAction { get; }

    // What the trigger does when its element is not visible anymore
    public CssValueKeyword SecondAction { get; }

    // Whether an animation that waits for the trigger ends up at its end
    public bool PlaysToEnd => FirstAction is CssValueKeyword.Play
        or CssValueKeyword.PlayOnce
        or CssValueKeyword.PlayForwards
        or CssValueKeyword.PlayAlternate
        or CssValueKeyword.PlayPause
        or CssValueKeyword.Replay;

    private TriggerReference(string name, CssValueKeyword firstAction, CssValueKeyword secondAction)
    {
        Name = name;
        FirstAction = firstAction;
        SecondAction = secondAction;
    }

    // The result is null for the word "none" and for the initial value, which is null.
    public static TriggerReference? Create(CssValue? value)
    {
        return value switch
        {
            CssListValue { Values: [CssIdentifierValue name, CssKeywordValue first] } => new(name.Name, first.Keyword, CssValueKeyword.None),
            CssListValue { Values: [CssIdentifierValue name, CssKeywordValue first, CssKeywordValue second] } => new(name.Name, first.Keyword, second.Keyword),
            _ => null,
        };
    }

    public bool Equals(TriggerReference? other)
    {
        return other is not null
            && Name == other.Name
            && FirstAction == other.FirstAction
            && SecondAction == other.SecondAction;
    }

    public override bool Equals(object? obj)
    {
        return Equals(obj as TriggerReference);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Name, FirstAction, SecondAction);
    }
}
