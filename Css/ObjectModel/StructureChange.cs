using HyperText.Css.Rules;

namespace HyperText.Css.ObjectModel;

// Rules of one container that disappear, and new ones at the same place. All other rules of the
// style sheet stay.
internal readonly struct StructureChange
{
    // The rule around the changed ones before the change, or null for the style sheet itself
    public CssRule? Container { get; }

    public int Index { get; }

    public int RemovedCount { get; }

    public int AddedCount { get; }

    public StructureChange(CssRule? container, int index, int removedCount, int addedCount)
    {
        Container = container;
        Index = index;
        RemovedCount = removedCount;
        AddedCount = addedCount;
    }

    // The part of the change that concerns the rules directly in this container
    public StructureChange GetPart(CssRule? container)
    {
        return ReferenceEquals(container, Container)
            ? this
            : default;
    }
}
