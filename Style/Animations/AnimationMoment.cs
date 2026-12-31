namespace HyperText.Style.Animations;

// The state of an animation at a certain time
internal readonly struct AnimationMoment
{
    // Which part of the current repetition is finished, from 0 to 1. It is null if the animation
    // does not have an effect now.
    public double? Progress { get; }

    // Whether the first repetition has not started yet. An animation can have an effect before
    // that.
    public bool IsBefore { get; }

    // How many seconds remain until the effect can change again. It is zero while the animation
    // runs, and null if the effect stays forever.
    public double? RemainingWait { get; }

    public AnimationMoment(double? progress, bool isBefore, double? remainingWait)
    {
        Progress = progress;
        IsBefore = isBefore;
        RemainingWait = remainingWait;
    }
}
