namespace HyperText.Dom;

/// <summary>
/// The namespaces of HTML documents. Each stands for the URI in <see cref="NamespaceUris" />.
/// </summary>
public enum MarkupNamespace
{
    /// <summary>
    /// The value for ordinary attributes, and for XML elements outside of any namespace.
    /// </summary>
    None,

    /// <summary>The namespace of HTML elements.</summary>
    Html,

    /// <summary>The namespace of elements inside <c>svg</c>.</summary>
    Svg,

    /// <summary>The namespace of elements inside <c>math</c>.</summary>
    MathMl,

    /// <summary>
    /// The namespace of link attributes in SVG and MathML, such as <c>xlink:href</c>.
    /// </summary>
    XLink,

    /// <summary>The namespace of <c>xml:lang</c> and <c>xml:space</c>.</summary>
    Xml,

    /// <summary>The namespace of attributes that declare a namespace.</summary>
    Xmlns,

    /// <summary>Any other namespace. The name object contains its URI.</summary>
    Other,
}
