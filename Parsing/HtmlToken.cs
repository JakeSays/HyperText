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

// One piece of markup. The tokenizer fills the same instance again for every token, so the spans
// are only valid until the next one.
internal sealed class HtmlToken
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

    public HtmlTokenKind Kind { get; private set; }

    public ReadOnlySpan<char> Name
    {
        get
        {
            Debug.Assert(Kind is HtmlTokenKind.StartTag or HtmlTokenKind.EndTag or HtmlTokenKind.Doctype, "Only tags and doctypes have a name.");
            return _data.Text;
        }
    }

    public ReadOnlySpan<char> Data
    {
        get
        {
            Debug.Assert(Kind is HtmlTokenKind.Text or HtmlTokenKind.Comment or HtmlTokenKind.ProcessingInstruction, "Tags and doctypes have a name instead.");
            return _data.Text;
        }
    }

    public ReadOnlySpan<char> Target => _target.Text;

    public bool IsSelfClosing { get; private set; }

    public int AttributeCount { get; private set; }

    public bool ForcesQuirks { get; private set; }

    // An empty identifier and a missing one can lead to different rendering modes.
    public bool HasPublicIdentifier { get; private set; }

    public bool HasSystemIdentifier { get; private set; }

    public ReadOnlySpan<char> PublicIdentifier => _publicIdentifier.Text;

    public ReadOnlySpan<char> SystemIdentifier => _systemIdentifier.Text;

    // The list can contain the same name more than once. Only the first one counts.
    public ReadOnlySpan<char> GetAttributeName(int index)
    {
        ref readonly var attribute = ref GetAttribute(index);
        return _attributeText.Text.Slice(attribute.NameStart, attribute.NameLength);
    }

    public ReadOnlySpan<char> GetAttributeValue(int index)
    {
        ref readonly var attribute = ref GetAttribute(index);
        return _attributeText.Text.Slice(attribute.ValueStart, attribute.ValueLength);
    }

    public void Clear()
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

    public void Begin(HtmlTokenKind kind)
    {
        Debug.Assert(Kind is HtmlTokenKind.None, "The previous token has to be cleared first.");
        Kind = kind;
    }

    // Text can continue a text token, so callers need not know whether one has started.
    public void AppendText(char character)
    {
        Debug.Assert(Kind is HtmlTokenKind.None or HtmlTokenKind.Text, "Another token is unfinished.");
        Kind = HtmlTokenKind.Text;
        _data.Append(character);
    }

    public void AppendText(ReadOnlySpan<char> text)
    {
        Debug.Assert(Kind is HtmlTokenKind.None or HtmlTokenKind.Text, "Another token is unfinished.");
        Kind = HtmlTokenKind.Text;
        _data.Append(text);
    }

    public void AppendToName(char character)
    {
        _data.AppendLowercase(character);
    }

    public void AppendToName(ReadOnlySpan<char> text)
    {
        _data.AppendLowercase(text);
    }

    public void AppendToData(char character)
    {
        _data.Append(character);
    }

    public void AppendToData(ReadOnlySpan<char> text)
    {
        _data.Append(text);
    }

    public void AppendToTarget(char character)
    {
        _target.Append(character);
    }

    public void MarkSelfClosing()
    {
        IsSelfClosing = true;
    }

    public void BeginAttribute()
    {
        if (AttributeCount == _attributes.Length)
        {
            Array.Resize(ref _attributes, Math.Max(InitialAttributeCapacity, 2 * _attributes.Length));
        }

        _attributes[AttributeCount] = new HtmlTokenAttribute { NameStart = _attributeText.Length };
        AttributeCount++;
    }

    public void AppendToAttributeName(char character)
    {
        _attributeText.AppendLowercase(character);
        _attributes[AttributeCount - 1].NameLength++;
    }

    public void AppendToAttributeName(ReadOnlySpan<char> text)
    {
        _attributeText.AppendLowercase(text);
        _attributes[AttributeCount - 1].NameLength += text.Length;
    }

    public void AppendToAttributeValue(char character)
    {
        BeginAttributeValue();
        _attributeText.Append(character);
        _attributes[AttributeCount - 1].ValueLength++;
    }

    public void AppendToAttributeValue(ReadOnlySpan<char> text)
    {
        BeginAttributeValue();
        _attributeText.Append(text);
        _attributes[AttributeCount - 1].ValueLength += text.Length;
    }

    public void ForceQuirks()
    {
        ForcesQuirks = true;
    }

    public void BeginPublicIdentifier()
    {
        HasPublicIdentifier = true;
    }

    public void AppendToPublicIdentifier(char character)
    {
        _publicIdentifier.Append(character);
    }

    public void AppendToPublicIdentifier(ReadOnlySpan<char> text)
    {
        _publicIdentifier.Append(text);
    }

    public void BeginSystemIdentifier()
    {
        HasSystemIdentifier = true;
    }

    public void AppendToSystemIdentifier(char character)
    {
        _systemIdentifier.Append(character);
    }

    public void AppendToSystemIdentifier(ReadOnlySpan<char> text)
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
