using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using System.Text;
using HyperText.Css.Properties;
using HyperText.Css.Rules;
using HyperText.Css.Values;

namespace HyperText.Css.Tests;

// Turns a style sheet into a compact text. A script can create the same text from the CSS Object Model of a browser.
internal sealed class StyleSheetText
{
    private static readonly CssDescriptor[] CounterDescriptors =
    [
        CssDescriptor.System,
        CssDescriptor.Symbols,
        CssDescriptor.AdditiveSymbols,
        CssDescriptor.Negative,
        CssDescriptor.Prefix,
        CssDescriptor.Suffix,
        CssDescriptor.Range,
        CssDescriptor.Pad,
        CssDescriptor.SpeakAs,
        CssDescriptor.Fallback,
    ];

    private static readonly CssDescriptor[] PaletteDescriptors =
    [
        CssDescriptor.FontFamily,
        CssDescriptor.BasePalette,
        CssDescriptor.OverrideColors,
    ];

    private static readonly CssDescriptor[] TransitionDescriptors = [CssDescriptor.Navigation, CssDescriptor.Types];

    private readonly StringBuilder _output = new();

    public static string Create(string source, bool isQuirksMode = false)
    {
        return Create(CssStyleSheet.Parse(source, new CssParserContext(true, isQuirksMode, CssParserOptions.Default)));
    }

    public static string Create(CssStyleSheet sheet)
    {
        var text = new StyleSheetText();
        text.AppendRules(sheet.Rules);
        return text._output.ToString();
    }

    private void AppendRules(ImmutableArray<CssRule> rules)
    {
        foreach (var rule in rules)
        {
            AppendRule(rule);
        }
    }

    private void AppendRule(CssRule rule)
    {
        switch (rule)
        {
            case CssStyleRule style:
                OpenBlock(style.Selectors.ToString());
                AppendDeclarations(style.Declarations);
                CloseGroup(style);
                break;
            case CssNestedDeclarations nested:
                OpenBlock("");
                AppendDeclarations(nested.Declarations);
                CloseBlock();
                break;
            case CssFunctionDeclarations function:
                OpenBlock("");
                AppendDescriptors(function.Descriptors);
                CloseBlock();
                break;
            case CssMediaRule media:
                OpenBlock($"@media {media.Queries}");
                CloseGroup(media);
                break;
            case CssSupportsRule supports:
                OpenBlock($"@supports {supports.Condition}");
                CloseGroup(supports);
                break;
            case CssContainerRule container:
                OpenBlock($"@container {string.Join(", ", container.Queries)}");
                CloseGroup(container);
                break;
            case CssStartingStyleRule startingStyle:
                OpenBlock("@starting-style");
                CloseGroup(startingStyle);
                break;
            case CssLayerRule layer:
                OpenBlock($"@layer {layer.Name}");
                CloseGroup(layer);
                break;
            case CssLayerOrderRule order:
                _output.Append(CultureInfo.InvariantCulture, $"@layer {string.Join(',', order.Names)};");
                break;
            case CssScopeRule scope:
                OpenBlock($"@scope {scope.Start?.ToString() ?? "null"}|{scope.End?.ToString() ?? "null"}");
                CloseGroup(scope);
                break;
            case CssImportRule import:
                _output.Append(
                    CultureInfo.InvariantCulture,
                    $"@import {import.Address.Address}|{import.Layer ?? "null"}|{import.Condition ?? "null"}|{import.Media};");
                break;
            case CssNamespaceRule namespaceRule:
                _output.Append(CultureInfo.InvariantCulture, $"@namespace {namespaceRule.Prefix}|{namespaceRule.Address};");
                break;
            case CssKeyframesRule keyframes:
                AppendKeyframes(keyframes);
                break;
            case CssPageRule page:
                AppendPage(page);
                break;
            case CssPositionTryRule positionTry:
                OpenBlock($"@position-try {new CssIdentifierValue(positionTry.Name)}");
                AppendDeclarations(positionTry.Declarations);
                CloseBlock();
                break;
            case CssDescriptorRule descriptors:
                AppendDescriptorRule(descriptors);
                break;
            case CssPropertyRule property:
                // Browsers only have the original text of the initial value.
                OpenBlock($"@property {property.Name}");
                var state = property.InitialValue is null
                    ? "empty"
                    : "initial";
                _output.Append(CultureInfo.InvariantCulture, $"{property.Syntax}|{property.IsInherited}|{state}");
                CloseBlock();
                break;
            case CssFunctionRule function:
                AppendFunction(function);
                break;
            case CssFontFeatureValuesRule features:
                AppendFeatures(features);
                break;
            default:
                throw new InvalidOperationException($"The rule {rule.GetType()} is not supported.");
        }
    }

    private void AppendKeyframes(CssKeyframesRule rule)
    {
        OpenBlock($"@keyframes {rule.Name}");
        foreach (var keyframe in rule.Keyframes)
        {
            OpenBlock(string.Join(", ", keyframe.Offsets));
            AppendDeclarations(keyframe.Declarations);
            CloseBlock();
        }

        CloseBlock();
    }

    private void AppendPage(CssPageRule rule)
    {
        var position = rule.Position is CssPagePosition.All
            ? ""
            : $":{rule.Position.ToString().ToLowerInvariant()}";
        var name = rule.Name is null
            ? ""
            : new CssIdentifierValue(rule.Name).ToString();
        OpenBlock($"@page {name}{position}");
        AppendDeclarations(rule.Declarations);
        foreach (var margin in rule.Margins)
        {
            OpenBlock($"@{margin.Name}");
            AppendDeclarations(margin.Declarations);
            CloseBlock();
        }

        CloseBlock();
    }

    private void AppendDescriptorRule(CssDescriptorRule rule)
    {
        switch (rule.Kind)
        {
            case CssRuleKind.FontFace:
                OpenBlock("@font-face");
                AppendDescriptors(rule.Descriptors);
                CloseBlock();
                break;
            case CssRuleKind.CounterStyle:
                AppendKnownDescriptors(rule, "@counter-style", CounterDescriptors);
                break;
            case CssRuleKind.FontPaletteValues:
                AppendKnownDescriptors(rule, "@font-palette-values", PaletteDescriptors);
                break;
            case CssRuleKind.ViewTransition:
                AppendKnownDescriptors(rule, "@view-transition", TransitionDescriptors);
                break;
            default:
                throw new InvalidOperationException($"The rule {rule.Kind} is not supported.");
        }
    }

    private void AppendKnownDescriptors(CssDescriptorRule rule, string name, CssDescriptor[] descriptors)
    {
        OpenBlock($"{name} {rule.Name}");
        foreach (var descriptor in descriptors)
        {
            // A browser has an empty list for the word "none" there.
            var isEmpty = descriptor is CssDescriptor.Types && rule.Find(descriptor) is CssKeywordValue;
            if (!isEmpty && rule.Find(descriptor) is { } value)
            {
                AppendItem(GetName(descriptor), value.ToString());
            }
        }

        CloseBlock();
    }

    private void AppendFunction(CssFunctionRule rule)
    {
        var parameters = rule.Parameters.Select(parameter => $"{parameter.Name} {parameter.Type}:{parameter.DefaultValue?.ToString() ?? "null"}");
        OpenBlock($"@function {rule.Name}({string.Join(", ", parameters)}) {rule.ReturnType}");
        CloseGroup(rule);
    }

    private void AppendFeatures(CssFontFeatureValuesRule rule)
    {
        OpenBlock($"@font-feature-values {string.Join(", ", rule.Families.Select(name => new CssFontFamilyValue(name)))}");
        var names = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var name in rule.Names)
        {
            names[$"{name.Group} {name.Name}"] = string.Join(',', name.Numbers);
        }

        foreach (var name in names)
        {
            AppendItem(name.Key, name.Value);
        }

        CloseBlock();
    }

    private void AppendDeclarations(ImmutableArray<CssDeclaration> declarations)
    {
        foreach (var declaration in declarations)
        {
            var priority = declaration.IsImportant
                ? "!"
                : "";
            AppendItem(declaration.Name, $"{declaration.Value}{priority}");
        }
    }

    // Only the last one of several descriptors with the same name has an effect.
    private void AppendDescriptors(ImmutableArray<CssDescriptorValue> descriptors)
    {
        for (var i = 0; i < descriptors.Length; i++)
        {
            var name = GetName(descriptors[i]);
            if (!descriptors[(i + 1)..].Any(other => GetName(other) == name))
            {
                AppendItem(name, descriptors[i].Value.ToString());
            }
        }
    }

    private static string GetName(CssDescriptorValue descriptor)
    {
        return descriptor.CustomName ?? GetName(descriptor.Descriptor);
    }

    // Turns "FontFamily" into "font-family".
    private static string GetName(CssDescriptor descriptor)
    {
        var name = new StringBuilder();
        foreach (var character in descriptor.ToString())
        {
            if (char.IsAsciiLetterUpper(character) && name.Length > 0)
            {
                name.Append('-');
            }

            name.Append(char.ToLowerInvariant(character));
        }

        return name.ToString();
    }

    private void AppendItem(string name, string value)
    {
        _output.Append(name).Append(':').Append(value).Append(';');
    }

    private void OpenBlock(string prelude)
    {
        _output.Append(prelude).Append('{');
    }

    private void CloseGroup(CssGroupRule rule)
    {
        AppendRules(rule.Rules);
        CloseBlock();
    }

    private void CloseBlock()
    {
        _output.Append('}');
    }
}
