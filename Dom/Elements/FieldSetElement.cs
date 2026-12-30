namespace HyperText.Dom.Elements;

public sealed partial class FieldSetElement
{
    /// <summary>Always <c>fieldset</c>.</summary>
    public string Type { get; } = "fieldset";

    /// <summary>A live collection of the fields inside of the group.</summary>
    public ElementCollection Elements => CollectionCache.GetCollection(
        this,
        new CollectionKey(CollectionKind.Fields),
        () => new ElementCollection(new DescendantSequence(this, element => element.IsFormField)));

    private protected override bool CanValidate => false;
}
