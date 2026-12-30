// Copyright 2014 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Immutable;
using HyperText.Css.Conditions;
using HyperText.Css.Properties;
using HyperText.Css.Syntax;
using HyperText.Css.Values;

namespace HyperText.Css.Rules;

// Rules that do not contain other rules, and the few with a content of their own.
internal sealed partial class CssRuleParser
{
    private const double MaximumPercentage = 100;

    private CssImportRule? ReadImport(int start)
    {
        if (_values.ReadUrlOrString() is not { } address)
        {
            SkipRule();
            return null;
        }

        var layer = ReadImportLayer();
        string? condition = null;
        var isSupported = true;
        if (_values.PeekFunction() is CssValueKeyword.Supports)
        {
            if (ReadImportCondition(out condition) is not { } result)
            {
                SkipRule();
                return null;
            }

            isSupported = result;
            _stream.SkipWhiteSpace();
        }

        CssMediaQueryList media;
        using (_stream.AddBoundary(CssTokenKind.LeftBrace))
        using (_stream.AddBoundary(CssTokenKind.Semicolon))
        {
            media = CssMediaQueryList.Read(_stream, _context);
        }

        return SkipEndOfRule()
            ? new CssImportRule(GetRange(start), address, layer, condition, isSupported, media)
            : null;
    }

    // Reads "layer" or "layer(name)". An invalid name makes the function an unknown media query.
    private string? ReadImportLayer()
    {
        if (_values.SkipKeyword(CssValueKeyword.Layer))
        {
            return "";
        }

        if (_values.PeekFunction() is not CssValueKeyword.Layer)
        {
            return null;
        }

        string? name;
        using (var block = _stream.EnterTentativeBlock())
        {
            _stream.SkipWhiteSpace();
            name = ReadLayerName();
            if (name is null || !block.Complete())
            {
                return null;
            }
        }

        _stream.SkipWhiteSpace();
        return name;
    }

    // The function contains a declaration or a condition. The result is null if there is an error.
    private bool? ReadImportCondition(out string condition)
    {
        condition = "";
        using var block = _stream.EnterBlock();
        _stream.SkipWhiteSpace();
        var start = _stream.Position;
        var textStart = _stream.NextStart;
        var parser = new CssSupportsParser(_stream, _context, _namespaces);
        bool? isSupported = parser.ReadDeclaration();
        if (isSupported is false)
        {
            _stream.Restore(start);
            isSupported = parser.Read();
        }

        condition = _stream.GetCompleteText(_stream.GetText(textStart, int.Max(_stream.Position - textStart, 0)));
        return isSupported;
    }

    private CssNamespaceRule? ReadNamespace(int start)
    {
        string? prefix = null;
        if (_stream.Peek().Kind is CssTokenKind.Identifier)
        {
            prefix = _stream.ReadAndSkipWhiteSpace().Text.ToString();
        }

        // Options for a request do not have a meaning here.
        if (_values.ReadUrlOrString() is not { Options: null } address)
        {
            SkipRule();
            return null;
        }

        if (!SkipEndOfRule())
        {
            return null;
        }

        if (prefix is null)
        {
            _namespaces.Default = address.Address;
        }
        else
        {
            _namespaces.Add(prefix, address.Address);
        }

        return new CssNamespaceRule(GetRange(start), prefix, address.Address);
    }

    private CssKeyframesRule? ReadKeyframes(int start, bool hasOldName)
    {
        if (ReadKeyframesName() is not { } name)
        {
            SkipRule();
            return null;
        }

        if (!IsAtBlock())
        {
            return null;
        }

        var keyframes = ImmutableArray.CreateBuilder<CssKeyframeRule>();
        using (_stream.EnterBlock())
        {
            foreach (var rule in ReadRules(GetFlags(CssRuleKind.Keyframe), CssNestingKind.None))
            {
                if (rule is CssKeyframeRule keyframe)
                {
                    keyframes.Add(keyframe);
                }
            }
        }

        return new CssKeyframesRule(GetRange(start), name, hasOldName, keyframes.DrainToImmutable());
    }

    // Old pages have the name in quotes.
    private string? ReadKeyframesName()
    {
        if (_values.ReadString() is { } text)
        {
            return text.Text.Length == 0
                ? null
                : text.Text;
        }

        return _values.PeekKeyword() is CssValueKeyword.None
            ? null
            : _values.ReadIdentifier()?.Name;
    }

    private CssKeyframeRule? ReadKeyframe()
    {
        var start = _stream.NextStart;
        var offsets = ReadKeyframeOffsets();
        _stream.SkipWhiteSpace();
        if (_stream.Peek().Kind is not CssTokenKind.LeftBrace)
        {
            offsets = [];
            _stream.SkipUntil(CssTokenKind.LeftBrace);
        }

        if (offsets.IsEmpty)
        {
            SkipBlock();
            return null;
        }

        var declarations = ReadDeclarationBlock(CssRuleKind.Keyframe);
        return new CssKeyframeRule(GetRange(start), offsets, declarations);
    }

    // The result is empty if there is an error.
    private ImmutableArray<CssKeyframeOffset> ReadKeyframeOffsets()
    {
        var offsets = ImmutableArray.CreateBuilder<CssKeyframeOffset>(1);
        do
        {
            if (ReadKeyframeOffset() is not { } offset)
            {
                return [];
            }

            offsets.Add(offset);
        }
        while (_values.SkipComma());

        return offsets.DrainToImmutable();
    }

    private CssKeyframeOffset? ReadKeyframeOffset()
    {
        if (_stream.Peek().Kind is CssTokenKind.Percentage)
        {
            var percentage = _stream.ReadAndSkipWhiteSpace().Number;
            return percentage is >= 0 and <= MaximumPercentage
                ? new CssKeyframeOffset(null, percentage)
                : null;
        }

        if (_values.ReadKeyword(CssValueKeyword.From, CssValueKeyword.To) is { } word)
        {
            var percentage = word.Keyword is CssValueKeyword.From
                ? 0
                : MaximumPercentage;
            return new CssKeyframeOffset(null, percentage);
        }

        return _values.ReadTimelineRangeName() is { } range && _values.ReadPercentage(CssNumberRange.All) is CssNumericValue number
            ? new CssKeyframeOffset(range.Keyword, number.Number)
            : null;
    }

    // Reads "name:first", where both parts are optional.
    private CssPageRule? ReadPage(int start)
    {
        string? name = null;
        if (_stream.Peek().Kind is CssTokenKind.Identifier)
        {
            name = _stream.Read().Text.ToString();
        }

        CssPagePosition? position = CssPagePosition.All;
        if (_stream.Peek().Kind is CssTokenKind.Colon)
        {
            _stream.Read();
            position = ReadPagePosition();
        }

        if (position is null)
        {
            SkipRule();
            return null;
        }

        if (!IsAtBlock())
        {
            return null;
        }

        var content = new BlockContent();
        using (_stream.EnterBlock())
        {
            ReadBlockContent(CssRuleKind.Page, CssNestingKind.None, content);
        }

        var margins = ImmutableArray.CreateBuilder<CssPageMarginRule>(content.Rules.Count);
        foreach (var rule in content.Rules)
        {
            margins.Add((CssPageMarginRule)rule);
        }

        return new CssPageRule(
            GetRange(start),
            name,
            position.Value,
            content.CombineDeclarations(_context.IsQuirksMode),
            margins.DrainToImmutable());
    }

    private CssPagePosition? ReadPagePosition()
    {
        if (_stream.Peek().Kind is not CssTokenKind.Identifier)
        {
            return null;
        }

        return CssCharacters.ToLowercase(_stream.Read().Text.ToString()) switch
        {
            "first" => CssPagePosition.First,
            "left" => CssPagePosition.Left,
            "right" => CssPagePosition.Right,
            _ => null,
        };
    }

    private CssPageMarginRule? ReadPageMargin(int start, string name)
    {
        if (!IsAtBlock())
        {
            return null;
        }

        var declarations = ReadDeclarationBlock(CssRuleKind.PageMargin);
        return new CssPageMarginRule(GetRange(start), CssCharacters.ToLowercase(name), declarations);
    }

    private CssPositionTryRule? ReadPositionTry(int start)
    {
        if (_values.ReadDashedIdentifier() is not { } name)
        {
            SkipRule();
            return null;
        }

        if (!IsAtBlock())
        {
            return null;
        }

        var declarations = ReadDeclarationBlock(CssRuleKind.PositionTry);
        return new CssPositionTryRule(GetRange(start), name, declarations);
    }

    // Reads the block of a rule that only has descriptors.
    private CssDescriptorRule? ReadDescriptors(int start, CssRuleKind kind, string name)
    {
        if (!IsAtBlock())
        {
            return null;
        }

        var descriptors = ReadDescriptorBlock(kind);
        return new CssDescriptorRule(GetRange(start), kind, name, descriptors);
    }

    private ImmutableArray<CssDescriptorValue> ReadDescriptorBlock(CssRuleKind kind)
    {
        var content = new BlockContent();
        using (_stream.EnterBlock())
        {
            ReadBlockContent(kind, CssNestingKind.None, content);
        }

        return [.. content.Descriptors];
    }

    private CssDescriptorRule? ReadFontPaletteValues(int start)
    {
        if (_values.ReadDashedIdentifier() is { } name)
        {
            return ReadDescriptors(start, CssRuleKind.FontPaletteValues, name);
        }

        SkipRule();
        return null;
    }

    // Other styles depend on these few, so a page cannot define them again.
    private CssDescriptorRule? ReadCounterStyle(int start)
    {
        var isReserved = _context.ValueMode is not CssValueMode.BuiltIn && _values.PeekKeyword() is
            CssValueKeyword.Decimal or
            CssValueKeyword.Disc or
            CssValueKeyword.Circle or
            CssValueKeyword.Square or
            CssValueKeyword.DisclosureOpen or
            CssValueKeyword.DisclosureClosed;
        if (!isReserved && _values.ReadCounterStyleName() is { } name)
        {
            return ReadDescriptors(start, CssRuleKind.CounterStyle, name.Name);
        }

        SkipRule();
        return null;
    }

    private CssPropertyRule? ReadCustomProperty(int start)
    {
        if (_stream.Peek().Kind is not CssTokenKind.Identifier || !CssIdentifierRules.IsCustomProperty(_stream.Peek().Text.Span))
        {
            SkipRule();
            return null;
        }

        var name = _stream.ReadAndSkipWhiteSpace().Text.ToString();
        if (ReadDescriptors(start, CssRuleKind.Property, name) is not { } rule)
        {
            return null;
        }

        // All parts are necessary, and the initial value has to match the syntax.
        if (rule.Find(CssDescriptor.Syntax) is not CssStringValue syntaxText
            || rule.Find(CssDescriptor.Inherits) is not CssKeywordValue inherits
            || CssSyntax.Parse(syntaxText.Text) is not { } syntax)
        {
            return null;
        }

        CssValue? initialValue = null;
        if (rule.Find(CssDescriptor.InitialValue) is CssUnparsedValue text)
        {
            initialValue = CssValueReader.ReadSyntax(syntax, text.Text, _context);
            if (initialValue is null || !initialValue.IsIndependent)
            {
                return null;
            }
        }
        else if (!syntax.IsUniversal)
        {
            return null;
        }

        return new CssPropertyRule(rule.Range, name, syntax, inherits.Keyword is CssValueKeyword.True, initialValue);
    }

    private CssFunctionRule? ReadFunction(int start)
    {
        if (_stream.Peek().Kind is not CssTokenKind.Function)
        {
            SkipRule();
            return null;
        }

        var name = _stream.Peek().Text.ToString();
        ImmutableArray<CssFunctionParameter>? parameters;
        using (_stream.EnterBlock())
        {
            parameters = ReadFunctionParameters();
        }

        _stream.SkipWhiteSpace();
        var returnType = CssSyntax.Universal;
        if (_values.SkipKeyword(CssValueKeyword.Returns))
        {
            returnType = ReadFunctionType();
        }

        if (parameters is null || returnType is null)
        {
            SkipRule();
            return null;
        }

        if (!IsAtBlock())
        {
            return null;
        }

        var content = new BlockContent();
        using (_stream.EnterBlock())
        {
            ReadBlockContent(CssRuleKind.Function, CssNestingKind.Function, content, true);
        }

        return new CssFunctionRule(GetRange(start), name, parameters.Value, returnType, content.Rules.DrainToImmutable());
    }

    // Reads "--name type: default" with commas between the parameters. The result is null if there is an error.
    private ImmutableArray<CssFunctionParameter>? ReadFunctionParameters()
    {
        _stream.SkipWhiteSpace();
        if (_stream.IsAtEnd)
        {
            return [];
        }

        var parameters = ImmutableArray.CreateBuilder<CssFunctionParameter>();
        do
        {
            if (_stream.Peek().Kind is not CssTokenKind.Identifier || !CssIdentifierRules.IsCustomProperty(_stream.Peek().Text.Span))
            {
                return null;
            }

            var name = _stream.ReadAndSkipWhiteSpace().Text.ToString();
            var type = ReadFunctionType();
            CssUnparsedValue? defaultValue = null;
            if (_stream.Peek().Kind is CssTokenKind.Colon)
            {
                _stream.ReadAndSkipWhiteSpace();
                using (_stream.AddBoundary(CssTokenKind.Comma))
                {
                    defaultValue = _values.ReadUnparsed(CssUnparsedOptions.None, out _);
                }
            }

            var isInvalid = type is not null
                && defaultValue is { HasReferences: false }
                && CssValueReader.ReadSyntax(type, defaultValue.Text, _context) is null;
            if (isInvalid)
            {
                return null;
            }

            parameters.Add(new CssFunctionParameter(name, type ?? CssSyntax.Universal, defaultValue));
        }
        while (_values.SkipComma());

        return _stream.IsAtEnd
            ? parameters.DrainToImmutable()
            : null;
    }

    // A single type can lack the function "type()" around it.
    private CssSyntax? ReadFunctionType()
    {
        if (_values.PeekFunction() is not CssValueKeyword.Type)
        {
            return CssSyntax.ReadSingle(_stream);
        }

        CssSyntax? type;
        using (var block = _stream.EnterTentativeBlock())
        {
            _stream.SkipWhiteSpace();
            type = CssSyntax.Read(_stream);
            if (type is null || !block.Complete())
            {
                return null;
            }
        }

        _stream.SkipWhiteSpace();
        return type;
    }

    private CssFontFeatureValuesRule? ReadFontFeatureValues(int start)
    {
        if (_values.ReadFontFamilies(false) is not { } families)
        {
            SkipRule();
            return null;
        }

        if (!IsAtBlock())
        {
            return null;
        }

        var names = ImmutableArray.CreateBuilder<CssFontFeatureName>();
        using (_stream.EnterBlock())
        {
            while (!_stream.IsAtEnd)
            {
                ReadFontFeatureGroup(names);
            }
        }

        var familyNames = ImmutableArray.CreateBuilder<string>(families.Values.Length);
        foreach (var family in families.Values)
        {
            familyNames.Add(((CssFontFamilyValue)family).Name);
        }

        return new CssFontFeatureValuesRule(GetRange(start), familyNames.DrainToImmutable(), names.DrainToImmutable());
    }

    private void ReadFontFeatureGroup(ImmutableArray<CssFontFeatureName>.Builder names)
    {
        if (_stream.Peek().Kind is CssTokenKind.WhiteSpace)
        {
            _stream.Read();
            return;
        }

        if (_stream.Peek().Kind is not CssTokenKind.AtKeyword)
        {
            _stream.SkipUntil(CssTokenKind.LeftBrace);
            SkipBlock();
            return;
        }

        var group = CssCharacters.ToLowercase(_stream.ReadAndSkipWhiteSpace().Text.ToString());
        if (CssRuleKinds.Find(group) is not CssRuleKind.FontFeatures)
        {
            SkipRule();
            return;
        }

        if (_stream.Peek().Kind is not CssTokenKind.LeftBrace)
        {
            // Chromium continues here, so that the rest counts as a new rule.
            return;
        }

        using (_stream.EnterBlock())
        {
            _stream.SkipWhiteSpace();
            var count = names.Count;
            while (!_stream.IsAtEnd)
            {
                if (ReadFontFeatureName(group) is not { } name)
                {
                    // An error makes the whole group invalid.
                    names.Count = count;
                    return;
                }

                names.Add(name);
            }
        }
    }

    // Reads "name: 1 2;".
    private CssFontFeatureName? ReadFontFeatureName(string group)
    {
        if (_stream.Peek().Kind is not CssTokenKind.Identifier)
        {
            return null;
        }

        var name = _stream.ReadAndSkipWhiteSpace().Text.ToString();
        if (_stream.Peek().Kind is not CssTokenKind.Colon)
        {
            return null;
        }

        _stream.ReadAndSkipWhiteSpace();
        var maximumCount = group switch
        {
            "styleset" => int.MaxValue,
            "character-variant" => 2,
            _ => 1,
        };
        var numbers = ImmutableArray.CreateBuilder<int>();
        do
        {
            if (numbers.Count == maximumCount || ReadFontFeatureNumber() is not { } number)
            {
                return null;
            }

            numbers.Add(number);
        }
        while (!_stream.IsAtEnd && _stream.Peek().Kind is not CssTokenKind.Semicolon);

        // Chromium also skips a second semicolon.
        for (var i = 0; i < 2 && _stream.Peek().Kind is CssTokenKind.Semicolon; i++)
        {
            _stream.ReadAndSkipWhiteSpace();
        }

        return new CssFontFeatureName(group, name, numbers.DrainToImmutable());
    }

    private int? ReadFontFeatureNumber()
    {
        var number = _values.ReadInteger(CssNumberRange.NonNegativeInteger) switch
        {
            CssNumericValue value => value.Number,
            CssMathValue calculation => calculation.FindKnownNumber(),
            _ => null,
        };
        return number is null
            ? null
            : (int)double.Min(number.Value, int.MaxValue);
    }
}
