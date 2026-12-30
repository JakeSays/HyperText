using System;
using System.Collections.Immutable;
using System.Globalization;
using System.Text;
using HyperText.Css;
using HyperText.Css.Properties;
using HyperText.Css.Rules;
using HyperText.Css.Syntax;
using HyperText.Css.Values;

namespace HyperText.Fuzzer.Styles;

// Turns rules into CSS again. The parser has to create the same rules from the result.
internal sealed class StyleSheetWriter
{
    private readonly StringBuilder _output = new();

    public static string Write(ImmutableArray<CssRule> rules)
    {
        var writer = new StyleSheetWriter();
        writer.AppendRules(rules);
        return writer._output.ToString();
    }

    public static string Write(ImmutableArray<CssDeclaration> declarations)
    {
        var writer = new StyleSheetWriter();
        writer.AppendDeclarations(declarations);
        return writer._output.ToString();
    }

    private void AppendRules(ImmutableArray<CssRule> rules)
    {
        foreach (var rule in rules)
        {
            AppendRule(rule);
            _output.Append('\n');
        }
    }

    private void AppendRule(CssRule rule)
    {
        switch (rule)
        {
            case CssStyleRule style:
                _output.Append(style.Selectors);
                OpenBlock();
                AppendDeclarations(style.Declarations);
                CloseGroup(style);
                break;
            case CssNestedDeclarations nested:
                AppendDeclarations(nested.Declarations);
                break;
            case CssFunctionDeclarations function:
                AppendDescriptors(function.Descriptors);
                break;
            case CssMediaRule media:
                _output.Append("@media ").Append(media.Queries);
                OpenBlock();
                CloseGroup(media);
                break;
            case CssSupportsRule supports:
                _output.Append("@supports ").Append(supports.Condition);
                OpenBlock();
                CloseGroup(supports);
                break;
            case CssContainerRule container:
                _output.Append("@container ").AppendJoin(", ", container.Queries);
                OpenBlock();
                CloseGroup(container);
                break;
            case CssStartingStyleRule startingStyle:
                _output.Append("@starting-style");
                OpenBlock();
                CloseGroup(startingStyle);
                break;
            case CssLayerRule layer:
                _output.Append("@layer ").Append(layer.Name);
                OpenBlock();
                CloseGroup(layer);
                break;
            case CssLayerOrderRule order:
                _output.Append("@layer ").AppendJoin(", ", order.Names).Append(';');
                break;
            case CssScopeRule scope:
                AppendScope(scope);
                break;
            case CssImportRule import:
                AppendImport(import);
                break;
            case CssNamespaceRule namespaceRule:
                _output.Append("@namespace ");
                if (namespaceRule.Prefix is { } prefix)
                {
                    CssTextFormat.AppendIdentifier(_output, prefix);
                    _output.Append(' ');
                }

                CssTextFormat.AppendString(_output, namespaceRule.Address);
                _output.Append(';');
                break;
            case CssKeyframesRule keyframes:
                AppendKeyframes(keyframes);
                break;
            case CssPageRule page:
                AppendPage(page);
                break;
            case CssPositionTryRule positionTry:
                _output.Append("@position-try ");
                CssTextFormat.AppendIdentifier(_output, positionTry.Name);
                OpenBlock();
                AppendDeclarations(positionTry.Declarations);
                CloseBlock();
                break;
            case CssDescriptorRule descriptors:
                AppendDescriptorRule(descriptors);
                break;
            case CssPropertyRule property:
                AppendProperty(property);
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

    private void AppendScope(CssScopeRule rule)
    {
        _output.Append("@scope");
        if (rule.Start is { } start)
        {
            _output.Append(" (").Append(start).Append(')');
        }

        if (rule.End is { } end)
        {
            _output.Append(" to (").Append(end).Append(')');
        }

        OpenBlock();
        CloseGroup(rule);
    }

    private void AppendImport(CssImportRule rule)
    {
        _output.Append("@import ").Append(rule.Address);
        if (rule.Layer is { } layer)
        {
            var name = layer.Length == 0
                ? " layer"
                : $" layer({layer})";
            _output.Append(name);
        }

        if (rule.Condition is { } condition)
        {
            _output.Append(" supports(").Append(condition).Append(')');
        }

        _output.Append(' ').Append(rule.Media).Append(';');
    }

    private void AppendKeyframes(CssKeyframesRule rule)
    {
        var start = rule.HasOldName
            ? "@-webkit-keyframes "
            : "@keyframes ";
        _output.Append(start);
        CssTextFormat.AppendString(_output, rule.Name);
        OpenBlock();
        foreach (var keyframe in rule.Keyframes)
        {
            _output.AppendJoin(", ", keyframe.Offsets);
            OpenBlock();
            AppendDeclarations(keyframe.Declarations);
            CloseBlock();
        }

        CloseBlock();
    }

    private void AppendPage(CssPageRule rule)
    {
        _output.Append("@page ");
        if (rule.Name is { } name)
        {
            CssTextFormat.AppendIdentifier(_output, name);
        }

        var position = rule.Position switch
        {
            CssPagePosition.All => "",
            CssPagePosition.First => ":first",
            CssPagePosition.Left => ":left",
            CssPagePosition.Right => ":right",
            _ => throw new InvalidOperationException($"The position {rule.Position} is not supported."),
        };
        _output.Append(position);
        OpenBlock();
        AppendDeclarations(rule.Declarations);
        foreach (var margin in rule.Margins)
        {
            _output.Append('@').Append(margin.Name);
            OpenBlock();
            AppendDeclarations(margin.Declarations);
            CloseBlock();
        }

        CloseBlock();
    }

    private void AppendDescriptorRule(CssDescriptorRule rule)
    {
        var start = rule.Kind switch
        {
            CssRuleKind.FontFace => "@font-face",
            CssRuleKind.CounterStyle => "@counter-style ",
            CssRuleKind.FontPaletteValues => "@font-palette-values ",
            CssRuleKind.ViewTransition => "@view-transition",
            _ => throw new InvalidOperationException($"The rule {rule.Kind} is not supported."),
        };
        _output.Append(start);
        CssTextFormat.AppendIdentifier(_output, rule.Name);
        OpenBlock();
        AppendDescriptors(rule.Descriptors);
        CloseBlock();
    }

    private void AppendProperty(CssPropertyRule rule)
    {
        _output.Append("@property ");
        CssTextFormat.AppendIdentifier(_output, rule.Name);
        OpenBlock();
        _output.Append("syntax: ");
        CssTextFormat.AppendString(_output, rule.Syntax.ToString());
        _output.Append("; inherits: ");
        var isInherited = rule.IsInherited
            ? "true;"
            : "false;";
        _output.Append(isInherited);
        if (rule.InitialValue is { } value)
        {
            _output.Append("initial-value: ").Append(value).Append(';');
        }

        CloseBlock();
    }

    private void AppendFunction(CssFunctionRule rule)
    {
        _output.Append("@function ");
        CssTextFormat.AppendIdentifier(_output, rule.Name);
        _output.Append('(');
        for (var i = 0; i < rule.Parameters.Length; i++)
        {
            if (i > 0)
            {
                _output.Append(", ");
            }

            var parameter = rule.Parameters[i];
            CssTextFormat.AppendIdentifier(_output, parameter.Name);
            _output.Append(CultureInfo.InvariantCulture, $" type({parameter.Type})");
            if (parameter.DefaultValue is { } value)
            {
                _output.Append(": ").Append(value);
            }
        }

        _output.Append(CultureInfo.InvariantCulture, $") returns type({rule.ReturnType})");
        OpenBlock();
        CloseGroup(rule);
    }

    private void AppendFeatures(CssFontFeatureValuesRule rule)
    {
        _output.Append("@font-feature-values ");
        for (var i = 0; i < rule.Families.Length; i++)
        {
            if (i > 0)
            {
                _output.Append(", ");
            }

            _output.Append(new CssFontFamilyValue(rule.Families[i]));
        }

        OpenBlock();
        foreach (var name in rule.Names)
        {
            _output.Append('@').Append(name.Group);
            OpenBlock();
            CssTextFormat.AppendIdentifier(_output, name.Name);
            _output.Append(": ").AppendJoin(' ', name.Numbers).Append(';');
            CloseBlock();
        }

        CloseBlock();
    }

    private void AppendDeclarations(ImmutableArray<CssDeclaration> declarations)
    {
        CssValue? lastValue = null;
        foreach (var declaration in declarations)
        {
            // Only the shorthand has a text there, and all of its properties have the same value.
            if (declaration.Value is not (CssPendingValue or CssSystemFontValue))
            {
                AppendDeclaration(declaration.Name, declaration.Value, declaration.IsImportant);
            }
            else if (declaration.Value != lastValue)
            {
                lastValue = declaration.Value;
                AppendShorthand(lastValue, declaration.IsImportant);
            }
        }
    }

    private void AppendShorthand(CssValue value, bool isImportant)
    {
        if (value is CssPendingValue pending)
        {
            AppendDeclaration(CssProperties.GetName(pending.Shorthand), pending.Value, isImportant);
        }
        else if (value is CssSystemFontValue systemFont)
        {
            AppendDeclaration("font", CssKeywordValue.Create(systemFont.Font), isImportant);
        }
    }

    private void AppendDeclaration(string name, CssValue value, bool isImportant)
    {
        CssTextFormat.AppendIdentifier(_output, name);
        _output.Append(": ").Append(value);
        if (isImportant)
        {
            _output.Append(" !important");
        }

        _output.Append(';');
    }

    private void AppendDescriptors(ImmutableArray<CssDescriptorValue> descriptors)
    {
        foreach (var descriptor in descriptors)
        {
            var name = descriptor.CustomName ?? GetName(descriptor.Descriptor);
            CssTextFormat.AppendIdentifier(_output, name);
            _output.Append(": ").Append(descriptor.Value).Append(';');
        }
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

    private void OpenBlock()
    {
        _output.Append(" {");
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
