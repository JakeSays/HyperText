using HyperText.Style.CustomProperties;

namespace HyperText.Style.Animations;

// The way of a property from its old to its new value. The values are computed, and those of a
// custom property are texts.
internal sealed class TransitionEffect : PropertyEffect
{
    public AnimatedValue? First { get; }

    public AnimatedValue? Second { get; }

    public SubstitutedText? FirstText { get; }

    public SubstitutedText? SecondText { get; }

    public TransitionEffect(AnimatedValue first, AnimatedValue second, double progress)
        : base(progress)
    {
        First = first;
        Second = second;
    }

    public TransitionEffect(SubstitutedText? firstText, SubstitutedText? secondText, double progress)
        : base(progress)
    {
        FirstText = firstText;
        SecondText = secondText;
    }
}
