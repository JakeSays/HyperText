namespace HyperText.Dom.CustomElements;

// Chooses the registries for the copies of one tree. The contents of a template and a shadow tree
// are trees of their own.
internal readonly struct RegistryCopier
{
    // For copies of elements that lack a registry. If this is null, the copies lack one too.
    private readonly RegistryAssignment? _replacement;

    public RegistryCopier(RegistryAssignment? replacement)
    {
        _replacement = replacement;
    }

    // The definition applies at the end of the operation, when the copy has its attributes and
    // children.
    public void AssignRegistry(Element source, Element copy)
    {
        copy.Registry = source.CustomElementRegistry is null
            ? _replacement ?? ChooseMissingRegistry(source, source.Registry, copy)
            : ChooseRegistry(source.Registry, source.Document);
        copy.EnqueueUpgrade();
    }

    // The replacement is only for elements.
    public static void AssignRegistry(ShadowRoot source, ShadowRoot copy)
    {
        copy.Registry = source.CustomElementRegistry is null
            ? ChooseMissingRegistry(source, source.Registry, copy)
            : ChooseRegistry(source.Registry, source.Document);
    }

    // The registry of the whole document only counts there.
    private static RegistryAssignment ChooseRegistry(RegistryAssignment registry, Document document)
    {
        return registry.BelongsTo(document)
            ? default
            : registry;
    }

    // Inside of the same document, a copy still follows the document if that gets a registry later.
    private static RegistryAssignment ChooseMissingRegistry(ContainerNode source, RegistryAssignment registry, ContainerNode copy)
    {
        var followsDocument = registry.Source is RegistrySource.Document && source.Document == copy.Document && !source.BelongsToTemplate;
        if (registry.Source is RegistrySource.Waiting || followsDocument)
        {
            return registry;
        }

        return copy.BelongsToTemplate
            ? default
            : RegistryAssignment.Missing;
    }
}
