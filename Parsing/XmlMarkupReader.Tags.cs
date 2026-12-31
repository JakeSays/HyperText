using System;
using System.Collections.Generic;

namespace HyperText.Parsing;

// Start tags, end tags and the declaration at the start of the document.
internal sealed partial class XmlMarkupReader
{
    // Up to this number, comparing all names is faster than a set.
    private const int MaximumComparedAttributeCount = 16;

    private readonly List<XmlAttribute> _attributes = [];

    // Only for a tag with many attributes.
    private HashSet<string>? _attributeNames;

    private bool ReadStartTag()
    {
        if (IsOutside && _builder.HasRootElement)
        {
            return Fail("A document can only have one root element.");
        }

        _input.Skip(1);
        var name = _names.GetSharedString(_input.ReadName());
        if (name is "")
        {
            return Fail("The name of a tag has to follow directly after '<'. The character itself is written as '&lt;'.");
        }

        _attributes.Clear();
        _attributeNames = null;
        while (true)
        {
            var hasSpace = _input.SkipWhiteSpace();
            if (_input.SkipText("/>"))
            {
                return AddElement(name, true);
            }

            if (_input.SkipText(">"))
            {
                return AddElement(name, false);
            }

            if (_input.IsAtEnd)
            {
                // Everything before the error stays, which includes the attributes that are
                // complete.
                AddElement(name, false);
                return FailAtEnd($"The tag '{name}' does not end.");
            }

            if (!hasSpace)
            {
                return Fail($"The character '{_input.Current}' is not possible at this place of the tag '{name}'.");
            }

            if (!ReadAttribute())
            {
                return false;
            }
        }
    }

    private bool AddElement(string name, bool isEmpty)
    {
        _declarations.CompleteAttributes(name, _attributes);
        _builder.AddElement(name, _attributes, isEmpty);
        return true;
    }

    private bool ReadAttribute()
    {
        var name = _names.GetSharedString(_input.ReadName());
        if (name is "")
        {
            return Fail($"The character '{_input.Current}' cannot start the name of an attribute.");
        }

        if (!AddAttributeName(name))
        {
            return Fail($"The attribute '{name}' occurs twice.");
        }

        if (!ReadEqualsSign() || !ReadAttributeValue(out var value))
        {
            return false;
        }

        _attributes.Add(new XmlAttribute(name, value));
        return true;
    }

    // The result is false if the tag has the attribute already.
    private bool AddAttributeName(string name)
    {
        if (_attributes.Count < MaximumComparedAttributeCount)
        {
            foreach (var attribute in _attributes)
            {
                if (attribute.Name == name)
                {
                    return false;
                }
            }

            return true;
        }

        if (_attributeNames is null)
        {
            _attributeNames = new HashSet<string>(StringComparer.Ordinal);
            foreach (var attribute in _attributes)
            {
                _attributeNames.Add(attribute.Name);
            }
        }

        return _attributeNames.Add(name);
    }

    private bool ReadEqualsSign()
    {
        _input.SkipWhiteSpace();
        if (!Require("="))
        {
            return false;
        }

        _input.SkipWhiteSpace();
        return true;
    }

    private bool ReadEndTag()
    {
        _input.Skip("</".Length);
        var name = _input.ReadName();

        // The elements around an entity cannot end inside of it.
        if (_builder.OpenElementCount == _input.OpenElementCount)
        {
            return Fail($"The end tag '{name}' does not have a start tag.");
        }

        if (!name.SequenceEqual(_builder.OpenTagName))
        {
            return Fail($"The end tag '{name}' does not match the start tag '{_builder.OpenTagName}'.");
        }

        _input.SkipWhiteSpace();
        if (!Require(">"))
        {
            return false;
        }

        _builder.EndElement();
        return true;
    }

    // For example <?xml version="1.0" encoding="utf-8" standalone="yes"?>. The text is decoded
    // already, so its encoding does not matter here.
    private bool ReadXmlDeclaration()
    {
        if (_input.Rest is not ['<', '?', 'x', 'm', 'l', ' ' or '\t' or '\n', ..])
        {
            return true;
        }

        _input.Skip("<?xml".Length);
        _input.SkipWhiteSpace();
        if (!Require("version") || !ReadEqualsSign() || !ReadLiteral(out var version))
        {
            return false;
        }

        // Every version from 1.0 on is read as 1.0. Another one could mean anything.
        if (version is not ['1', '.', _, ..] || version.AsSpan(2).ContainsAnyExceptInRange('0', '9'))
        {
            return Fail($"The version '{version}' of XML does not exist.");
        }

        var hasSpace = _input.SkipWhiteSpace();
        if (hasSpace && _input.SkipText("encoding"))
        {
            if (!ReadEqualsSign() || !ReadLiteral(out var encoding))
            {
                return false;
            }

            if (!IsEncodingName(encoding))
            {
                return Fail($"The name '{encoding}' of the encoding is not valid.");
            }

            hasSpace = _input.SkipWhiteSpace();
        }

        if (hasSpace && _input.SkipText("standalone"))
        {
            if (!ReadEqualsSign() || !ReadLiteral(out var standalone))
            {
                return false;
            }

            if (standalone is not ("yes" or "no"))
            {
                return Fail("The value of 'standalone' has to be 'yes' or 'no'.");
            }

            _declarations.IsStandalone = standalone is "yes";
            _input.SkipWhiteSpace();
        }

        return Require("?>");
    }

    private static bool IsEncodingName(string name)
    {
        if (name is "" || !char.IsAsciiLetter(name[0]))
        {
            return false;
        }

        foreach (var character in name)
        {
            if (!char.IsAsciiLetterOrDigit(character) && character is not ('.' or '_' or '-'))
            {
                return false;
            }
        }

        return true;
    }

    // Text in quotation marks, which does not contain references.
    private bool ReadLiteral(out string value)
    {
        value = "";
        if (!ReadQuotationMark(out var mark))
        {
            return false;
        }

        var length = _input.Rest.IndexOf(mark);
        if (length < 0)
        {
            return FailAtEnd("A quotation mark is missing.");
        }

        value = _input.Read(length).ToString();
        _input.Skip(1);
        return true;
    }

    private bool ReadQuotationMark(out char mark)
    {
        mark = _input.IsAtEnd
            ? '\0'
            : _input.Current;
        if (mark is not ('"' or '\''))
        {
            return Fail("The value has to be in quotation marks.");
        }

        _input.Skip(1);
        return true;
    }
}
