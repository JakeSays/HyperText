namespace HyperText.Dom.CustomElements;

/// <summary>The properties of a new element that decide about its custom definition.</summary>
public sealed class ElementCreationOptions
{
    /// <summary>
    /// The name of a definition that extends the tag, or null. The element does not get an
    /// <c>is</c> attribute, but its markup has one.
    /// </summary>
    public string? Is { get; set; }

    /// <summary>
    /// The registry of the element. After a program sets this to null, the element does not have
    /// one until <see cref="CustomElementRegistry.Initialize" />. If nothing sets it, the element
    /// uses the registry of its document.
    /// </summary>
    public CustomElementRegistry? CustomElementRegistry
    {
        get;
        set
        {
            field = value;
            HasOwnRegistry = true;
        }
    }

    internal bool HasOwnRegistry { get; private set; }

    /// <summary>Creates options with the default values.</summary>
    public ElementCreationOptions()
    {
    }
}
