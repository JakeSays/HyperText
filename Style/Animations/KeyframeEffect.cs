using HyperText.Dom;

namespace HyperText.Style.Animations;

// The two steps of an "@keyframes" rule around the current time
internal sealed class KeyframeEffect : PropertyEffect
{
    public PropertyKeyframe First { get; }

    public PropertyKeyframe Second { get; }

    // The document or shadow root with the style sheet
    public ContainerNode? Tree { get; }

    public KeyframeEffect(PropertyKeyframe first, PropertyKeyframe second, double progress, ContainerNode? tree)
        : base(progress)
    {
        First = first;
        Second = second;
        Tree = tree;
    }
}
