using System;
using HyperText.Css;
using HyperText.Css.Values;
using HyperText.Style.Values;

namespace HyperText.Style.Animations.Timelines;

// An item of the property "animation-timeline" or "timeline-trigger-source": a name, or one of the
// functions "scroll()" and "view()"
internal sealed class TimelineReference : IEquatable<TimelineReference>
{
    // The name that an element around the animated one defines, or null
    public string? Name { get; }

    // The meaning of the function, or that of the word "none". It does not matter if there is a
    // name.
    public TimelineKind Kind { get; }

    public CssValueKeyword Axis { get; }

    public StyleLength InsetStart { get; }

    public StyleLength InsetEnd { get; }

    private TimelineReference(string? name, TimelineKind kind, CssValueKeyword axis, StyleLength insetStart, StyleLength insetEnd)
    {
        Name = name;
        Kind = kind;
        Axis = axis;
        InsetStart = insetStart;
        InsetEnd = insetEnd;
    }

    // The value is null for the initial one. The result is null if the animation follows the clock.
    public static TimelineReference? Create(CssValue? value)
    {
        return value switch
        {
            CssIdentifierValue identifier => CreateForName(identifier.Name),
            CssKeywordValue { Keyword: CssValueKeyword.None } => CreateForName(null),
            CssFunctionValue { Name: CssValueKeyword.Scroll } function => CreateForFunction(function, TimelineKind.Nearest),
            CssFunctionValue { Name: CssValueKeyword.View } function => CreateForFunction(function, TimelineKind.View),
            _ => null,
        };
    }

    // The timeline for an element. The name has to be resolved before.
    public ScrollTimeline CreateTimeline(StyleTarget target)
    {
        return Kind is TimelineKind.Missing
            ? ScrollTimeline.Missing
            : new ScrollTimeline(Kind, target, Axis, InsetStart, InsetEnd);
    }

    public bool Equals(TimelineReference? other)
    {
        return other is not null
            && Name == other.Name
            && Kind == other.Kind
            && Axis == other.Axis
            && InsetStart == other.InsetStart
            && InsetEnd == other.InsetEnd;
    }

    public override bool Equals(object? obj)
    {
        return Equals(obj as TimelineReference);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Name, Kind, Axis, InsetStart, InsetEnd);
    }

    // The name is null for the word "none".
    private static TimelineReference CreateForName(string? name)
    {
        return new TimelineReference(name, TimelineKind.Missing, CssValueKeyword.Block, StyleLength.Auto, StyleLength.Auto);
    }

    // The parser leaves out the arguments that have their usual value.
    private static TimelineReference CreateForFunction(CssFunctionValue function, TimelineKind kind)
    {
        var axis = CssValueKeyword.Block;
        var insetStart = StyleLength.Auto;
        var insetEnd = StyleLength.Auto;
        foreach (var argument in function.Arguments)
        {
            switch (argument)
            {
                case CssKeywordValue { Keyword: CssValueKeyword.Root }:
                    kind = TimelineKind.Root;
                    break;
                case CssKeywordValue { Keyword: CssValueKeyword.Self }:
                    kind = TimelineKind.Self;
                    break;
                case CssKeywordValue word:
                    axis = word.Keyword;
                    break;
                case CssPairValue inset:
                    insetStart = StyleLength.Create(inset.First);
                    insetEnd = StyleLength.Create(inset.Second);
                    break;
                default:
                    throw new ArgumentException($"The argument '{argument}' does not belong to a timeline.", nameof(function));
            }
        }

        return new TimelineReference(null, kind, axis, insetStart, insetEnd);
    }
}
