namespace HyperText.Dom;

/// <summary>The language of the markup that a document stands for.</summary>
public enum DocumentFormat
{
    /// <summary>HTML, which ignores the case of the names of tags and attributes.</summary>
    Html,

    /// <summary>
    /// XML, such as XHTML or a separate SVG image. Upper and lower case are different.
    /// </summary>
    Xml,
}
