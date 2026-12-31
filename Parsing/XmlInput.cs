using System;
using HyperText.Dom;

namespace HyperText.Parsing;

// The text that the XML parser is in: the markup itself, or an entity inside of it.
internal sealed class XmlInput
{
    private readonly string _text;

    // The text ends in front of the first character that is not valid.
    private readonly int _end;

    public XmlEntity? Entity { get; }

    // How many elements were open at the start. An entity cannot close them.
    public int OpenElementCount { get; }

    public int Position { get; private set; }

    public bool IsAtEnd => Position >= _end;

    public char Current => _text[Position];

    public ReadOnlySpan<char> Rest => _text.AsSpan(Position.._end);

    public ReadOnlySpan<char> TextBefore => _text.AsSpan(..Position);

    // The character that ends the text early, or null. For a pair of surrogates that is not
    // complete, this is its half.
    public char? InvalidCharacter => _end < _text.Length
        ? _text[_end]
        : null;

    public XmlInput(string markup)
    {
        _text = markup;
        var invalidPosition = XmlCharacters.FindInvalidCharacter(markup);
        _end = invalidPosition < 0
            ? markup.Length
            : invalidPosition;
    }

    // The text of an entity comes from the markup or from character references, which are both
    // valid.
    public XmlInput(XmlEntity entity, int openElementCount)
    {
        _text = entity.Text!;
        _end = _text.Length;
        Entity = entity;
        OpenElementCount = openElementCount;
    }

    public void Skip(int length)
    {
        Position += length;
    }

    public void SkipToEnd()
    {
        Position = _end;
    }

    public bool StartsWith(string text)
    {
        return Rest.StartsWith(text, StringComparison.Ordinal);
    }

    // The result is true if the text was there.
    public bool SkipText(string text)
    {
        if (!StartsWith(text))
        {
            return false;
        }

        Position += text.Length;
        return true;
    }

    // The result is true if there was any.
    public bool SkipWhiteSpace()
    {
        var length = Rest.IndexOfAnyExcept(XmlCharacters.WhiteSpace);
        if (length < 0)
        {
            length = Rest.Length;
        }

        Position += length;
        return length > 0;
    }

    public ReadOnlySpan<char> Read(int length)
    {
        var text = Rest[..length];
        Position += length;
        return text;
    }

    // The result is empty if there is something else than a name.
    public ReadOnlySpan<char> ReadName()
    {
        return Read(XmlCharacters.GetNameLength(Rest));
    }

    public ReadOnlySpan<char> ReadToken()
    {
        return Read(XmlCharacters.GetTokenLength(Rest));
    }
}
