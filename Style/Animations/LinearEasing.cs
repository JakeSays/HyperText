namespace HyperText.Style.Animations;

// The same speed all the time
internal sealed class LinearEasing : EasingFunction
{
    public override double Evaluate(double progress, bool isBefore = false)
    {
        return progress;
    }
}
