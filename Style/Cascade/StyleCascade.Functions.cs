// Copyright 2019 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using HyperText.Css;
using HyperText.Css.Properties;
using HyperText.Css.Rules;
using HyperText.Css.Syntax;
using HyperText.Css.Values;
using HyperText.Style.Containers;
using HyperText.Style.CustomProperties;
using HyperText.Style.Rules;

namespace HyperText.Style.Cascade;

// The functions of "@function" rules, such as "--double(10px)"
internal sealed partial class StyleCascade
{
    // The function whose body is the current text, or null outside of all functions
    private FunctionCall? _call;

    // The number of calls for the current element. A few functions that call each other twice would
    // otherwise need years.
    private int _callCount;

    // The stream is at the name of the function.
    private bool SubstituteCall(string name, CssTokenStream stream, SubstitutionBuffer output)
    {
        using var block = stream.EnterBlock();
        _callCount++;
        if (_callCount > _options.MaximumFunctionCallCount || _rules.FindFunction(name, _tree) is not { } function)
        {
            return false;
        }

        var parameters = function.Rule.Parameters;
        var texts = ReadArguments(stream, parameters.Length);
        if (!stream.IsAtEnd)
        {
            return false;
        }

        // These belong to the caller, so a call of the same function in them does not lead to a
        // circle.
        var arguments = new SubstitutedText?[parameters.Length];
        for (var i = 0; i < texts.Count; i++)
        {
            arguments[i] = Convert(SubstituteText(texts[i])?.ToText(), parameters[i].Type);
        }

        for (var i = texts.Count; i < parameters.Length; i++)
        {
            if (parameters[i].DefaultValue is null)
            {
                return false;
            }
        }

        if (!OpenReference(GetReference(function), function.Tree))
        {
            return false;
        }

        var result = Call(function, arguments);
        CloseReference();
        return result is not null && output.Append(result.Text, result.HasAttributeText);
    }

    // Functions and their variables can be a part of a circle, too. The names of custom properties
    // do not contain these characters.
    private static string GetReference(ScopedFunction function, string variable = "")
    {
        return $"{function.Rule.Name}() {variable}";
    }

    private SubstitutedText? Call(ScopedFunction function, SubstitutedText?[] arguments)
    {
        var outerCall = _call;
        var outerTree = _tree;
        _call = new FunctionCall(function, outerCall);
        _tree = function.Tree;
        var result = IsInCircle
            ? null
            : ComputeCall(_call, arguments);
        _call = outerCall;
        _tree = outerTree;
        return result;
    }

    private SubstitutedText? ComputeCall(FunctionCall call, SubstitutedText?[] arguments)
    {
        var function = call.Function.Rule;
        for (var i = 0; i < arguments.Length; i++)
        {
            // An argument that is not valid counts like a missing one, and does not make the whole
            // value invalid.
            var parameter = function.Parameters[i];
            call.Arguments[parameter.Name] = arguments[i] is null && parameter.DefaultValue is { } defaultValue
                ? ComputeVariable(call, parameter.Name, defaultValue)
                : arguments[i];
        }

        CssValue? result = null;
        ReadBody(function.Rules, call, ref result);
        if (result is null)
        {
            return null;
        }

        foreach (var name in call.Declarations.Keys.ToArray())
        {
            ComputeVariable(call, name);
        }

        if (IsInCircle)
        {
            return null;
        }

        var text = result is CssUnparsedValue unparsed
            ? SubstituteText(unparsed.Text)?.ToText()
            : new SubstitutedText(result.ToString(), false);
        return Convert(text, function.ReturnType);
    }

    // The arguments as they are in the style sheet. An argument with a comma has braces around it.
    private static List<string> ReadArguments(CssTokenStream stream, int maximumCount)
    {
        var arguments = new List<string>();
        stream.SkipWhiteSpace();
        while (arguments.Count < maximumCount && !stream.IsAtEnd)
        {
            if (arguments.Count > 0)
            {
                if (stream.Peek().Kind is not CssTokenKind.Comma)
                {
                    break;
                }

                stream.ReadAndSkipWhiteSpace();
            }

            if (stream.Peek().Kind is CssTokenKind.LeftBrace)
            {
                using var block = stream.EnterBlock();
                stream.SkipWhiteSpace();
                arguments.Add(ReadArgument(stream, CssTokenKind.EndOfFile));
            }
            else
            {
                arguments.Add(ReadArgument(stream, CssTokenKind.Comma));
            }

            stream.SkipWhiteSpace();
        }

        return arguments;
    }

    private static string ReadArgument(CssTokenStream stream, CssTokenKind stop)
    {
        var start = stream.Position;
        stream.SkipUntil(stop);
        return stream.GetText(start, stream.Position - start).ToString();
    }

    // Collects the variables and the result of a function. A later declaration replaces an earlier
    // one, and conditions can leave some of them out.
    private void ReadBody(ImmutableArray<CssRule> rules, FunctionCall call, ref CssValue? result)
    {
        foreach (var rule in rules)
        {
            switch (rule)
            {
                case CssFunctionDeclarations declarations:
                    foreach (var declaration in declarations.Descriptors)
                    {
                        if (declaration.CustomName is { } name)
                        {
                            call.Declarations[name] = declaration.Value;
                        }
                        else if (declaration.Descriptor is CssDescriptor.Result)
                        {
                            result = declaration.Value;
                        }
                    }

                    break;
                case CssSupportsRule { IsSupported: true } supports:
                    ReadBody(supports.Rules, call, ref result);
                    break;
                case CssMediaRule media:
                    _builder.Context.UseViewport();
                    if (_mediaEvaluator.Matches(media.Queries))
                    {
                        ReadBody(media.Rules, call, ref result);
                    }

                    break;
                case CssContainerRule container:
                    _builder.Context.UseElement();
                    if (_element is not null && _containers.Matches(new ContainerGroup(container.Queries, null, _tree), _element, _part is not null))
                    {
                        ReadBody(container.Rules, call, ref result);
                    }

                    break;
                default:
                    // The condition is false.
                    break;
            }
        }
    }

    // Computes a variable in the body of a function, if this has not happened yet. The current
    // function can be another one that uses it.
    private void ComputeVariable(FunctionCall call, string name)
    {
        if (call.Variables.ContainsKey(name) || !call.Declarations.TryGetValue(name, out var declaration))
        {
            return;
        }

        SubstitutedText? value = null;
        if (OpenReference(GetReference(call.Function, name), call.Function.Tree))
        {
            var currentCall = _call;
            var currentTree = _tree;
            _call = call;
            _tree = call.Function.Tree;
            value = ComputeVariable(call, name, declaration);
            _call = currentCall;
            _tree = currentTree;
            CloseReference();
        }

        // If the variable refers to itself, the inner attempt has already stored that it is not
        // valid.
        call.Variables.TryAdd(name, value);
    }

    private SubstitutedText? ComputeVariable(FunctionCall call, string name, CssValue declaration)
    {
        var type = call.FindType(name) ?? CssSyntax.Universal;
        var text = SubstituteVariable(declaration, out var keyword);
        if (keyword is not null)
        {
            text = FindKeywordValue(call, name, keyword.Value);
        }

        return Convert(
            text,
            type);
    }

    // The word "initial" stands for the argument with this name, and "inherit" for the variable
    // outside of the function.
    private SubstitutedText? FindKeywordValue(FunctionCall call, string name, CssValueKeyword keyword)
    {
        switch (keyword)
        {
            case CssValueKeyword.Initial:
                return call.Arguments.GetValueOrDefault(name);
            case CssValueKeyword.Inherit:
                var currentCall = _call;
                _call = call.Outer;
                var value = FindVariable(name);
                _call = currentCall;
                return value;
            default:
                return null;
        }
    }

    // Finds a variable or an argument of the current function, or of those that call it. The result
    // is false if only the element can have it.
    private bool FindFunctionVariable(string name, out SubstitutedText? value)
    {
        for (var call = _call; call is not null; call = call.Outer)
        {
            ComputeVariable(call, name);
            if (call.Variables.TryGetValue(name, out value) || call.Arguments.TryGetValue(name, out value))
            {
                return true;
            }
        }

        value = null;
        return false;
    }

    // The type of a variable in the current function or outside of it
    private CssSyntax? FindFunctionType(string name)
    {
        for (var call = _call; call is not null; call = call.Outer)
        {
            if (call.FindType(name) is { } type)
            {
                return type;
            }
        }

        return null;
    }

    // A value with a type is computed, for example to a length in pixels. The result is null if the
    // text does not fit to the type.
    private SubstitutedText? Convert(SubstitutedText? text, CssSyntax type)
    {
        if (text is null || type.IsUniversal)
        {
            return text;
        }

        return CssValueReader.ReadSyntax(type, text.Text, _parserContext) is { } value
            ? ComputeText(value, text.HasAttributeText)
            : null;
    }
}
