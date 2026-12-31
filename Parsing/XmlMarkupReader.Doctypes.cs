using System;
using System.Buffers;
using System.Collections.Generic;
using System.Text;

namespace HyperText.Parsing;

// The doctype with its declarations. Entities and default values of attributes change the tree.
// Everything else is only checked.
internal sealed partial class XmlMarkupReader
{
    private const char NoSeparator = '\0';

    // The characters that XML allows in the public identifier of a doctype.
    public static SearchValues<char> PublicIdentifierCharacters { get; } =
        SearchValues.Create(" \r\nabcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789-'()+,./:=?;!*#@$_%");

    private bool ReadDoctype()
    {
        if (!IsOutside || _builder.HasRootElement || _builder.HasDoctype)
        {
            return Fail("A doctype is only possible once, in front of the root element.");
        }

        if (!RequireWhiteSpace() || !ReadRequiredName(out var name))
        {
            return false;
        }

        var publicId = "";
        var systemId = "";
        var hasSpace = _input.SkipWhiteSpace();
        if (hasSpace && IsAtExternalIdentifier())
        {
            if (!ReadExternalIdentifier(true, out publicId, out systemId))
            {
                return false;
            }

            _declarations.HasOtherParts = true;
            _declarations.SetPublicIdentifier(publicId);
            _input.SkipWhiteSpace();
        }

        _builder.AddDoctype(name, publicId, systemId);
        if (_input.SkipText("["))
        {
            if (!ReadInternalSubset())
            {
                return false;
            }

            _input.SkipWhiteSpace();
        }

        return Require(">");
    }

    private bool ReadInternalSubset()
    {
        while (true)
        {
            _input.SkipWhiteSpace();
            if (_input.IsAtEnd)
            {
                if (_outerInputs.Count == 0)
                {
                    return FailAtEnd("The doctype does not end.");
                }

                EndEntity();
                continue;
            }

            if (_outerInputs.Count == 0 && _input.SkipText("]"))
            {
                return true;
            }

            if (!ReadMarkupDeclaration())
            {
                return false;
            }
        }
    }

    private bool ReadMarkupDeclaration()
    {
        // Comments and instructions in a doctype do not belong to the tree.
        if (_input.SkipText("<!--"))
        {
            return ReadComment(out _);
        }

        if (_input.SkipText("<?"))
        {
            return ReadInstruction(out _, out _);
        }

        if (_input.StartsWith("%"))
        {
            return ReadParameterReference();
        }

        if (_input.SkipText("<!ENTITY"))
        {
            return ReadEntityDeclaration();
        }

        if (_input.SkipText("<!ATTLIST"))
        {
            return ReadAttributeListDeclaration();
        }

        if (_input.SkipText("<!ELEMENT"))
        {
            return ReadElementDeclaration();
        }

        return _input.SkipText("<!NOTATION")
            ? ReadNotationDeclaration()
            : Fail("Only declarations are possible inside of a doctype.");
    }

    // Such an entity contains more declarations.
    private bool ReadParameterReference()
    {
        if (!ReadEntityName(_input, out var name))
        {
            return false;
        }

        _declarations.HasOtherParts = true;
        if (_declarations.FindParameterEntity(name) is { Text: not null } entity)
        {
            return BeginEntity(entity);
        }

        if (_declarations.IsStandalone)
        {
            return Fail($"The entity '{name}' is not declared.");
        }

        _declarations.IsClosed = true;
        return true;
    }

    private bool ReadEntityDeclaration()
    {
        if (!RequireWhiteSpace())
        {
            return false;
        }

        var isParameter = _input.SkipText("%");
        if ((isParameter && !RequireWhiteSpace()) || !ReadRequiredName(out var name) || !RequireWhiteSpace())
        {
            return false;
        }

        if (name.Contains(':'))
        {
            _builder.ReportNamespaceError($"The name '{name}' of the entity contains a colon.");
        }

        string? text = null;
        var isUnparsed = false;
        if (IsAtExternalIdentifier())
        {
            if (!ReadExternalIdentifier(true, out _, out _))
            {
                return false;
            }

            var hasSpace = _input.SkipWhiteSpace();
            if (hasSpace && !isParameter && _input.SkipText("NDATA"))
            {
                isUnparsed = true;
                if (!RequireWhiteSpace() || !ReadRequiredName(out _))
                {
                    return false;
                }
            }
        }
        else if (!ReadEntityText(out text))
        {
            return false;
        }

        _input.SkipWhiteSpace();
        _declarations.AddEntity(new XmlEntity(name, text, isUnparsed), isParameter);
        return Require(">");
    }

    // Character references are replaced now, and entities later, where the text is used.
    private bool ReadEntityText(out string text)
    {
        text = "";
        if (!ReadQuotationMark(out var mark))
        {
            return false;
        }

        var length = _input.Rest.IndexOf(mark);
        if (length < 0)
        {
            return FailAtEnd("A quotation mark is missing.");
        }

        var output = new StringBuilder();
        var end = _input.Position + length;
        while (_input.Position < end)
        {
            var rest = _input.Rest[..(end - _input.Position)];
            var partLength = rest.IndexOfAny('&', '%');
            if (partLength != 0)
            {
                var part = partLength < 0
                    ? rest
                    : rest[..partLength];
                output.Append(_input.Read(part.Length));
            }
            else if (rest[0] is '%')
            {
                return Fail("An entity for declarations is not possible inside of a declaration.");
            }
            else if (rest is ['&', '#', ..])
            {
                if (!ReadCharacterReference(_input, out var character))
                {
                    return false;
                }

                output.Append(character);
            }
            else
            {
                if (!ReadEntityName(_input, out var name))
                {
                    return false;
                }

                output.Append('&').Append(name).Append(';');
            }
        }

        _input.Skip(1);
        text = output.ToString();
        return true;
    }

    private bool ReadNotationDeclaration()
    {
        if (!RequireWhiteSpace() || !ReadRequiredName(out var name) || !RequireWhiteSpace())
        {
            return false;
        }

        if (name.Contains(':'))
        {
            _builder.ReportNamespaceError($"The name '{name}' of the notation contains a colon.");
        }

        if (!IsAtExternalIdentifier())
        {
            return Fail("The word 'SYSTEM' or 'PUBLIC' is missing.");
        }

        if (!ReadExternalIdentifier(false, out _, out _))
        {
            return false;
        }

        _input.SkipWhiteSpace();
        return Require(">");
    }

    private bool IsAtExternalIdentifier()
    {
        return _input.StartsWith("SYSTEM") || _input.StartsWith("PUBLIC");
    }

    private bool ReadExternalIdentifier(bool requiresSystemId, out string publicId, out string systemId)
    {
        publicId = "";
        systemId = "";
        if (_input.SkipText("SYSTEM"))
        {
            return RequireWhiteSpace() && ReadLiteral(out systemId);
        }

        _input.Skip("PUBLIC".Length);
        if (!RequireWhiteSpace() || !ReadLiteral(out publicId))
        {
            return false;
        }

        if (publicId.AsSpan().ContainsAnyExcept(PublicIdentifierCharacters))
        {
            return Fail($"The public identifier '{publicId}' contains a character that is not possible there.");
        }

        if (requiresSystemId)
        {
            return RequireWhiteSpace() && ReadLiteral(out systemId);
        }

        var hasSpace = _input.SkipWhiteSpace();
        var hasSystemId = hasSpace && (_input.StartsWith("\"") || _input.StartsWith("'"));
        return !hasSystemId || ReadLiteral(out systemId);
    }

    private bool ReadAttributeListDeclaration()
    {
        if (!RequireWhiteSpace() || !ReadRequiredName(out var elementName))
        {
            return false;
        }

        while (true)
        {
            var hasSpace = _input.SkipWhiteSpace();
            if (_input.SkipText(">"))
            {
                return true;
            }

            if (!hasSpace)
            {
                return FailAtEndOrHere("A space is missing.");
            }

            if (!ReadAttributeDeclaration(elementName))
            {
                return false;
            }
        }
    }

    private bool ReadAttributeDeclaration(string elementName)
    {
        if (!ReadRequiredName(out var name) || !RequireWhiteSpace() || !ReadAttributeType(out var isTokenized) || !RequireWhiteSpace())
        {
            return false;
        }

        string? defaultValue = null;
        if (!_input.SkipText("#REQUIRED") && !_input.SkipText("#IMPLIED"))
        {
            if (_input.SkipText("#FIXED") && !RequireWhiteSpace())
            {
                return false;
            }

            if (!ReadAttributeValue(out defaultValue))
            {
                return false;
            }

            if (isTokenized)
            {
                defaultValue = XmlDeclarations.CollapseSpaces(defaultValue);
            }
        }

        _declarations.AddAttribute(elementName, new XmlAttributeDeclaration(name, isTokenized, defaultValue));
        return true;
    }

    // Everything except for CDATA is a list of words.
    private bool ReadAttributeType(out bool isTokenized)
    {
        isTokenized = !_input.SkipText("CDATA");
        if (!isTokenized)
        {
            return true;
        }

        if (_input.StartsWith("("))
        {
            return ReadNameList(false);
        }

        // A longer word comes before the one that it starts with.
        if (_input.SkipText("NOTATION"))
        {
            return RequireWhiteSpace() && ReadNameList(true);
        }

        var isKnown = _input.SkipText("IDREFS") || _input.SkipText("IDREF") || _input.SkipText("ID") || _input.SkipText("ENTITIES")
            || _input.SkipText("ENTITY") || _input.SkipText("NMTOKENS") || _input.SkipText("NMTOKEN");
        return isKnown || Fail("The type of an attribute is not known.");
    }

    // For example (left | right).
    private bool ReadNameList(bool requiresNames)
    {
        if (!Require("("))
        {
            return false;
        }

        while (true)
        {
            _input.SkipWhiteSpace();
            var name = requiresNames
                ? _input.ReadName()
                : _input.ReadToken();
            if (name.IsEmpty)
            {
                return FailAtEndOrHere("A name is missing.");
            }

            _input.SkipWhiteSpace();
            if (_input.SkipText(")"))
            {
                return true;
            }

            if (!Require("|"))
            {
                return false;
            }
        }
    }

    private bool ReadElementDeclaration()
    {
        if (!RequireWhiteSpace() || !ReadRequiredName(out _) || !RequireWhiteSpace() || !ReadContentModel())
        {
            return false;
        }

        _input.SkipWhiteSpace();
        return Require(">");
    }

    private bool ReadContentModel()
    {
        if (_input.SkipText("EMPTY") || _input.SkipText("ANY"))
        {
            return true;
        }

        if (!Require("("))
        {
            return false;
        }

        _input.SkipWhiteSpace();
        return _input.SkipText("#PCDATA")
            ? ReadMixedContent()
            : ReadContentGroups();
    }

    // For example (#PCDATA | b | i)*. The asterisk is optional if there is only #PCDATA.
    private bool ReadMixedContent()
    {
        _input.SkipWhiteSpace();
        if (_input.SkipText(")"))
        {
            _input.SkipText("*");
            return true;
        }

        while (!_input.SkipText(")"))
        {
            if (!Require("|"))
            {
                return false;
            }

            _input.SkipWhiteSpace();
            if (!ReadRequiredName(out _))
            {
                return false;
            }

            _input.SkipWhiteSpace();
        }

        return Require("*");
    }

    // For example (head, (p | list)*, foot?). The first parenthesis is read already. Groups can
    // contain each other, and the depth depends on the document. So this is a loop instead of a
    // recursion.
    private bool ReadContentGroups()
    {
        var separators = new Stack<char>();
        separators.Push(NoSeparator);
        while (true)
        {
            _input.SkipWhiteSpace();
            if (_input.SkipText("("))
            {
                separators.Push(NoSeparator);
                continue;
            }

            if (!ReadRequiredName(out _))
            {
                return false;
            }

            SkipOccurrence();
            while (true)
            {
                _input.SkipWhiteSpace();
                if (!_input.SkipText(")"))
                {
                    break;
                }

                SkipOccurrence();
                separators.Pop();
                if (separators.Count == 0)
                {
                    return true;
                }
            }

            if (_input.IsAtEnd || _input.Current is not ('|' or ','))
            {
                return FailAtEndOrHere("One of the characters ')', '|' and ',' is missing.");
            }

            var separator = _input.Current;
            var previous = separators.Pop();
            if (previous != NoSeparator && previous != separator)
            {
                return Fail("A group cannot contain both '|' and ','.");
            }

            separators.Push(separator);
            _input.Skip(1);
        }
    }

    // Skips the character for how often something can occur.
    private void SkipOccurrence()
    {
        if (!_input.IsAtEnd && _input.Current is '?' or '*' or '+')
        {
            _input.Skip(1);
        }
    }

    private bool ReadRequiredName(out string name)
    {
        name = _names.GetSharedString(_input.ReadName());
        return name is not "" || FailAtEndOrHere("A name is missing.");
    }

    private bool FailAtEndOrHere(string message)
    {
        return _input.IsAtEnd
            ? FailAtEnd(message)
            : Fail(message);
    }
}
