using System.Collections.Generic;
using System.Collections.Immutable;
using System.Text;

namespace HyperText.Dom;

/// <summary>A processing instruction, such as <c>&lt;?target data&gt;</c>.</summary>
public sealed class ProcessingInstruction : CharacterData
{
    private string? _attributeSource;
    private ImmutableArray<KeyValuePair<string, string>> _attributes = [];

    /// <summary>The word directly after the question mark.</summary>
    public string Target { get; }

    /// <summary>The same as <see cref="Target" />.</summary>
    public override string NodeName => Target;

    /// <summary>
    /// The attributes in <see cref="CharacterData.Data" />, if it consists of valid XML attributes.
    /// </summary>
    public ImmutableArray<KeyValuePair<string, string>> Attributes
    {
        get
        {
            if (!ReferenceEquals(_attributeSource, Data))
            {
                _attributes = InstructionAttributeReader.Read(Data);
                _attributeSource = Data;
            }

            return _attributes;
        }
    }

    internal ProcessingInstruction(Document document, string target, string data)
        : base(NodeKind.ProcessingInstruction, document, data)
    {
        Target = target;
    }

    /// <summary>Finds the value of an attribute.</summary>
    /// <param name="name">The name. Uppercase and lowercase letters are different.</param>
    /// <returns>The value, or null if the instruction lacks the attribute.</returns>
    public string? GetAttribute(string name)
    {
        var index = FindAttribute(name);
        return index >= 0
            ? Attributes[index].Value
            : null;
    }

    /// <summary>Checks whether the instruction has an attribute.</summary>
    /// <param name="name">The name. Uppercase and lowercase letters are different.</param>
    /// <returns>True if the attribute is there.</returns>
    public bool HasAttribute(string name)
    {
        return FindAttribute(name) >= 0;
    }

    /// <summary>
    /// Adds an attribute or changes its value. This replaces the whole
    /// <see cref="CharacterData.Data" />.
    /// </summary>
    /// <param name="name">The name.</param>
    /// <param name="value">The value.</param>
    /// <exception cref="DomException">The name is not valid.</exception>
    public void SetAttribute(string name, string value)
    {
        RequireValidName(name);
        var index = FindAttribute(name);
        var attribute = KeyValuePair.Create(name, value);
        var attributes = index >= 0
            ? Attributes.SetItem(index, attribute)
            : Attributes.Add(attribute);
        ChangeAttributes(attributes);
    }

    /// <summary>Removes an attribute.</summary>
    /// <param name="name">The name. Uppercase and lowercase letters are different.</param>
    public void RemoveAttribute(string name)
    {
        var index = FindAttribute(name);
        if (index >= 0)
        {
            ChangeAttributes(Attributes.RemoveAt(index));
        }
    }

    /// <summary>Adds an empty attribute, or removes it if it is there.</summary>
    /// <param name="name">The name.</param>
    /// <param name="isPresent">
    /// Whether the attribute is there at the end, or null for the opposite of now.
    /// </param>
    /// <exception cref="DomException">The name is not valid.</exception>
    public void ToggleAttribute(string name, bool? isPresent = null)
    {
        RequireValidName(name);
        var hasAttribute = HasAttribute(name);
        var needsAttribute = isPresent ?? !hasAttribute;
        if (needsAttribute && !hasAttribute)
        {
            SetAttribute(name, "");
        }

        if (!needsAttribute && hasAttribute)
        {
            RemoveAttribute(name);
        }
    }

    private protected override Node CloneAlone(Document document)
    {
        return new ProcessingInstruction(document, Target, Data);
    }

    private protected override bool HasEqualContent(Node other)
    {
        return base.HasEqualContent(other) && ((ProcessingInstruction)other).Target == Target;
    }

    private static void RequireValidName(string name)
    {
        if (!NameRules.IsAttributeLocalName(name))
        {
            throw new DomException(DomErrorKind.InvalidCharacter, $"The name '{name}' is not valid.");
        }
    }

    private int FindAttribute(string name)
    {
        for (var i = 0; i < Attributes.Length; i++)
        {
            if (Attributes[i].Key == name)
            {
                return i;
            }
        }

        return -1;
    }

    // Not every name can be read back from the data, so the attributes are kept as they are.
    private void ChangeAttributes(ImmutableArray<KeyValuePair<string, string>> attributes)
    {
        var data = new StringBuilder();
        foreach (var attribute in attributes)
        {
            if (data.Length > 0)
            {
                data.Append(' ');
            }

            data.Append(attribute.Key).Append("=\"");
            if (Document.IsXml)
            {
                MarkupEscaper.AppendXmlAttribute(data, attribute.Value);
            }
            else
            {
                MarkupEscaper.AppendHtmlAttribute(data, attribute.Value);
            }

            data.Append('"');
        }

        Data = data.ToString();
        _attributes = attributes;
        _attributeSource = Data;
    }
}
