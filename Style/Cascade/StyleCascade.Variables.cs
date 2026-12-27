// Copyright 2019 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Generic;
using Std.Html.Css;
using Std.Html.Css.Colors;
using Std.Html.Css.Properties;
using Std.Html.Css.Values;
using Std.Html.Style.CustomProperties;

namespace Std.Html.Style.Cascade;

// Custom properties. Each is computed when another value refers to it for the first time, and all others at the end.
internal sealed partial class StyleCascade
{
    private readonly int[] _winnerLevels = new int[(int)CssProperties.FirstShorthand];
    private readonly Dictionary<string, CustomWinner> _customWinners = [];

    // The results for this element. The value is null if the property does not have a valid value.
    private readonly Dictionary<string, SubstitutedText?> _customValues = [];

    // The custom properties and attributes that are being computed right now. If one of them occurs again, everything from
    // there on is a circle, and none of these properties is valid.
    private readonly List<string> _openReferences = [];
    private int _circleStart = int.MaxValue;

    private bool IsInCircle => _circleStart < _openReferences.Count;

    private void ResetVariables()
    {
        _customWinners.Clear();
        _customValues.Clear();
        _openReferences.Clear();
        _circleStart = int.MaxValue;
        _pendingValue = null;
    }

    // Stores all custom properties of the element in the style.
    private void ApplyVariables()
    {
        var inherited = _parent.CustomProperties.ToChild();
        if (_customWinners.Count == 0)
        {
            _builder.CustomProperties = inherited;
            return;
        }

        var inheritedValues = inherited.Inherited.ToBuilder();
        var ownValues = inherited.Own.ToBuilder();
        foreach (var name in _customWinners.Keys)
        {
            var values = _definitions.FindProperty(name) is { IsInherited: false }
                ? ownValues
                : inheritedValues;
            if (FindVariable(name) is { } value)
            {
                values[name] = value;
            }
            else
            {
                values.Remove(name);
            }
        }

        _builder.CustomProperties = new CustomPropertyValues(inheritedValues.ToImmutable(), ownValues.ToImmutable());
    }

    // The value of a custom property for this element. The name starts with "--".
    private SubstitutedText? FindVariable(string name)
    {
        if (_customValues.TryGetValue(name, out var value))
        {
            return value;
        }

        if (!_customWinners.TryGetValue(name, out var winner))
        {
            value = FindDefault(name);
        }
        else if (OpenReference(name))
        {
            value = ComputeVariable(name, winner);
            CloseReference();
        }
        else
        {
            // The result will come from the outer call with the same name.
            return null;
        }

        _customValues[name] = value;
        return value;
    }

    // The result is false if the reference is a part of itself.
    private bool OpenReference(string name)
    {
        var index = _openReferences.IndexOf(name);
        if (index >= 0)
        {
            _circleStart = int.Min(_circleStart, index);
            return false;
        }

        _openReferences.Add(name);
        return true;
    }

    private void CloseReference()
    {
        _openReferences.RemoveAt(_openReferences.Count - 1);
        if (_openReferences.Count <= _circleStart)
        {
            _circleStart = int.MaxValue;
        }
    }

    private SubstitutedText? ComputeVariable(string name, CustomWinner winner)
    {
        var declaration = winner.Declaration;
        var level = winner.Level;
        while (declaration is not null)
        {
            var text = SubstituteVariable(declaration.Value, out var keyword);
            switch (keyword)
            {
                case null:
                    return FinishVariable(name, text);
                case CssValueKeyword.Initial:
                    return FindInitialVariable(name);
                case CssValueKeyword.Inherit:
                    return _parent.CustomProperties.Find(name) ?? FindInitialVariable(name);
                case CssValueKeyword.Unset:
                    return FindDefault(name);
                default:
                    declaration = FindLowerDeclaration(keyword.Value, ref level, candidate => candidate.CustomName == name);
                    break;
            }
        }

        return FindDefault(name);
    }

    // The keyword is one of those that every property has, or null for all other values. The result is null if the value is not
    // valid.
    private SubstitutedText? SubstituteVariable(CssValue value, out CssValueKeyword? keyword)
    {
        if (value is not CssUnparsedValue unparsed)
        {
            keyword = ((CssKeywordValue)value).Keyword;
            return null;
        }

        keyword = null;
        if (!unparsed.HasReferences)
        {
            return new SubstitutedText(unparsed.Text, false);
        }

        if (SubstituteText(unparsed.Text) is not { } output || IsInCircle)
        {
            return null;
        }

        // A single word such as "inherit" has its usual meaning, even if it comes from another variable.
        var text = output.ToText();
        if (CssIdentifierRules.IsUniversalKeyword(text.Text))
        {
            keyword = CssValueReader.FindKeyword(text.Text);
        }

        return text;
    }

    // A property with a type has a computed value, for example a length in pixels.
    private SubstitutedText? FinishVariable(string name, SubstitutedText? text)
    {
        if (_definitions.FindProperty(name) is not { Syntax.IsUniversal: false } definition)
        {
            return text;
        }

        if (text is null || CssValueReader.ReadSyntax(definition.Syntax, text.Text, _parserContext) is not { } value)
        {
            return IsInCircle
                ? null
                : FindDefault(name);
        }

        _builder.Context.DependsOnFont = false;
        var computed = CssColorComputer.IsColor(value)
            ? CssColorComputer.Compute(value, _builder.Context)
            : value.Compute(_builder.Context);

        // The size of the font cannot depend on a value that depends on this size.
        return _builder.Context.DependsOnFont && !_isFontFinished
            ? null
            : new SubstitutedText(computed.ToString(), text.HasAttributeText);
    }

    // The value of an element that does not have a declaration for the property.
    private SubstitutedText? FindDefault(string name)
    {
        var isInherited = _definitions.FindProperty(name) is not { IsInherited: false };
        return (isInherited
            ? _parent.CustomProperties.Find(name)
            : null) ?? FindInitialVariable(name);
    }

    private SubstitutedText? FindInitialVariable(string name)
    {
        return _definitions.FindProperty(name) is { InitialValue: { } value }
            ? new SubstitutedText(value.Compute(_builder.Context).ToString(), false)
            : null;
    }

    private readonly struct CustomWinner
    {
        public CssDeclaration Declaration { get; }

        public int Level { get; }

        public CustomWinner(CssDeclaration declaration, int level)
        {
            Declaration = declaration;
            Level = level;
        }
    }
}
