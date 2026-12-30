namespace HyperText.Dom.Elements;

public sealed partial class DataListElement
{
    /// <summary>A live collection of the suggestions.</summary>
    public ElementCollection Options => CollectionCache.GetCollection(
        this,
        new CollectionKey(CollectionKind.Options),
        () => new ElementCollection(new DescendantSequence(this, element => element is OptionElement)));
}
