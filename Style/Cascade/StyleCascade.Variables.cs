// Copyright 2019 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Generic;
using HyperText.Css;
using HyperText.Css.Colors;
using HyperText.Css.Properties;
using HyperText.Css.Values;
using HyperText.Dom;
using HyperText.Style.Animations;
using HyperText.Style.CustomProperties;

namespace HyperText.Style.Cascade;

// Custom properties. Each is computed when another value refers to it for the first time, and all
// others at the end.
internal sealed partial class StyleCascade
{
    private readonly int[] _winnerLevels = new int[(int)CssProperties.FirstShorthand];
    private readonly Dictionary<string, CustomWinner> _customWinners = [];

    // The results for this element. The value is null if the property does not have a valid value.
    private readonly Dictionary<string, SubstitutedText?> _customValues = [];

    // The custom properties and attributes that are being computed right now. If one of them occurs
    // again, everything from there on is a circle, and none of these properties is valid.
    private readonly List<(string Name, ContainerNode? Tree)> _openReferences = [];
    private int _circleStart = int.MaxValue;

    private bool IsInCircle => _circleStart < _openReferences.Count;

    private void ResetVariables()
    {
        _customWinners.Clear();
        _customValues.Clear();
        _openReferences.Clear();
        _circleStart = int.MaxValue;
        _pendingValue = null;
        _call = null;
        _callCount = 0;
    }

    // Stores all custom properties of the element in the style.
    private void ApplyVariables()
    {
        var inherited = _parent.CustomProperties.ToChild();
        if (_customWinners.Count == 0 && _effects is null)
        {
            _builder.CustomProperties = inherited;
            return;
        }

        var inheritedValues = inherited.Inherited.ToBuilder();
        var ownValues = inherited.Own.ToBuilder();
        foreach (var name in FindCustomNames())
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

    // The value of a custom property for this element, or of a variable in the current function.
    // The name starts with "--".
    private SubstitutedText? FindVariable(string name)
    {
        if (FindFunctionVariable(name, out var value) || _customValues.TryGetValue(name, out value))
        {
            return value;
        }

        if (_finishedStyle is not null)
        {
            return _finishedStyle.CustomProperties.Find(name) ?? FindInitialVariable(name);
        }

        var hasDeclaration = _customWinners.TryGetValue(name, out var winner);
        var hasEffect = _effects?.Contains(new PropertyKey(name)) is true;
        if (!hasDeclaration && !hasEffect)
        {
            value = FindDefault(name);
        }
        else if (OpenReference(name))
        {
            // The properties of the element do not see the variables of a function.
            var call = _call;
            var tree = _tree;
            _call = null;
            value = hasDeclaration
                ? ComputeVariable(name, winner)
                : FindDefault(name);
            value = ApplyEffects(name, value);
            _call = call;
            _tree = tree;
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

    // The result is false if the reference is a part of itself. Functions of different trees can
    // have the same name.
    private bool OpenReference(string name, ContainerNode? tree = null)
    {
        var index = _openReferences.IndexOf((name, tree));
        if (index >= 0)
        {
            _circleStart = int.Min(_circleStart, index);
            return false;
        }

        _openReferences.Add((name, tree));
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
            _tree = _levels[level].Block.Tree;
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

    // The keyword is one of those that every property has, or null for all other values. The result
    // is null if the value is not valid.
    private SubstitutedText? SubstituteVariable(CssValue value, out CssValueKeyword? keyword)
    {
        if (value is not CssUnparsedValue unparsed)
        {
            keyword = ((CssKeywordValue)value).Keyword;
            return null;
        }

        keyword = null;
        var text = unparsed.HasReferences
            ? SubstituteText(unparsed.Text)?.ToText()
            : new SubstitutedText(unparsed.Text, false);
        if (text is null || IsInCircle)
        {
            return null;
        }

        // A single word such as "inherit" has its usual meaning, even if it comes from another
        // variable.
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

        return ComputeText(value, text.HasAttributeText);
    }

    private SubstitutedText? ComputeText(CssValue value, bool hasAttributeText)
    {
        _builder.Context.DependsOnFont = false;
        var computed = ComputeWithoutZoom(value);

        // The size of the font cannot depend on a value that depends on this size.
        return _builder.Context.DependsOnFont && !_isFontFinished
            ? null
            : new SubstitutedText(computed.ToString(), hasAttributeText);
    }

    // The property that contains the text applies the zoom. Besides, elements with another zoom can
    // inherit the text.
    private CssValue ComputeWithoutZoom(CssValue value)
    {
        const float NoZoom = 1;
        var context = _builder.Context;
        var zoom = context.Zoom;
        context.Zoom = NoZoom;
        var computed = CssColorComputer.IsColor(value)
            ? CssColorComputer.Compute(value, context)
            : value.Compute(context);
        context.Zoom = zoom;
        return computed;
    }

    // The value of an element that does not have a declaration for the property.
    private SubstitutedText? FindDefault(string name)
    {
        var isInherited = _definitions.FindProperty(name) is not { IsInherited: false };
        var inheritedValue = isInherited
            ? _parent.CustomProperties.Find(name)
            : null;
        return inheritedValue ?? FindInitialVariable(name);
    }

    private SubstitutedText? FindInitialVariable(string name)
    {
        return _definitions.FindProperty(name) is { InitialValue: { } value }
            ? new SubstitutedText(ComputeWithoutZoom(value).ToString(), false)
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
