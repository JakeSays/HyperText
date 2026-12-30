using System;
using System.Collections.Generic;
using System.IO;
using HyperText.Idl.Semantics;

namespace HyperText.CodeGenerator;

// Turns the attributes of SVG interfaces into C# properties. In the interfaces, their types are objects such as
// SVGAnimatedLength, and in C#, they are values. The getters and setters call the methods of SvgElement.
internal sealed class SvgPropertyFactory
{
    private const string AnimatedPrefix = "SVGAnimated";
    private const string PointList = "SVGPointList";
    private const string StringList = "SVGStringList";
    private const string LinkAttribute = "href";
    private const string Zero = "0";
    private const char PercentSign = '%';

    private readonly List<SvgKeywordSet> _keywordSets;
    private readonly List<SvgMember> _members;

    public SvgPropertyFactory(List<SvgKeywordSet> keywordSets, List<SvgMember> members)
    {
        _keywordSets = keywordSets;
        _members = members;
    }

    // Whether the type of the attribute belongs to SVG.
    public static bool IsValue(AttributeDefinition member)
    {
        return member.Type.Target is InterfaceDefinition { Name.Text: var name } && (name is PointList or StringList || name.StartsWith(AnimatedPrefix, StringComparison.Ordinal));
    }

    // The result is null if the member has a behavior of its own.
    public ReflectedProperty? Create(string interfaceName, string name, AttributeDefinition member)
    {
        var memberName = member.Name!.Text;
        var definition = _members.Find(item => item.Members.Exists(reference => reference.Matches(interfaceName, memberName)));
        if (definition is { IsOwn: true })
        {
            return null;
        }

        var attribute = definition?.Attribute ?? memberName;
        var part = definition?.Part ?? SvgMemberPart.Whole;
        var initialValue = definition is null or { InitialValue: "" }
            ? Zero
            : definition.InitialValue;
        var typeName = ((InterfaceDefinition)member.Type.Target!).Name.Text;
        return typeName switch
        {
            "SVGAnimatedString" => CreateText(name, attribute),
            "SVGAnimatedEnumeration" => CreateKeyword(name, attribute, interfaceName, memberName),
            "SVGAnimatedLength" => new ReflectedProperty("SvgLength", name, DescribeValue("length", attribute, initialValue), $"GetLength(\"{attribute}\", {CreateLength(initialValue)})", $"SetText(\"{attribute}\", value.ToString())"),
            "SVGAnimatedNumber" => CreateNumber("double", "Number", name, attribute, part, initialValue),
            "SVGAnimatedInteger" => CreateNumber("int", "Integer", name, attribute, part, initialValue),
            "SVGAnimatedBoolean" => new ReflectedProperty("bool", name, $"Whether the <c>{attribute}</c> attribute is <c>true</c>.", $"GetBoolean(\"{attribute}\")", $"SetBoolean(\"{attribute}\", value)"),
            "SVGAnimatedNumberList" => CreateList("double", "GetNumbers", "numbers", name, attribute),
            "SVGAnimatedLengthList" => CreateList("SvgLength", "GetLengths", "lengths", name, attribute),
            "SVGAnimatedTransformList" => CreateList("SvgTransform", "GetTransforms", "transformations", name, attribute),
            PointList => CreateList("DomPoint", "GetPoints", "points", name, attribute),
            StringList => CreateWords(name, attribute, part),
            "SVGAnimatedRect" => new ReflectedProperty("DomRectangle?", name, $"The rectangle in the <c>{attribute}</c> attribute, or null if this is missing or not valid.", $"GetRectangle(\"{attribute}\")", $"SetOptionalText(\"{attribute}\", value?.ToString())"),
            "SVGAnimatedPreserveAspectRatio" => new ReflectedProperty("SvgAspectRatio", name, $"The size and the place of the image, from the <c>{attribute}</c> attribute.", $"GetAspectRatio(\"{attribute}\")", $"SetText(\"{attribute}\", value.ToString())"),
            _ => throw new InvalidDataException($"The type of {interfaceName}.{memberName} is not supported: {member.Type}"),
        };
    }

    private static string DescribeValue(string kind, string attribute, string initialValue)
    {
        return $"The {kind} in the <c>{attribute}</c> attribute. If this is missing or not valid, the value is <c>{initialValue}</c>.";
    }

    private static string CreateLength(string text)
    {
        return text.EndsWith(PercentSign)
            ? $"new({text.TrimEnd(PercentSign)}, LengthUnit.Percentage)"
            : text;
    }

    private static ReflectedProperty CreateText(string name, string attribute)
    {
        // An address can also be in the attribute xlink:href.
        return attribute is LinkAttribute
            ? new ReflectedProperty("string", name, "The text of the <c>href</c> or <c>xlink:href</c> attribute, or an empty string.", "LinkText ?? \"\"", "ChangeLinkText(value)")
            : new ReflectedProperty("string", name, $"The <c>{attribute}</c> attribute, or an empty string.", $"GetText(\"{attribute}\")", $"SetText(\"{attribute}\", value)");
    }

    private static ReflectedProperty CreateNumber(string type, string method, string name, string attribute, SvgMemberPart part, string initialValue)
    {
        var kind = part switch
        {
            SvgMemberPart.Whole => "number",
            SvgMemberPart.First => "first number",
            SvgMemberPart.Second => "second number",
            SvgMemberPart.Commas => throw new ArgumentOutOfRangeException(nameof(part), part, "A number does not have commas."),
            _ => throw new ArgumentOutOfRangeException(nameof(part), part, "The part is not defined."),
        };
        var summary = DescribeValue(kind, attribute, initialValue);
        return part is SvgMemberPart.Whole
            ? new ReflectedProperty(type, name, summary, $"Get{method}(\"{attribute}\", {initialValue})", $"Set{method}(\"{attribute}\", value)")
            : new ReflectedProperty(type, name, summary, $"Get{part}{method}(\"{attribute}\", {initialValue})", $"Set{part}Number(\"{attribute}\", value, {initialValue})");
    }

    private static ReflectedProperty CreateList(string type, string getter, string kind, string name, string attribute)
    {
        var summary = $"The {kind} in the <c>{attribute}</c> attribute. If this is missing or not valid, the list is empty.";
        return new ReflectedProperty($"ImmutableArray<{type}>", name, summary, $"{getter}(\"{attribute}\")", $"SetText(\"{attribute}\", SvgValues.Join(value))");
    }

    private static ReflectedProperty CreateWords(string name, string attribute, SvgMemberPart part)
    {
        var separator = part is SvgMemberPart.Commas
            ? ", "
            : " ";
        var summary = $"The words in the <c>{attribute}</c> attribute.";
        return new ReflectedProperty("ImmutableArray<string>", name, summary, $"GetWords(\"{attribute}\", '{separator[0]}')", $"SetText(\"{attribute}\", SvgValues.Join(value, \"{separator}\"))");
    }

    private ReflectedProperty CreateKeyword(string name, string attribute, string interfaceName, string memberName)
    {
        foreach (var set in _keywordSets)
        {
            if (set.Members.Find(member => member.Matches(interfaceName, memberName)) is { } member)
            {
                var summary = DescribeValue("keyword", attribute, member.Detail!);
                return new ReflectedProperty(set.EnumName, name, summary, $"GetKeyword(\"{attribute}\", SvgKeywords.{set.PropertyName}, {set.GetValue(member.Detail)})", $"SetKeyword(\"{attribute}\", SvgKeywords.{set.PropertyName}, value)");
            }
        }

        throw new InvalidDataException($"The keywords of {interfaceName}.{memberName} are missing");
    }
}
