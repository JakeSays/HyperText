namespace HyperText.Dom.CustomElements;

/// <summary>
/// How <see cref="Document.ImportNode(Node, ImportNodeOptions)" /> copies a node.
/// </summary>
public sealed class ImportNodeOptions
{
    /// <summary>
    /// Whether only the node itself is copied. Usually everything below it is copied too.
    /// </summary>
    public bool ExcludesDescendants { get; set; }

    /// <summary>
    /// The registry for the copies of elements that do not have one, such as those in a template.
    /// Null means the registry of the document.
    /// </summary>
    public CustomElementRegistry? CustomElementRegistry { get; set; }

    /// <summary>Creates options with the default values.</summary>
    public ImportNodeOptions()
    {
    }
}
