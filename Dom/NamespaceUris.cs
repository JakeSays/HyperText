using System;

namespace HyperText.Dom;

/// <summary>
/// The URIs that the standards assign to the namespaces of <see cref="MarkupNamespace" />.
/// </summary>
public static class NamespaceUris
{
    /// <summary>The URI of HTML.</summary>
    public const string Html = "http://www.w3.org/1999/xhtml";

    /// <summary>The URI of SVG.</summary>
    public const string Svg = "http://www.w3.org/2000/svg";

    /// <summary>The URI of MathML.</summary>
    public const string MathMl = "http://www.w3.org/1998/Math/MathML";

    /// <summary>The URI of XLink.</summary>
    public const string XLink = "http://www.w3.org/1999/xlink";

    /// <summary>The URI that the prefix <c>xml</c> always stands for.</summary>
    public const string Xml = "http://www.w3.org/XML/1998/namespace";

    /// <summary>The URI that the prefix <c>xmlns</c> always stands for.</summary>
    public const string Xmlns = "http://www.w3.org/2000/xmlns/";

    /// <summary>Finds the namespace for a URI.</summary>
    /// <param name="uri">
    /// The URI, or null or an empty string for the absence of a namespace.
    /// </param>
    /// <returns>
    /// The value, which is <see cref="MarkupNamespace.Other" /> for all URIs that are not listed
    /// here.
    /// </returns>
    public static MarkupNamespace FindNamespace(string? uri)
    {
        return uri switch
        {
            null or "" => MarkupNamespace.None,
            Html => MarkupNamespace.Html,
            Svg => MarkupNamespace.Svg,
            MathMl => MarkupNamespace.MathMl,
            XLink => MarkupNamespace.XLink,
            Xml => MarkupNamespace.Xml,
            Xmlns => MarkupNamespace.Xmlns,
            _ => MarkupNamespace.Other,
        };
    }

    // The URI for Other depends on the name object, which contains it.
    internal static string? GetUri(MarkupNamespace markupNamespace)
    {
        return markupNamespace switch
        {
            MarkupNamespace.None => null,
            MarkupNamespace.Html => Html,
            MarkupNamespace.Svg => Svg,
            MarkupNamespace.MathMl => MathMl,
            MarkupNamespace.XLink => XLink,
            MarkupNamespace.Xml => Xml,
            MarkupNamespace.Xmlns => Xmlns,
            MarkupNamespace.Other => throw new ArgumentException("This namespace needs a URI.", nameof(markupNamespace)),
            _ => throw new ArgumentOutOfRangeException(nameof(markupNamespace), markupNamespace, "The namespace is not defined."),
        };
    }
}
