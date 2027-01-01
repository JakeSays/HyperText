/*
 * Copyright (C) 2013 Google, Inc. All Rights Reserved.
 *
 * Redistribution and use in source and binary forms, with or without
 * modification, are permitted provided that the following conditions
 * are met:
 * 1. Redistributions of source code must retain the above copyright
 *    notice, this list of conditions and the following disclaimer.
 * 2. Redistributions in binary form must reproduce the above copyright
 *    notice, this list of conditions and the following disclaimer in the
 *    documentation and/or other materials provided with the distribution.
 *
 * THIS SOFTWARE IS PROVIDED BY APPLE INC. ``AS IS'' AND ANY
 * EXPRESS OR IMPLIED WARRANTIES, INCLUDING, BUT NOT LIMITED TO, THE
 * IMPLIED WARRANTIES OF MERCHANTABILITY AND FITNESS FOR A PARTICULAR
 * PURPOSE ARE DISCLAIMED.  IN NO EVENT SHALL APPLE INC. OR
 * CONTRIBUTORS BE LIABLE FOR ANY DIRECT, INDIRECT, INCIDENTAL, SPECIAL,
 * EXEMPLARY, OR CONSEQUENTIAL DAMAGES (INCLUDING, BUT NOT LIMITED TO,
 * PROCUREMENT OF SUBSTITUTE GOODS OR SERVICES; LOSS OF USE, DATA, OR
 * PROFITS; OR BUSINESS INTERRUPTION) HOWEVER CAUSED AND ON ANY THEORY
 * OF LIABILITY, WHETHER IN CONTRACT, STRICT LIABILITY, OR TORT
 * (INCLUDING NEGLIGENCE OR OTHERWISE) ARISING IN ANY WAY OUT OF THE USE
 * OF THIS SOFTWARE, EVEN IF ADVISED OF THE POSSIBILITY OF SUCH DAMAGE.
 */
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Diagnostics;

namespace HyperText.Parsing;

/// <summary>
/// One piece of HTML: a tag, a text, a comment or another <see cref="HtmlTokenKind" />.
/// </summary>
/// <remarks>
/// <see cref="HtmlTokenizer" /> fills the same instance again for every token, so that it does not
/// need new memory. All texts are only valid until the next token. To keep one, call its method
/// <c>ToString</c>.
/// </remarks>
public sealed class HtmlToken
{
    private const int InitialAttributeCapacity = 8;

    // The name of a tag or doctype, or the content of text, a comment or a processing instruction.
    private readonly CharacterBuffer _data = new();

    private readonly CharacterBuffer _target = new();
    private readonly CharacterBuffer _publicIdentifier = new();
    private readonly CharacterBuffer _systemIdentifier = new();

    // The names and values of all attributes, one after the other.
    private readonly CharacterBuffer _attributeText = new();

    private HtmlTokenAttribute[] _attributes = [];

    /// <summary>What the token is.</summary>
    public HtmlTokenKind Kind { get; private set; }

    /// <summary>
    /// The name of a tag or doctype, in which the letters A to Z are in lower case. For all other
    /// kinds, it is empty.
    /// </summary>
    public ReadOnlySpan<char> Name => Kind is HtmlTokenKind.StartTag or HtmlTokenKind.EndTag or HtmlTokenKind.Doctype
        ? _data.Text
        : default;

    /// <summary>
    /// The content of a text, a comment or a processing instruction. For all other kinds, it is
    /// empty. Every line break is a single U+000A.
    /// </summary>
    public ReadOnlySpan<char> Data => Kind is HtmlTokenKind.Text or HtmlTokenKind.Comment or HtmlTokenKind.ProcessingInstruction
        ? _data.Text
        : default;

    /// <summary>
    /// The name at the start of a processing instruction. For all other kinds, it is empty.
    /// </summary>
    public ReadOnlySpan<char> Target => _target.Text;

    /// <summary>
    /// Whether a slash is at the end of the tag. In HTML, it does not have any effect. In SVG and
    /// MathML, it ends the element.
    /// </summary>
    public bool IsSelfClosing { get; private set; }

    /// <summary>
    /// The number of attributes in a tag. If a name is in the tag several times, each one counts.
    /// </summary>
    public int AttributeCount { get; private set; }

    /// <summary>
    /// Whether a doctype is damaged, so that browsers display the document like those from the
    /// time before the standards (quirks mode).
    /// </summary>
    public bool ForcesQuirks { get; private set; }

    /// <summary>
    /// Whether a doctype contains a public identifier. An empty identifier and a missing one can
    /// lead to different modes of a document.
    /// </summary>
    public bool HasPublicIdentifier { get; private set; }

    /// <summary>
    /// Whether a doctype contains a system identifier, which can also be empty.
    /// </summary>
    public bool HasSystemIdentifier { get; private set; }

    /// <summary>
    /// The public identifier of a doctype, such as <c>-//W3C//DTD XHTML 1.0 Strict//EN</c>, or an
    /// empty text.
    /// </summary>
    public ReadOnlySpan<char> PublicIdentifier => _publicIdentifier.Text;

    /// <summary>
    /// The system identifier of a doctype, which is the URI of a DTD, or an empty text.
    /// </summary>
    public ReadOnlySpan<char> SystemIdentifier => _systemIdentifier.Text;

    // Only the tokenizer creates tokens.
    internal HtmlToken()
    {
    }

    /// <summary>Returns the name of an attribute.</summary>
    /// <param name="index">The position in the tag, starting with 0.</param>
    /// <returns>The name, in which the letters A to Z are in lower case.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The tag has fewer attributes.</exception>
    public ReadOnlySpan<char> GetAttributeName(int index)
    {
        ref readonly var attribute = ref GetAttribute(index);
        return _attributeText.Text.Slice(attribute.NameStart, attribute.NameLength);
    }

    /// <summary>Returns the value of an attribute.</summary>
    /// <param name="index">The position in the tag, starting with 0.</param>
    /// <returns>
    /// The value, or an empty text if the attribute only has a name. Character references are
    /// already replaced.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException">The tag has fewer attributes.</exception>
    public ReadOnlySpan<char> GetAttributeValue(int index)
    {
        ref readonly var attribute = ref GetAttribute(index);
        return _attributeText.Text.Slice(attribute.ValueStart, attribute.ValueLength);
    }

    /// <summary>
    /// Finds an attribute by its name. If the name is in the tag several times, the first one
    /// counts, as in browsers.
    /// </summary>
    /// <param name="name">The name in lower case.</param>
    /// <returns>The position in the tag, or -1 if the attribute is missing.</returns>
    public int FindAttribute(ReadOnlySpan<char> name)
    {
        for (var i = 0; i < AttributeCount; i++)
        {
            if (GetAttributeName(i).SequenceEqual(name))
            {
                return i;
            }
        }

        return -1;
    }

    internal void Clear()
    {
        Kind = HtmlTokenKind.None;
        _data.Clear();
        _target.Clear();
        _publicIdentifier.Clear();
        _systemIdentifier.Clear();
        _attributeText.Clear();
        IsSelfClosing = false;
        AttributeCount = 0;
        ForcesQuirks = false;
        HasPublicIdentifier = false;
        HasSystemIdentifier = false;
    }

    internal void Begin(HtmlTokenKind kind)
    {
        Debug.Assert(Kind is HtmlTokenKind.None, "The previous token has to be cleared first.");
        Kind = kind;
    }

    // Text can continue a text token, so callers need not know whether one has started.
    internal void AppendText(char character)
    {
        Debug.Assert(Kind is HtmlTokenKind.None or HtmlTokenKind.Text, "Another token is unfinished.");
        Kind = HtmlTokenKind.Text;
        _data.Append(character);
    }

    internal void AppendText(ReadOnlySpan<char> text)
    {
        Debug.Assert(Kind is HtmlTokenKind.None or HtmlTokenKind.Text, "Another token is unfinished.");
        Kind = HtmlTokenKind.Text;
        _data.Append(text);
    }

    internal void AppendToName(char character)
    {
        _data.AppendLowercase(character);
    }

    internal void AppendToName(ReadOnlySpan<char> text)
    {
        _data.AppendLowercase(text);
    }

    internal void AppendToData(char character)
    {
        _data.Append(character);
    }

    internal void AppendToData(ReadOnlySpan<char> text)
    {
        _data.Append(text);
    }

    internal void AppendToTarget(char character)
    {
        _target.Append(character);
    }

    internal void MarkSelfClosing()
    {
        IsSelfClosing = true;
    }

    internal void BeginAttribute()
    {
        if (AttributeCount == _attributes.Length)
        {
            Array.Resize(ref _attributes, Math.Max(InitialAttributeCapacity, 2 * _attributes.Length));
        }

        _attributes[AttributeCount] = new HtmlTokenAttribute { NameStart = _attributeText.Length };
        AttributeCount++;
    }

    internal void AppendToAttributeName(char character)
    {
        _attributeText.AppendLowercase(character);
        _attributes[AttributeCount - 1].NameLength++;
    }

    internal void AppendToAttributeName(ReadOnlySpan<char> text)
    {
        _attributeText.AppendLowercase(text);
        _attributes[AttributeCount - 1].NameLength += text.Length;
    }

    internal void AppendToAttributeValue(char character)
    {
        BeginAttributeValue();
        _attributeText.Append(character);
        _attributes[AttributeCount - 1].ValueLength++;
    }

    internal void AppendToAttributeValue(ReadOnlySpan<char> text)
    {
        BeginAttributeValue();
        _attributeText.Append(text);
        _attributes[AttributeCount - 1].ValueLength += text.Length;
    }

    internal void ForceQuirks()
    {
        ForcesQuirks = true;
    }

    internal void BeginPublicIdentifier()
    {
        HasPublicIdentifier = true;
    }

    internal void AppendToPublicIdentifier(char character)
    {
        _publicIdentifier.Append(character);
    }

    internal void AppendToPublicIdentifier(ReadOnlySpan<char> text)
    {
        _publicIdentifier.Append(text);
    }

    internal void BeginSystemIdentifier()
    {
        HasSystemIdentifier = true;
    }

    internal void AppendToSystemIdentifier(char character)
    {
        _systemIdentifier.Append(character);
    }

    internal void AppendToSystemIdentifier(ReadOnlySpan<char> text)
    {
        _systemIdentifier.Append(text);
    }

    private ref readonly HtmlTokenAttribute GetAttribute(int index)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, AttributeCount);
        return ref _attributes[index];
    }

    private void BeginAttributeValue()
    {
        ref var attribute = ref _attributes[AttributeCount - 1];
        if (attribute.ValueLength == 0)
        {
            attribute.ValueStart = _attributeText.Length;
        }
    }
}
