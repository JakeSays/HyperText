// CodeGenerator produced this file from html.idl and ElementClasses.txt. Change them and run the
// tool again.

namespace HyperText.Dom.Elements;

/// <summary>A parameter for the plug-in of an object.</summary>
public sealed partial class ParameterElement : HtmlElement
{
    /// <summary>The <c>name</c> attribute, or an empty string.</summary>
    public string NameAttribute
    {
        get => GetAttribute(HtmlAttribute.Name) ?? "";
        set => SetAttribute(HtmlAttribute.Name, value);
    }

    /// <summary>The <c>value</c> attribute, or an empty string.</summary>
    public string Value
    {
        get => GetAttribute(HtmlAttribute.Value) ?? "";
        set => SetAttribute(HtmlAttribute.Value, value);
    }

    /// <summary>The <c>type</c> attribute, or an empty string.</summary>
    public string Type
    {
        get => GetAttribute(HtmlAttribute.Type) ?? "";
        set => SetAttribute(HtmlAttribute.Type, value);
    }

    /// <summary>The <c>valuetype</c> attribute, or an empty string.</summary>
    public string ValueType
    {
        get => GetAttribute(HtmlAttribute.Valuetype) ?? "";
        set => SetAttribute(HtmlAttribute.Valuetype, value);
    }

    internal ParameterElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
    }
}
