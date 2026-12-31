using HyperText.Dom.Elements;

namespace HyperText.Dom;

/// <summary>The kinds of nodes. Each value stands for the class with the same name.</summary>
public enum NodeKind
{
    /// <summary>A <see cref="Document" />.</summary>
    Document,

    /// <summary>A <see cref="Dom.DocumentFragment" />.</summary>
    DocumentFragment,

    /// <summary>A <see cref="Dom.DocumentType" />.</summary>
    DocumentType,

    /// <summary>
    /// An <see cref="Element" />, which includes a <see cref="TemplateElement" />.
    /// </summary>
    Element,

    /// <summary>A <see cref="Dom.Text" />.</summary>
    Text,

    /// <summary>A <see cref="Dom.Comment" />.</summary>
    Comment,

    /// <summary>A <see cref="Dom.ProcessingInstruction" />.</summary>
    ProcessingInstruction,

    /// <summary>A <see cref="Dom.CDataSection" />, which only XML documents have.</summary>
    CDataSection,

    /// <summary>An <see cref="AttributeNode" />, which is never a child of another node.</summary>
    Attribute,
}
