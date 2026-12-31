using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Xunit;

namespace HyperText.Dom.Tests;

public sealed class RecognizerTests
{
    private const char UnusedCharacter = '\u0001';

    [Fact]
    public void EveryHtmlTagIsFound()
    {
        foreach (var tag in Enum.GetValues<HtmlTag>().Where(tag => tag is not HtmlTag.Unknown))
        {
            var name = HtmlElementNames.GetElementName(tag);
            Assert.Equal(tag, name.Tag);
            Assert.Equal(MarkupNamespace.Html, name.Namespace);
            Assert.Same(name, HtmlElementNames.Find(name.LocalName));
        }
    }

    [Fact]
    public void EveryHtmlAttributeIsFound()
    {
        foreach (var attribute in Enum.GetValues<HtmlAttribute>().Where(attribute => attribute is not HtmlAttribute.Unknown))
        {
            var name = HtmlAttributeNames.GetAttributeName(attribute);
            Assert.Equal(attribute, name.Attribute);
            Assert.Equal(MarkupNamespace.None, name.Namespace);
            Assert.Same(name, HtmlAttributeNames.Find(name.LocalName));
        }
    }

    [Fact]
    public void EveryForeignTagIsFound()
    {
        foreach (var name in GetProperties<ElementName>(typeof(SvgElementNames)))
        {
            Assert.Equal(MarkupNamespace.Svg, name.Namespace);
            Assert.Equal(HtmlTag.Unknown, name.Tag);
            Assert.Same(name, SvgElementNames.Find(name.LocalName));
        }

        foreach (var name in GetProperties<ElementName>(typeof(MathMlElementNames)))
        {
            Assert.Equal(MarkupNamespace.MathMl, name.Namespace);
            Assert.Equal(HtmlTag.Unknown, name.Tag);
            Assert.Same(name, MathMlElementNames.Find(name.LocalName));
        }
    }

    [Fact]
    public void EveryForeignAttributeIsFound()
    {
        foreach (var name in GetProperties<AttributeName>(typeof(ForeignAttributeNames)))
        {
            Assert.NotEqual(MarkupNamespace.None, name.Namespace);
            Assert.Same(name, ForeignAttributeNames.Find(name.QualifiedName));
        }
    }

    [Fact]
    public void SimilarTextIsNotFound()
    {
        var htmlElements = GetProperties<ElementName>(typeof(HtmlElementNames)).Select(name => name.LocalName);
        CheckSimilarText(htmlElements, text => HtmlElementNames.Find(text)?.LocalName);
        var htmlAttributes = GetProperties<AttributeName>(typeof(HtmlAttributeNames)).Select(name => name.LocalName);
        CheckSimilarText(htmlAttributes, text => HtmlAttributeNames.Find(text)?.LocalName);
        var svgElements = GetProperties<ElementName>(typeof(SvgElementNames)).Select(name => name.LocalName);
        CheckSimilarText(svgElements, text => SvgElementNames.Find(text)?.LocalName);
        var mathMlElements = GetProperties<ElementName>(typeof(MathMlElementNames)).Select(name => name.LocalName);
        CheckSimilarText(mathMlElements, text => MathMlElementNames.Find(text)?.LocalName);
        var foreignAttributes = GetProperties<AttributeName>(typeof(ForeignAttributeNames)).Select(name => name.QualifiedName);
        CheckSimilarText(foreignAttributes, text => ForeignAttributeNames.Find(text)?.QualifiedName);
    }

    [Fact]
    public void AnUnknownValueHasNoNameObject()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => HtmlElementNames.GetElementName(HtmlTag.Unknown));
        Assert.Throws<ArgumentOutOfRangeException>(() => HtmlAttributeNames.GetAttributeName(HtmlAttribute.Unknown));
    }

    // Changes every known text in small ways. The result must be found exactly when it is a known
    // text itself.
    private static void CheckSimilarText(IEnumerable<string> knownTexts, Func<string, string?> find)
    {
        var known = knownTexts.ToHashSet();
        Assert.NotEmpty(known);
        Assert.Null(find(""));
        foreach (var text in known)
        {
            Check(text);
            Check(text[..^1]);
            Check(text[1..]);
            Check(text + "x");
            Check(text + text);
            Check(text.ToUpperInvariant());
            for (var i = 0; i < text.Length; i++)
            {
                var characters = text.ToCharArray();
                characters[i] = UnusedCharacter;
                var changed = new string(characters);
                Check(changed);
            }
        }

        void Check(string text)
        {
            var expected = known.Contains(text)
                ? text
                : null;
            Assert.Equal(expected, find(text));
        }
    }

    private static List<TName> GetProperties<TName>(Type type)
    {
        return type.GetProperties(BindingFlags.Public | BindingFlags.Static)
            .Select(property => property.GetValue(null))
            .OfType<TName>()
            .ToList();
    }
}
