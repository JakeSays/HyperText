namespace HyperText.Dom.Elements;

public sealed partial class MapElement
{
    /// <summary>A live collection of the <c>area</c> elements.</summary>
    public ElementCollection Areas => CollectionCache.GetCollection(
        this,
        new CollectionKey(CollectionKind.Areas),
        () => new ElementCollection(new DescendantSequence(this, element => element is AreaElement)));
}
