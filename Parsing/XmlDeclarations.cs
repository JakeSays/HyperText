using System;
using System.Collections.Generic;

namespace HyperText.Parsing;

// Everything that a doctype declares. For each name, only the first declaration counts.
internal sealed class XmlDeclarations
{
    // Browsers do not load the files of these doctypes, but know all entities of HTML instead.
    private static readonly HashSet<string> IdentifiersWithHtmlEntities =
    [
        "-//W3C//DTD XHTML 1.0 Transitional//EN",
        "-//W3C//DTD XHTML 1.1//EN",
        "-//W3C//DTD XHTML 1.0 Strict//EN",
        "-//W3C//DTD XHTML 1.0 Frameset//EN",
        "-//W3C//DTD XHTML Basic 1.0//EN",
        "-//W3C//DTD XHTML 1.1 plus MathML 2.0//EN",
        "-//W3C//DTD XHTML 1.1 plus MathML 2.0 plus SVG 1.1//EN",
        "-//W3C//DTD MathML 2.0//EN",
        "-//WAPFORUM//DTD XHTML Mobile 1.0//EN",
        "-//WAPFORUM//DTD XHTML Mobile 1.1//EN",
        "-//WAPFORUM//DTD XHTML Mobile 1.2//EN",
    ];

    private readonly Dictionary<string, XmlEntity> _entities = new(StringComparer.Ordinal);
    private readonly Dictionary<string, XmlEntity> _parameterEntities = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Dictionary<string, XmlAttributeDeclaration>> _attributes = new(StringComparer.Ordinal);

    // Whether the document is complete by its XML declaration, so that other files are unimportant.
    public bool IsStandalone { get; set; }

    // Whether the document has parts in other files, which are never loaded. An unknown entity is
    // not an error then, because it could be in one of them.
    public bool HasOtherParts { get; set; }

    // Whether the declarations that follow are ignored, because an unknown part in front of them
    // could contain the same ones.
    public bool IsClosed { get; set; }

    public bool HasHtmlEntities { get; private set; }

    public void SetPublicIdentifier(string identifier)
    {
        HasHtmlEntities = IdentifiersWithHtmlEntities.Contains(identifier);
    }

    public void AddEntity(XmlEntity entity, bool isParameter)
    {
        if (IsClosed)
        {
            return;
        }

        var entities = isParameter
            ? _parameterEntities
            : _entities;
        entities.TryAdd(entity.Name, entity);
    }

    public XmlEntity? FindEntity(string name)
    {
        return _entities.GetValueOrDefault(name);
    }

    public XmlEntity? FindParameterEntity(string name)
    {
        return _parameterEntities.GetValueOrDefault(name);
    }

    public void AddAttribute(string elementName, XmlAttributeDeclaration declaration)
    {
        if (IsClosed)
        {
            return;
        }

        if (!_attributes.TryGetValue(elementName, out var attributes))
        {
            attributes = new Dictionary<string, XmlAttributeDeclaration>(StringComparer.Ordinal);
            _attributes.Add(elementName, attributes);
        }

        attributes.TryAdd(declaration.Name, declaration);
    }

    // Applies the declarations to the attributes of a start tag.
    public void CompleteAttributes(string elementName, List<XmlAttribute> attributes)
    {
        if (_attributes.Count == 0 || !_attributes.TryGetValue(elementName, out var declarations))
        {
            return;
        }

        var names = new HashSet<string>(StringComparer.Ordinal);
        for (var i = 0; i < attributes.Count; i++)
        {
            var attribute = attributes[i];
            names.Add(attribute.Name);
            if (declarations.TryGetValue(attribute.Name, out var declaration) && declaration.IsTokenized)
            {
                attributes[i] = new XmlAttribute(attribute.Name, CollapseSpaces(attribute.Value));
            }
        }

        foreach (var declaration in declarations.Values)
        {
            if (declaration.DefaultValue is { } value && !names.Contains(declaration.Name))
            {
                attributes.Add(new XmlAttribute(declaration.Name, value));
            }
        }
    }

    // Other white space is only possible here as a character reference, and stays.
    public static string CollapseSpaces(string value)
    {
        return string.Join(' ', value.Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }
}
