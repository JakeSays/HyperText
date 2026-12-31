using System;
using System.Buffers;
using System.Collections.Generic;
using System.Text;
using HyperText.Dom;

namespace HyperText.Parsing;

// Character references, entities and the values that can contain them.
internal sealed partial class XmlMarkupReader
{
    private const int DecimalBase = 10;
    private const int HexadecimalBase = 16;
    private const int MaximumCodePoint = 0x10FFFF;

    // The characters that a value cannot contain as they are.
    private static readonly SearchValues<char> SpecialValueCharacters = SearchValues.Create("<&\t\n\r");

    private readonly StringBuilder _value = new();

    private bool ReadContentReference()
    {
        if (IsOutside)
        {
            return Fail("There is a reference outside of the root element.");
        }

        if (_input.StartsWith("&#"))
        {
            if (!ReadCharacterReference(_input, out var character))
            {
                return false;
            }

            _builder.AddText(character);
            return true;
        }

        if (!ReadEntityName(_input, out var name))
        {
            return false;
        }

        if (FindFixedEntity(name) is { } text)
        {
            _builder.AddText(text);
            return true;
        }

        if (!FindEntity(name, out var entity))
        {
            return false;
        }

        // An entity in another file is left out.
        return entity?.Text is null || BeginEntity(entity);
    }

    private bool BeginEntity(XmlEntity entity)
    {
        if (!OpenEntity(entity))
        {
            return false;
        }

        _outerInputs.Push(_input);
        _input = new XmlInput(entity, _builder.OpenElementCount);
        return true;
    }

    private bool EndContentEntity()
    {
        if (_builder.OpenElementCount > _input.OpenElementCount)
        {
            return Fail($"The element '{_builder.OpenTagName}' does not end inside of the entity '{_input.Entity!.Name}'.");
        }

        EndEntity();
        return true;
    }

    private void EndEntity()
    {
        _input.Entity!.IsOpen = false;
        _input = _outerInputs.Pop();
    }

    // Every use of an entity counts for the limit.
    private bool OpenEntity(XmlEntity entity)
    {
        if (entity.IsOpen)
        {
            return Fail($"The entity '{entity.Name}' contains itself.");
        }

        _expandedLength += entity.Text!.Length;
        if (_expandedLength > _options.MaximumExpandedLength)
        {
            _outcome = XmlParseOutcome.EntityLimitReached;
            return false;
        }

        entity.IsOpen = true;
        return true;
    }

    // The entity is null if it could be in another file. Such a reference is left out, but is not
    // an error.
    private bool FindEntity(string name, out XmlEntity? entity)
    {
        entity = _declarations.FindEntity(name);
        if (entity is null)
        {
            var isPossible = _declarations.HasOtherParts && !_declarations.IsStandalone;
            return isPossible || Fail($"The entity '{name}' is not declared.");
        }

        return !entity.IsUnparsed || Fail($"The entity '{name}' is not XML.");
    }

    // The entities that the parser always knows. A declaration in the document wins over the ones
    // of HTML.
    private string? FindFixedEntity(string name)
    {
        return name switch
        {
            "lt" => "<",
            "gt" => ">",
            "amp" => "&",
            "quot" => "\"",
            "apos" => "'",
            _ when _declarations.HasHtmlEntities && _declarations.FindEntity(name) is null => FindHtmlEntity(name),
            _ => null,
        };
    }

    private static string? FindHtmlEntity(string name)
    {
        var node = CharacterReferenceNode.Root;
        foreach (var character in name)
        {
            if (!node.FindChild(character, out node))
            {
                return null;
            }
        }

        return node.FindChild(';', out var end) && !end.Text.IsEmpty
            ? end.Text.ToString()
            : null;
    }

    // Reads the reference after "&" or "%".
    private bool ReadEntityName(XmlInput input, out string name)
    {
        input.Skip(1);
        name = _names.GetSharedString(input.ReadName());
        if (name is "")
        {
            return Fail("The name of an entity is missing. The character '&' itself is written as '&amp;'.");
        }

        return input.SkipText(";") || Fail($"A semicolon has to follow after the entity '{name}'.");
    }

    private bool ReadCharacterReference(XmlInput input, out Rune character)
    {
        character = default;
        input.Skip("&#".Length);
        var isHexadecimal = input.SkipText("x");
        var numberBase = isHexadecimal
            ? HexadecimalBase
            : DecimalBase;
        var codePoint = 0;
        var digitCount = 0;
        while (!input.IsAtEnd && IsDigit(input.Current, isHexadecimal))
        {
            // Staying just above the maximum keeps a long number from overflowing.
            var nextCodePoint = (codePoint * numberBase) + Convert.ToInt32(input.Current.ToString(), HexadecimalBase);
            codePoint = Math.Min(nextCodePoint, MaximumCodePoint + 1);
            digitCount++;
            input.Skip(1);
        }

        if (digitCount == 0 || !input.SkipText(";"))
        {
            return Fail("A character reference consists of a number and a semicolon.");
        }

        if (!XmlCharacters.IsCharacter(codePoint))
        {
            return Fail("The reference stands for a character that is not valid.");
        }

        character = new Rune(codePoint);
        return true;
    }

    private static bool IsDigit(char character, bool isHexadecimal)
    {
        return isHexadecimal
            ? char.IsAsciiHexDigit(character)
            : char.IsAsciiDigit(character);
    }

    // White space becomes a space, but only if it is not a character reference.
    private bool ReadAttributeValue(out string value)
    {
        value = "";
        if (!ReadQuotationMark(out var mark))
        {
            return false;
        }

        var markup = _input.Rest;
        var length = markup.IndexOf(mark);
        if (length < 0)
        {
            // The next tag is closer to the mistake than the end of the document.
            var tagStart = markup.IndexOf('<');
            if (tagStart < 0)
            {
                return FailAtEnd("A quotation mark is missing.");
            }

            _input.Skip(tagStart);
            return Fail("A quotation mark is missing.");
        }

        if (!markup[..length].ContainsAny(SpecialValueCharacters))
        {
            value = _names.GetSharedString(_input.Read(length));
            _input.Skip(1);
            return true;
        }

        _value.Clear();
        var end = _input.Position + length;
        while (_input.Position < end)
        {
            var rest = _input.Rest[..(end - _input.Position)];
            if (!ReadValuePart(_input, rest, out var entity) || (entity is not null && !ExpandInValue(entity)))
            {
                return false;
            }
        }

        _input.Skip(1);
        value = _value.ToString();
        return true;
    }

    // Reads ordinary text, one white space character or one reference. If that is an entity with
    // more text, the caller has to expand it.
    private bool ReadValuePart(XmlInput input, ReadOnlySpan<char> rest, out XmlEntity? entity)
    {
        entity = null;
        var length = rest.IndexOfAny(SpecialValueCharacters);
        if (length != 0)
        {
            var text = length < 0
                ? rest
                : rest[..length];
            _value.Append(input.Read(text.Length));
            return true;
        }

        switch (rest[0])
        {
            case '<':
                return Fail("The value of an attribute must not contain '<'. The character is written as '&lt;'.");
            case '&' when rest is ['&', '#', ..]:
                if (!ReadCharacterReference(input, out var character))
                {
                    return false;
                }

                _value.Append(character);
                return true;
            case '&':
                return ReadEntityInValue(input, out entity);
            default:
                _value.Append(' ');
                input.Skip(1);
                return true;
        }
    }

    private bool ReadEntityInValue(XmlInput input, out XmlEntity? entity)
    {
        entity = null;
        if (!ReadEntityName(input, out var name))
        {
            return false;
        }

        if (FindFixedEntity(name) is { } text)
        {
            _value.Append(text);
            return true;
        }

        if (!FindEntity(name, out entity))
        {
            return false;
        }

        return entity is null or { Text: not null } || Fail($"The entity '{name}' is in another file, which is not possible in an attribute.");
    }

    // Entities can contain each other, and the depth depends on the document. So this is a loop
    // instead of a recursion.
    private bool ExpandInValue(XmlEntity entity)
    {
        var inputs = new Stack<XmlInput>();
        var next = entity;
        while (true)
        {
            if (next is not null)
            {
                if (!OpenEntity(next))
                {
                    return false;
                }

                inputs.Push(new XmlInput(next, 0));
            }

            while (inputs.Peek().IsAtEnd)
            {
                inputs.Pop().Entity!.IsOpen = false;
                if (inputs.Count == 0)
                {
                    return true;
                }
            }

            var input = inputs.Peek();
            if (!ReadValuePart(input, input.Rest, out next))
            {
                return false;
            }
        }
    }
}
