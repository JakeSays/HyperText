// Copyright 2019 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text;
using HyperText.Css;
using HyperText.Css.Conditions;
using HyperText.Css.Properties;
using HyperText.Css.Syntax;
using HyperText.Css.Values;
using HyperText.Dom;
using HyperText.Style.Containers;
using HyperText.Style.CustomProperties;
using HyperText.Style.Environment;

namespace HyperText.Style.Cascade;

// Replaces functions such as "var()" by their values, and then reads the resulting text as the
// value of the property.
internal sealed partial class StyleCascade
{
    private static readonly CssSyntax NumericSyntax = CssSyntax.Parse("<number> | <percentage> | <length> | <angle> | <time> | <resolution>")!;

    // The last shorthand that was read again, because all of its properties need the result one
    // after the other.
    private CssPendingValue? _pendingValue;
    private ContainerNode? _pendingTree;
    private readonly List<CssDeclaration> _pendingDeclarations = [];

    // The value of a declaration after all references were replaced. A value that is not valid has
    // the same effect as "unset".
    private CssValue Substitute(CssDeclaration declaration, CssPropertyId property)
    {
        // Like Chromium, this reads the value of "all" as that of each property.
        var actualProperty = declaration.Property is CssPropertyId.All
            ? property
            : declaration.Property;
        var value = declaration.Value switch
        {
            CssPendingValue pending => FindPendingValue(pending, actualProperty),
            CssUnparsedValue unparsed => ReadSubstituted(actualProperty, unparsed, []),
            _ => declaration.Value,
        };
        return value is null
            ? CssKeywordValue.Create(CssValueKeyword.Unset)
            : PropertyAliases.Convert(declaration.Property, property, value);
    }

    private CssValue? FindPendingValue(CssPendingValue pending, CssPropertyId property)
    {
        if (_pendingValue?.Value != pending.Value || _pendingValue.Shorthand != pending.Shorthand || _pendingTree != _tree)
        {
            _pendingTree = _tree;
            _pendingDeclarations.Clear();
            ReadSubstituted(pending.Shorthand, pending.Value, _pendingDeclarations);
            _pendingValue = pending;
        }

        foreach (var declaration in _pendingDeclarations)
        {
            if (declaration.Property == property)
            {
                return declaration.Value;
            }
        }

        return null;
    }

    // Adds the declarations to the output. The result is the value of the last one, or null if the
    // text is not valid.
    private CssValue? ReadSubstituted(CssPropertyId property, CssUnparsedValue value, List<CssDeclaration> output)
    {
        if (SubstituteText(value.Text) is not { } text)
        {
            return null;
        }

        var context = value.BaseUri is null
            ? _parserContext
            : _parserContext.WithBaseUri(value.BaseUri);
        var stream = new CssTokenStream(text.ToString(), 0, _parserContext.Options, text.AttributeRanges);
        stream.SkipWhiteSpace();
        var parser = new CssDeclarationParser(stream, context);
        return parser.ReadValue(property, CssProperties.GetName(property), false, output)
            ? output[^1].Value
            : null;
    }

    private SubstitutionBuffer? SubstituteText(string text)
    {
        var output = new SubstitutionBuffer(_options.MaximumVariableLength);
        var stream = new CssTokenStream(text, 0, _parserContext.Options, []);
        return SubstituteTokens(stream, CssTokenKind.EndOfFile, output)
            ? output
            : null;
    }

    // Copies all tokens up to the end of the block or up to a certain kind. All references are
    // visited even after an error, because each of them can be a part of a circle.
    private bool SubstituteTokens(CssTokenStream stream, CssTokenKind stop, SubstitutionBuffer output)
    {
        if (!RuntimeHelpers.TryEnsureSufficientExecutionStack())
        {
            return false;
        }

        var isValid = true;
        var depth = 0;
        while (true)
        {
            var token = stream.Peek();
            if (token.Kind is CssTokenKind.EndOfFile || (token.Kind == stop && depth == 0))
            {
                return isValid;
            }

            if (token.Kind is CssTokenKind.Function && SubstituteFunction(token.Text.Span, stream, output) is { } isFunctionValid)
            {
                isValid &= isFunctionValid;
                continue;
            }

            if (token.BlockKind is CssBlockKind.Start)
            {
                depth++;
            }
            else if (token.BlockKind is CssBlockKind.End)
            {
                if (depth == 0)
                {
                    return isValid;
                }

                depth--;
            }

            var start = stream.Position;
            stream.ReadRaw();
            var range = new CssSourceRange(start, stream.Position);
            isValid &= output.Append(token, stream.GetText(start, stream.Position - start), stream.ContainsAttributeText(range));
        }
    }

    // The result is null for a function that stays as it is.
    private bool? SubstituteFunction(ReadOnlySpan<char> name, CssTokenStream stream, SubstitutionBuffer output)
    {
        if (name.Equals("var", StringComparison.OrdinalIgnoreCase))
        {
            return SubstituteVariableFunction(stream, output);
        }

        if (name.Equals("env", StringComparison.OrdinalIgnoreCase))
        {
            return SubstituteEnvironmentVariable(stream, output);
        }

        if (name.Equals("attr", StringComparison.OrdinalIgnoreCase))
        {
            return SubstituteAttribute(stream, output);
        }

        if (name.Equals("if", StringComparison.OrdinalIgnoreCase))
        {
            return SubstituteCondition(stream, output);
        }

        return CssIdentifierRules.IsCustomProperty(name)
            ? SubstituteCall(name.ToString(), stream, output)
            : null;
    }

    // "var(--name, fallback)"
    private bool SubstituteVariableFunction(CssTokenStream stream, SubstitutionBuffer output)
    {
        using var block = stream.EnterBlock();
        stream.SkipWhiteSpace();
        if (stream.Peek().Kind is not CssTokenKind.Identifier)
        {
            return false;
        }

        var name = stream.ReadAndSkipWhiteSpace().Text.ToString();
        var value = FindVariable(name);
        return !IsInCircle && AppendWithFallback(value, stream, output);
    }

    // A fallback replaces a value that is missing or not valid.
    private bool AppendWithFallback(SubstitutedText? value, CssTokenStream stream, SubstitutionBuffer output)
    {
        if (value is not null)
        {
            return output.Append(value.Text, value.HasAttributeText);
        }

        if (stream.Peek().Kind is not CssTokenKind.Comma)
        {
            return false;
        }

        stream.ReadAndSkipWhiteSpace();
        var fallback = new SubstitutionBuffer(_options.MaximumVariableLength);
        return SubstituteTokens(stream, CssTokenKind.EndOfFile, fallback) && output.Append(fallback.ToString(), fallback.HasAttributeText);
    }

    // "env(name 0 1, fallback)"
    private bool SubstituteEnvironmentVariable(CssTokenStream stream, SubstitutionBuffer output)
    {
        using var block = stream.EnterBlock();
        stream.SkipWhiteSpace();
        if (stream.Peek().Kind is not CssTokenKind.Identifier)
        {
            return false;
        }

        var name = stream.ReadAndSkipWhiteSpace().Text.ToString();
        var hasIndex = false;
        while (stream.Peek().Kind is CssTokenKind.Number)
        {
            stream.ReadAndSkipWhiteSpace();
            hasIndex = true;
        }

        // The variables with numbers belong to a screen with several parts.
        var text = hasIndex
            ? null
            : FindEnvironmentVariable(name);
        return AppendWithFallback(text, stream, output);
    }

    // The control does not have areas that something else covers.
    private static SubstitutedText? FindEnvironmentVariable(string name)
    {
        var text = name switch
        {
            "safe-area-inset-top" or
            "safe-area-inset-right" or
            "safe-area-inset-bottom" or
            "safe-area-inset-left" or
            "safe-area-max-inset-top" or
            "safe-area-max-inset-right" or
            "safe-area-max-inset-bottom" or
            "safe-area-max-inset-left" => "0px",
            "preferred-text-scale" => "1",
            _ => null,
        };
        return text is null
            ? null
            : new SubstitutedText(text, false);
    }

    // "attr(name type(<length>), fallback)"
    private bool SubstituteAttribute(CssTokenStream stream, SubstitutionBuffer output)
    {
        using var block = stream.EnterBlock();
        stream.SkipWhiteSpace();
        if (stream.Peek().Kind is not CssTokenKind.Identifier)
        {
            return false;
        }

        _builder.Context.UseElement();
        var name = stream.ReadAndSkipWhiteSpace().Text.ToString();
        var type = CssAttributeType.Read(stream);
        stream.SkipWhiteSpace();

        // The name of a custom property starts with "--", so the names cannot be the same.
        if (!OpenReference(name))
        {
            return false;
        }

        try
        {
            if (ReadAttribute(name, type ?? CssAttributeType.Text) is { } value)
            {
                return output.Append(value, true);
            }

            if (stream.Peek().Kind is not CssTokenKind.Comma)
            {
                return type is null && output.Append("''", true);
            }

            stream.ReadAndSkipWhiteSpace();
            var fallback = new SubstitutionBuffer(_options.MaximumVariableLength);
            return SubstituteTokens(stream, CssTokenKind.EndOfFile, fallback) && output.Append(fallback.ToString(), true);
        }
        finally
        {
            CloseReference();
        }
    }

    // The value of an attribute as text of CSS, or null if the attribute is missing or does not fit
    // to the type.
    private string? ReadAttribute(string name, CssAttributeType type)
    {
        if (_element!.GetAttribute(name) is not { } text)
        {
            return null;
        }

        if (type.Unit is { } unit)
        {
            return ReadNumber(text, unit);
        }

        if (type.Syntax is not null)
        {
            // The attribute can contain references itself.
            return new CssValueReader(new CssTokenStream(""), _parserContext, CssValueMode.Standard).ReadUnparsedText(text) is not null
                && SubstituteText(text) is { } substituted
                && !IsInCircle
                    ? CssValueReader.ReadSyntax(type.Syntax, substituted.ToString(), _parserContext)?.ToString()
                    : null;
        }

        var output = new StringBuilder();
        CssTextFormat.AppendString(output, text);
        return output.ToString();
    }

    private static string? ReadNumber(string text, CssUnit unit)
    {
        var stream = new CssTokenStream(text);
        stream.SkipWhiteSpace();
        if (unit is CssUnit.Unknown || stream.Peek().Kind is not CssTokenKind.Number)
        {
            return null;
        }

        var number = stream.ReadAndSkipWhiteSpace().Number;
        return stream.IsAtEnd
            ? CssNumericValue.Create(number, unit).ToString()
            : null;
    }

    // "if(media(print): black; else: red)"
    private bool SubstituteCondition(CssTokenStream stream, SubstitutionBuffer output)
    {
        using var block = stream.EnterBlock();
        stream.SkipWhiteSpace();
        var hasAttributeText = false;
        while (!stream.IsAtEnd)
        {
            var condition = new CssIfConditionParser(stream, _parserContext).ReadTest();
            stream.SkipWhiteSpace();
            if (condition is null || stream.Peek().Kind is not CssTokenKind.Colon)
            {
                return false;
            }

            stream.ReadAndSkipWhiteSpace();
            var isTrue = ConditionEvaluator.Evaluate(condition, test => EvaluateTest(test, ref hasAttributeText)) is true;
            if (isTrue)
            {
                var result = new SubstitutionBuffer(_options.MaximumVariableLength);
                return SubstituteTokens(stream, CssTokenKind.Semicolon, result)
                    && output.Append(result.ToString(), hasAttributeText || result.HasAttributeText);
            }

            stream.SkipUntil(CssTokenKind.Semicolon);
            if (!stream.IsAtEnd)
            {
                stream.ReadAndSkipWhiteSpace();
            }
        }

        return false;
    }

    private bool? EvaluateTest(CssCondition condition, ref bool hasAttributeText)
    {
        switch (condition)
        {
            case CssStyleTest test:
                return EvaluateStyleTest(test, ref hasAttributeText);
            case CssStyleRangeTest range:
                return EvaluateRange(range, ref hasAttributeText);
            default:
                _builder.Context.UseViewport();
                return _mediaEvaluator.EvaluateTest(condition);
        }
    }

    // Whether a condition of "@container" is true for an element whose style is finished. The size
    // comes from the last layout. The tree is that of the style sheet with the condition.
    public bool EvaluateContainer(
        CssCondition condition,
        ContainerNode? tree,
        Element element,
        ComputedStyle style,
        ComputedStyle parent,
        ComputedStyle? root,
        ContainerSize size,
        out bool dependsOnViewport)
    {
        Reset();
        _element = element;
        _part = null;
        _parent = parent;
        _finishedStyle = style;
        _tree = tree;
        _isFontFinished = true;

        // The units relate to the element itself.
        _builder = new StyleBuilder(_environment, element, style, ComputedStyle.Initial, root, _parserContext.IsQuirksMode);
        _builder.Context.UseContainers(_containers, false);
        var evaluator = new ContainerEvaluator(size, style.Direction, _builder.Context);
        var hasAttributeText = false;
        var result = ConditionEvaluator.Evaluate(
            condition,
            test => test is CssFeatureTest feature
                ? evaluator.Evaluate(feature)
                : EvaluateTest(test, ref hasAttributeText));
        _finishedStyle = null;
        dependsOnViewport = _builder.DependsOnViewport;
        return result is true;
    }

    // Compares a custom property with a value that has the same type.
    private bool EvaluateStyleTest(CssStyleTest test, ref bool hasAttributeText)
    {
        var actual = FindVariable(test.Name);
        if (IsInCircle)
        {
            return false;
        }

        hasAttributeText |= actual is { HasAttributeText: true };
        if (test.Value is null)
        {
            return actual is not null;
        }

        var text = SubstituteVariable(test.Value, out var keyword);
        if (keyword is null)
        {
            var expected = FindFunctionType(test.Name) is { } type
                ? Convert(text, type)
                : FinishVariable(test.Name, text);
            hasAttributeText |= expected is { HasAttributeText: true };
            return actual is not null && expected is not null && actual.Text == expected.Text;
        }

        // Words such as "revert" are never true here.
        if (_call is not null)
        {
            return keyword is not (CssValueKeyword.Revert or CssValueKeyword.RevertLayer or CssValueKeyword.RevertRule)
                && actual?.Text == FindKeywordValue(_call, test.Name, keyword.Value)?.Text;
        }

        switch (keyword)
        {
            case CssValueKeyword.Initial:
                return actual?.Text == FindInitialVariable(test.Name)?.Text;
            case CssValueKeyword.Inherit:
                return actual?.Text == (_parent.CustomProperties.Find(test.Name) ?? FindInitialVariable(test.Name))?.Text;
            case CssValueKeyword.Unset:
                return actual?.Text == FindDefault(test.Name)?.Text;
            default:
                return false;
        }
    }

    private bool EvaluateRange(CssStyleRangeTest test, ref bool hasAttributeText)
    {
        return ComputeNumber(test.First, ref hasAttributeText) is { } first
            && ComputeNumber(test.Second, ref hasAttributeText) is { } second
            && Compare(first, test.FirstOperator, second)
            && (test.Third is null
                || (ComputeNumber(test.Third, ref hasAttributeText) is { } third && Compare(second, test.SecondOperator, third)));
    }

    // A side of the comparison is the name of a custom property or a value.
    private CssNumericValue? ComputeNumber(CssUnparsedValue value, ref bool hasAttributeText)
    {
        var text = CssIdentifierRules.IsCustomProperty(value.Text) && !value.Text.AsSpan().ContainsAny(" \t\n()")
            ? FindVariable(value.Text)
            : SubstituteText(value.Text)?.ToText();
        if (text is null || IsInCircle)
        {
            return null;
        }

        hasAttributeText |= text.HasAttributeText;
        return CssValueReader.ReadSyntax(NumericSyntax, text.Text, _parserContext) is { } number
            ? ComputeWithoutZoom(number) as CssNumericValue
            : null;
    }

    // Numbers with different kinds of units are neither equal nor in any order.
    private static bool Compare(CssNumericValue left, CssFeatureOperator comparison, CssNumericValue right)
    {
        if (left.Unit != right.Unit)
        {
            return false;
        }

        return comparison switch
        {
            CssFeatureOperator.Equal or CssFeatureOperator.None => left.Number == right.Number,
            CssFeatureOperator.Less => left.Number < right.Number,
            CssFeatureOperator.LessOrEqual => left.Number <= right.Number,
            CssFeatureOperator.Greater => left.Number > right.Number,
            CssFeatureOperator.GreaterOrEqual => left.Number >= right.Number,
            _ => throw new ArgumentOutOfRangeException(nameof(comparison), comparison, "The operator is not defined."),
        };
    }
}
