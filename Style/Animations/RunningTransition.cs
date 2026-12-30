using HyperText.Style.CustomProperties;

namespace HyperText.Style.Animations;

// The way of a property from its old to its new value after a change of the style
internal sealed class RunningTransition
{
    private readonly AnimationTiming _timing;
    private readonly EasingFunction _easing;
    private readonly double _startTime;

    // The computed values, which are texts for a custom property
    public AnimatedValue? First { get; }

    public AnimatedValue? Second { get; }

    public SubstitutedText? FirstText { get; }

    public SubstitutedText? SecondText { get; }

    // If a transition goes back to its start before it is finished, the way back is shorter as well. These two are the value that a way back
    // leads to, and the part of the usual time.
    public AnimatedValue? ReversedValue { get; }

    public double ReversedPart { get; }

    public RunningTransition(
        AnimatedValue first,
        AnimatedValue second,
        AnimationTiming timing,
        EasingFunction easing,
        double time,
        AnimatedValue reversedValue,
        double reversedPart)
    {
        First = first;
        Second = second;
        _timing = timing;
        _easing = easing;
        _startTime = time;
        ReversedValue = reversedValue;
        ReversedPart = reversedPart;
    }

    public RunningTransition(SubstitutedText? firstText, SubstitutedText? secondText, AnimationTiming timing, EasingFunction easing, double time)
    {
        FirstText = firstText;
        SecondText = secondText;
        _timing = timing;
        _easing = easing;
        _startTime = time;
        ReversedPart = 1;
    }

    // The progress is null after the end.
    public AnimationMoment FindMoment(double time)
    {
        var moment = _timing.FindMoment(time - _startTime);
        return moment.Progress is { } progress
            ? new AnimationMoment(_easing.Evaluate(progress, moment.IsBefore), moment.IsBefore, moment.RemainingWait)
            : moment;
    }

    public TransitionEffect CreateEffect(double progress)
    {
        return First is not null && Second is not null
            ? new TransitionEffect(First, Second, progress)
            : new TransitionEffect(FirstText, SecondText, progress);
    }
}
