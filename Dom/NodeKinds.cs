using System;

namespace HyperText.Dom;

/// <summary>
/// A set of node kinds, for a <see cref="NodeIterator" /> or a <see cref="TreeWalker" />.
/// </summary>
[Flags]
public enum NodeKinds
{
    /// <summary>No nodes.</summary>
    None = 0,

    /// <summary>Elements.</summary>
    Element = 0x1,

    /// <summary>Attributes, which only occur if the root is one.</summary>
    Attribute = 0x2,

    /// <summary>Text nodes.</summary>
    Text = 0x4,

    /// <summary>CDATA sections of XML documents.</summary>
    CDataSection = 0x8,

    /// <summary>Processing instructions.</summary>
    ProcessingInstruction = 0x40,

    /// <summary>Comments.</summary>
    Comment = 0x80,

    /// <summary>The document.</summary>
    Document = 0x100,

    /// <summary>The doctype.</summary>
    DocumentType = 0x200,

    /// <summary>Fragments, which only occur as the root.</summary>
    DocumentFragment = 0x400,

    /// <summary>All nodes.</summary>
    All = Element | Attribute | Text | CDataSection | ProcessingInstruction | Comment | Document | DocumentType | DocumentFragment,
}
