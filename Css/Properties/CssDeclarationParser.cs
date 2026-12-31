// Copyright 2015 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using HyperText.Css.Rules;
using HyperText.Css.Syntax;
using HyperText.Css.Values;

namespace HyperText.Css.Properties;

// Reads declarations of properties. The descriptors of rules such as "@font-face" have a parser of
// their own.
internal sealed class CssDeclarationParser
{
    private readonly CssTokenStream _stream;
    private readonly CssValueReader _values;
    private readonly CssShorthandReader _shorthands;

    public CssDeclarationParser(CssTokenStream stream, CssParserContext context)
    {
        _stream = stream;
        _values = new CssValueReader(stream, context, context.ValueMode);
        _shorthands = new CssShorthandReader(stream, _values);
    }

    // The next token is the name of the property. If the result is false, the output is the same as
    // before, and the stream can be anywhere in the declaration.
    public bool Read(CssRuleKind rule, List<CssDeclaration> output)
    {
        var name = _stream.ReadAndSkipWhiteSpace().Text;
        if (_stream.Peek().Kind is not CssTokenKind.Colon)
        {
            return false;
        }

        _stream.ReadAndSkipWhiteSpace();
        var allowsImportant = rule is not (CssRuleKind.Keyframe or CssRuleKind.PositionTry);
        if (CssIdentifierRules.IsCustomProperty(name.Span))
        {
            return rule is CssRuleKind.Style or CssRuleKind.Scope or CssRuleKind.Keyframe
                && ReadCustomProperty(name.ToString(), allowsImportant, output);
        }

        if (FindProperty(name.Span) is not { } property)
        {
            return false;
        }

        // Chromium does not check the rule for words such as "inherit".
        return IsAllowed(property, rule)
            ? ReadValue(property, name.Span, allowsImportant, output)
            : ReadUniversalValue(property, output);
    }

    // The result is null for an unknown property.
    public static CssPropertyId? FindProperty(ReadOnlySpan<char> name)
    {
        if (name.Length > CssProperties.MaximumNameLength)
        {
            return null;
        }

        Span<char> lowercaseName = stackalloc char[CssProperties.MaximumNameLength];
        CssCharacters.ToLowercase(name, lowercaseName);
        return CssProperties.Find(lowercaseName[..name.Length]);
    }

    // Reads the value of a property, starting after the colon.
    public bool ReadValue(CssPropertyId property, ReadOnlySpan<char> name, bool allowsImportant, List<CssDeclaration> output)
    {
        if (ReadUniversalValue(property, output))
        {
            return true;
        }

        if (property is CssPropertyId.All)
        {
            return ReadReference(property, output);
        }

        var start = _stream.Position;
        var isAlias = !name.Equals(CssProperties.GetName(property), StringComparison.OrdinalIgnoreCase);
        var isValid = CssProperties.IsShorthand(property)
            ? ReadShorthand(property, isAlias, allowsImportant, output)
            : ReadLonghand(property, isAlias, allowsImportant, output);
        if (isValid)
        {
            return true;
        }

        _stream.Restore(start);
        return ReadReference(property, output);
    }

    // Reads a word that every property has. In Chromium, "!important" can follow it in every rule.
    private bool ReadUniversalValue(CssPropertyId property, List<CssDeclaration> output)
    {
        if (_values.ReadUniversalKeyword(true, out var isImportant) is not { } keyword)
        {
            return false;
        }

        AddAll(property, keyword, isImportant, false, output);
        return true;
    }

    private static bool IsAllowed(CssPropertyId property, CssRuleKind rule)
    {
        if (rule is CssRuleKind.Keyframe)
        {
            return !HasTrait(property, CssPropertyTraits.NotInKeyframes);
        }

        // The property "all" is not possible here, and a shorthand is if all of its properties are.
        return rule is not CssRuleKind.PositionTry
            || (property is not CssPropertyId.All && !LacksTrait(property, CssPropertyTraits.InPositionTry));
    }

    private static bool HasTrait(CssPropertyId property, CssPropertyTraits trait)
    {
        if (property is CssPropertyId.All)
        {
            return false;
        }

        if (!CssProperties.IsShorthand(property))
        {
            return (CssProperties.GetTraits(property) & trait) != 0;
        }

        foreach (var longhand in CssProperties.GetLonghands(property))
        {
            if ((CssProperties.GetTraits(longhand) & trait) != 0)
            {
                return true;
            }
        }

        return false;
    }

    private static bool LacksTrait(CssPropertyId property, CssPropertyTraits trait)
    {
        if (!CssProperties.IsShorthand(property))
        {
            return (CssProperties.GetTraits(property) & trait) == 0;
        }

        foreach (var longhand in CssProperties.GetLonghands(property))
        {
            if ((CssProperties.GetTraits(longhand) & trait) == 0)
            {
                return true;
            }
        }

        return false;
    }

    private bool ReadCustomProperty(string name, bool allowsImportant, List<CssDeclaration> output)
    {
        if (_values.ReadCustomProperty(allowsImportant, out var isImportant) is not { } value)
        {
            return false;
        }

        output.Add(new CssDeclaration(name, value, isImportant));
        return true;
    }

    private bool ReadLonghand(CssPropertyId property, bool isAlias, bool allowsImportant, List<CssDeclaration> output)
    {
        _values.Start(property, isAlias);
        if (_values.ReadLonghand(property) is not { } value)
        {
            return false;
        }

        var isImportant = allowsImportant && _values.SkipImportant();
        _stream.SkipWhiteSpace();
        if (!_stream.IsAtEnd)
        {
            return false;
        }

        output.Add(new CssDeclaration(property, value, isImportant));
        return true;
    }

    private bool ReadShorthand(CssPropertyId property, bool isAlias, bool allowsImportant, List<CssDeclaration> output)
    {
        var count = output.Count;
        _values.Start(property, isAlias);
        if (_shorthands.Read(property, isAlias, output))
        {
            var isImportant = allowsImportant && _values.SkipImportant();
            _stream.SkipWhiteSpace();
            if (_stream.IsAtEnd)
            {
                if (isImportant)
                {
                    MarkImportant(output, count);
                }

                return true;
            }
        }

        output.RemoveRange(count, output.Count - count);
        return false;
    }

    private static void MarkImportant(List<CssDeclaration> output, int start)
    {
        for (var i = start; i < output.Count; i++)
        {
            output[i] = new CssDeclaration(output[i].Property, output[i].Value, true, output[i].Shorthand, output[i].IsImplicit);
        }
    }

    // Reads a value with "var()" or a similar function. Whether the rest of it is valid is only
    // known for a certain element.
    private bool ReadReference(CssPropertyId property, List<CssDeclaration> output)
    {
        const CssUnparsedOptions Options = CssUnparsedOptions.RequiresReference
            | CssUnparsedOptions.IsRestricted
            | CssUnparsedOptions.AllowsImportant;
        if (_values.ReadUnparsed(Options, out var isImportant) is not { } value)
        {
            return false;
        }

        if (property is not CssPropertyId.All && CssProperties.IsShorthand(property))
        {
            AddAll(property, new CssPendingValue(property, value), isImportant, false, output);
        }
        else
        {
            output.Add(new CssDeclaration(property, value, isImportant));
        }

        return true;
    }

    // Adds the same value for all properties of a shorthand, or for the property itself.
    private static void AddAll(CssPropertyId property, CssValue value, bool isImportant, bool isImplicit, List<CssDeclaration> output)
    {
        if (property is CssPropertyId.All || !CssProperties.IsShorthand(property))
        {
            output.Add(new CssDeclaration(property, value, isImportant));
            return;
        }

        foreach (var longhand in CssProperties.GetLonghands(property))
        {
            output.Add(new CssDeclaration(longhand, value, isImportant, property, isImplicit));
        }
    }
}
