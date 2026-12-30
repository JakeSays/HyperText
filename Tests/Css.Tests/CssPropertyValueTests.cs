using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using HyperText.Css.Properties;
using HyperText.Css.Rules;
using HyperText.Css.Values;
using Xunit;

namespace HyperText.Css.Tests;

public sealed class CssPropertyValueTests
{
    [Fact]
    public void ReadsValuesLikeChrome()
    {
        var differences = new List<string>();
        foreach (var fields in CaseFile.Read("PropertyValues.txt"))
        {
            var actual = CreateText(Read($"{fields[1]}:{fields[2]}", fields[0] == "quirks"));
            if (actual != fields[3])
            {
                differences.Add($"{string.Join(" | ", fields)} | {actual}");
            }
        }

        Assert.Empty(differences);
    }

    [Fact]
    public void EveryFinishedPropertyHasInitialValue()
    {
        var missing = new List<string>();
        for (var property = CssProperties.FirstLonghand; property < CssProperties.FirstShorthand; property++)
        {
            var name = CssProperties.GetName(property);
            var text = CssProperties.GetInitialText(property);
            var declarations = Read($"{name}:{text}", false);
            if (declarations.IsEmpty)
            {
                missing.Add(name);
                continue;
            }

            Assert.Equal(CssInitialValues.GetValue(property).ToString(), declarations.Single().Value.ToString());
        }

        // These internal properties have a value that a document cannot use.
        Assert.DoesNotContain("color", missing);
        Assert.DoesNotContain("width", missing);
        Assert.DoesNotContain("font-family", missing);
    }

    [Fact]
    public void ShorthandMarksItsProperties()
    {
        var declarations = Read("margin: 1px 2px !important", false);

        Assert.Equal(4, declarations.Length);
        Assert.All(declarations, declaration => Assert.Equal(CssPropertyId.Margin, declaration.Shorthand));
        Assert.All(declarations, declaration => Assert.True(declaration.IsImportant));
        Assert.All(declarations, declaration => Assert.False(declaration.IsImplicit));
    }

    [Fact]
    public void BorderResetsImage()
    {
        var declarations = Read("border: 1px solid", false);

        var images = declarations.Where(declaration => declaration.IsImplicit).Select(declaration => declaration.ToString());
        Assert.Equal(
            [
                "border-image-source: none;",
                "border-image-slice: 100%;",
                "border-image-width: 1;",
                "border-image-outset: 0;",
                "border-image-repeat: stretch;",
            ],
            images);
    }

    [Fact]
    public void ShorthandWithVariableWaitsForElement()
    {
        var declarations = Read("margin: 1px var(--a)", false);

        Assert.Equal(4, declarations.Length);
        foreach (var declaration in declarations)
        {
            var value = Assert.IsType<CssPendingValue>(declaration.Value);
            Assert.Equal(CssPropertyId.Margin, value.Shorthand);
            Assert.Equal("1px var(--a)", value.Value.ToString());
        }
    }

    [Fact]
    public void SystemFontKeepsItsName()
    {
        var declarations = Read("font: menu", false);

        var value = Assert.IsType<CssSystemFontValue>(declarations.First(declaration => declaration.Property is CssPropertyId.FontSize).Value);
        Assert.Equal(CssValueKeyword.Menu, value.Font);
    }

    [Fact]
    public void LaterDeclarationReplacesEarlierOne()
    {
        var declarations = Read("color: red; width: 1px; color: blue; color: wrong; width: 2px !important; width: 3px", false);

        Assert.Equal(["color: blue;", "width: 2px !important;"], declarations.Select(declaration => declaration.ToString()));
    }

    [Fact]
    public void CustomPropertyKeepsItsText()
    {
        var declaration = Assert.Single(Read("--Some-Name:  a  /* b */ (c) ", false));

        Assert.Equal(CssPropertyId.Custom, declaration.Property);
        Assert.Equal("--Some-Name", declaration.Name);
        Assert.Equal("a  /* b */ (c)", declaration.Value.ToString());
    }

    [Fact]
    public void DeepCalculationIsNotValid()
    {
        const int MaximumDepth = 5;
        var options = new CssParserOptions(maximumMathDepth: MaximumDepth);

        Assert.Single(Read($"width: {CreateNestedCalculation(MaximumDepth - 1)}", false, options));
        Assert.Empty(Read($"width: {CreateNestedCalculation(MaximumDepth + 1)}", false, options));
    }

    private static string CreateNestedCalculation(int depth)
    {
        return $"calc{new string('(', depth)}1px{new string(')', depth)}";
    }

    private static ImmutableArray<CssDeclaration> Read(string text, bool isQuirksMode, CssParserOptions? options = null)
    {
        var context = new CssParserContext(true, isQuirksMode, options ?? CssParserOptions.Default);
        return new CssRuleParser(text, context).ReadInlineStyle();
    }

    private static string CreateText(ImmutableArray<CssDeclaration> declarations)
    {
        if (declarations.IsEmpty)
        {
            return "none";
        }

        var items = declarations.Select(CreateText);
        return string.Concat(items.Order(StringComparer.Ordinal));
    }

    private static string CreateText(CssDeclaration declaration)
    {
        var priority = declaration.IsImportant
            ? "!"
            : "";
        return $"{declaration.Name}:{declaration.Value}{priority};";
    }
}
