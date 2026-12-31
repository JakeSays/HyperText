using System;

namespace HyperText.Dom.CustomElements;

// The registry of an element or a shadow root. The default value means the one of the document.
internal readonly struct RegistryAssignment
{
    // The markup or code says that the registry is missing, at least for now.
    public static RegistryAssignment Missing { get; } = new(RegistrySource.Own, null);

    public static RegistryAssignment Waiting { get; } = new(RegistrySource.Waiting, null);

    public RegistrySource Source { get; }

    public CustomElementRegistry? Registry { get; }

    private RegistryAssignment(RegistrySource source, CustomElementRegistry? registry)
    {
        Source = source;
        Registry = registry;
    }

    public static RegistryAssignment CreateOwn(CustomElementRegistry? registry)
    {
        return new RegistryAssignment(RegistrySource.Own, registry);
    }

    // This assignment belongs to the node.
    public CustomElementRegistry? FindRegistry(ContainerNode node)
    {
        return Source switch
        {
            RegistrySource.Document => node.BelongsToTemplate
                ? null
                : node.Document.CustomElementRegistry,
            RegistrySource.Own => Registry,
            RegistrySource.Waiting => null,
            _ => throw new InvalidOperationException("The source of the registry is not defined."),
        };
    }

    // Whether this is the registry that the whole document uses. In another document, such a node
    // uses the one there.
    public bool BelongsTo(Document document)
    {
        return Registry is not null && Registry == document.CustomElementRegistry;
    }
}
