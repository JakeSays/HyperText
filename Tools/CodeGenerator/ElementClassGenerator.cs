using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using HyperText.Idl.Semantics;

namespace HyperText.CodeGenerator;

// Generates one file for each element class, and the class that chooses among them. Members that do
// more than to show an attribute are in the other part of each class.
internal sealed class ElementClassGenerator
{
    private const string FactoryFile = "Dom/Generated/ElementFactory.cs";
    private const string DefinitionFile = "ElementClasses.txt";
    private const string FactoryClass = "ElementFactory";
    private const string ArrayPrefix = "ImmutableArray<";

    // The types of properties that are in another namespace
    private static readonly string[] GeometryTypes = ["DomPoint", "DomRectangle"];

    private readonly List<ElementClass> _classes;
    private readonly InterfaceSet _interfaces;
    private readonly ReflectedPropertyFactory _propertyFactory;

    public ElementClassGenerator(List<ElementClass> classes, InterfaceSet interfaces, ReflectedPropertyFactory propertyFactory)
    {
        _classes = classes;
        _interfaces = interfaces;
        _propertyFactory = propertyFactory;
    }

    public List<GeneratedFile> CreateClasses()
    {
        return _classes.ConvertAll(CreateClass);
    }

    public GeneratedFile CreateFactory()
    {
        var source = new SourceBuilder();
        source.AppendComment($"CodeGenerator produced this file from {DefinitionFile}. Change that file and run the tool again.");
        source.AppendEmptyLine();
        source.AppendLine("using System;");
        source.AppendLine("using HyperText.Dom.Elements;");
        source.AppendLine("using HyperText.Dom.MathMl;");
        source.AppendLine("using HyperText.Dom.Svg;");
        source.AppendEmptyLine();
        source.AppendLine("namespace HyperText.Dom;");
        source.AppendEmptyLine();
        source.AppendComment("Chooses the class of an element.");
        source.AppendLine($"internal static class {FactoryClass}");
        source.OpenBlock();
        AppendHtmlMethod(source);
        source.AppendEmptyLine();
        AppendForeignMethod(source, "CreateSvg", "SvgElement", ElementClass.SvgPrefix);
        source.AppendEmptyLine();
        AppendForeignMethod(source, "CreateMathMl", "MathMlElement", ElementClass.MathMlPrefix);
        source.CloseBlock();
        return new GeneratedFile(FactoryFile, source.ToString());
    }

    private void AppendHtmlMethod(SourceBuilder source)
    {
        source.AppendLine("public static HtmlElement Create(Document document, ElementName name, AttributeSet attributes)");
        source.OpenBlock();
        source.AppendLine("switch (name.Tag)");
        source.OpenBlock();
        foreach (var item in _classes)
        {
            var tags = item.Tags.FindAll(tag => !tag.Contains(':'));
            AppendCases(source, item.ClassName, tags.ConvertAll(tag => $"HtmlTag.{new NameDefinition(tag).Identifier}"));
        }

        source.AppendLine("default:");
        source.Indent();
        source.AppendLine("throw new ArgumentOutOfRangeException(nameof(name), name, \"The tag does not have a class.\");");
        source.Outdent();
        source.CloseBlock();
        source.CloseBlock();
    }

    // The tags of SVG and MathML do not have an enum. An unknown one leads to the most general
    // class.
    private void AppendForeignMethod(SourceBuilder source, string methodName, string generalClass, string prefix)
    {
        source.AppendLine($"public static {generalClass} {methodName}(Document document, ElementName name, AttributeSet attributes)");
        source.OpenBlock();
        source.AppendLine("switch (name.LocalName)");
        source.OpenBlock();
        foreach (var item in _classes.Where(item => item.ClassName != generalClass))
        {
            var tags = item.Tags.FindAll(tag => tag.StartsWith(prefix, StringComparison.Ordinal));
            AppendCases(source, item.ClassName, tags.ConvertAll(tag => $"\"{tag[prefix.Length..]}\""));
        }

        source.AppendLine("default:");
        source.Indent();
        source.AppendLine($"return new {generalClass}(document, name, attributes);");
        source.Outdent();
        source.CloseBlock();
        source.CloseBlock();
    }

    private static void AppendCases(SourceBuilder source, string className, List<string> values)
    {
        if (values.Count == 0)
        {
            return;
        }

        foreach (var value in values)
        {
            source.AppendLine($"case {value}:");
        }

        source.Indent();
        source.AppendLine($"return new {className}(document, name, attributes);");
        source.Outdent();
    }

    private static void AppendConstructor(SourceBuilder source, ElementClass item)
    {
        var access = item.Options.HasFlag(ElementClassOptions.Abstract)
            ? "private protected"
            : "internal";
        source.AppendLine($"{access} {item.ClassName}(Document document, ElementName name, AttributeSet attributes)");
        source.Indent();
        source.AppendLine(": base(document, name, attributes)");
        source.Outdent();
        source.OpenBlock();
        source.CloseBlock();
    }

    private static string GetModifier(ElementClassOptions options)
    {
        if (options.HasFlag(ElementClassOptions.Abstract))
        {
            return "abstract ";
        }

        return options.HasFlag(ElementClassOptions.Open)
            ? ""
            : "sealed ";
    }

    private GeneratedFile CreateClass(ElementClass item)
    {
        var mixin = _interfaces.FindMixin(item.InterfaceName);
        var definition = mixin is null
            ? _interfaces.GetInterface(item.InterfaceName)
            : null;
        var properties = CreateProperties(item, mixin?.Members ?? definition!.Members);
        var hasOnlyMembers = item.Options.HasFlag(ElementClassOptions.Members);
        var hasConstructor = !hasOnlyMembers && !item.Options.HasFlag(ElementClassOptions.Constructor);

        var source = new SourceBuilder();
        var file = Path.GetFileName((mixin?.Location ?? definition!.Location).Document.Path);
        source.AppendComment($"CodeGenerator produced this file from {file} and {DefinitionFile}. Change them and run the tool again.");
        source.AppendEmptyLine();
        var hasArrays = properties.Exists(property => property.Type.StartsWith(ArrayPrefix, StringComparison.Ordinal));
        if (hasArrays)
        {
            source.AppendLine("using System.Collections.Immutable;");
        }

        var hasGeometry = properties.Exists(property => Array.Exists(GeometryTypes, type => property.Type.Contains(type, StringComparison.Ordinal)));
        if (hasGeometry)
        {
            source.AppendLine("using HyperText.Dom.Geometry;");
        }

        if (hasArrays || hasGeometry)
        {
            source.AppendEmptyLine();
        }

        source.AppendLine($"namespace {item.Namespace};");
        source.AppendEmptyLine();
        if (hasOnlyMembers)
        {
            source.AppendLine($"public partial class {item.ClassName}");
        }
        else
        {
            source.AppendSummary(item.Summary);
            source.AppendLine($"public {GetModifier(item.Options)}partial class {item.ClassName} : {item.BaseClass ?? GetBaseClass(item, definition)}");
        }

        source.OpenBlock();
        var isFirst = true;
        foreach (var property in properties)
        {
            if (!isFirst)
            {
                source.AppendEmptyLine();
            }

            property.Append(source);
            isFirst = false;
        }

        if (hasConstructor)
        {
            if (!isFirst)
            {
                source.AppendEmptyLine();
            }

            AppendConstructor(source, item);
        }

        source.CloseBlock();
        return new GeneratedFile(item.OutputFile, source.ToString());
    }

    private List<ReflectedProperty> CreateProperties(ElementClass item, ImmutableArray<MemberDefinition> members)
    {
        var properties = new List<ReflectedProperty>();
        foreach (var member in members.OfType<AttributeDefinition>())
        {
            if (!IsInBaseClass(item, member) && _propertyFactory.Create(item.InterfaceName, member) is { } property)
            {
                properties.Add(property);
            }
        }

        return properties;
    }

    // Whether the member comes from a mixin that has a class of its own, and this is the base of
    // the class.
    private bool IsInBaseClass(ElementClass item, AttributeDefinition member)
    {
        return item.BaseClass is not null && _classes.Exists(other => other.ClassName == item.BaseClass && other.InterfaceName == member.Origin?.Name.Text);
    }

    private string GetBaseClass(ElementClass item, InterfaceDefinition? definition)
    {
        var name = definition?.Inherits?.Name?.Text;
        return _classes.Find(other => other.InterfaceName == name)?.ClassName
            ?? throw new InvalidDataException($"The base of the interface '{item.InterfaceName}' does not have a class");
    }
}
