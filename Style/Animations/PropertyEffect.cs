namespace HyperText.Style.Animations;

// What an animation or a transition does to a single property at the current time.
internal abstract class PropertyEffect
{
    // How much of the way from the first to the second value is finished. The curve of time can go
    // beyond both for a moment.
    public double Progress { get; }

    protected PropertyEffect(double progress)
    {
        Progress = progress;
    }
}
