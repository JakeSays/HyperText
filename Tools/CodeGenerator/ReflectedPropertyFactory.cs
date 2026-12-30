using System.Collections.Generic;
using System.IO;
using System.Linq;
using HyperText.Idl.Semantics;

namespace HyperText.CodeGenerator;

// Turns the attributes of an interface that "reflect" an attribute of the markup into C# properties. The getters and
// setters call the methods of Element that contain the rules of the HTML Standard for each type.
internal sealed class ReflectedPropertyFactory
{
    private const string PlainRule = "Reflect";
    private const string AddressRule = "ReflectURL";
    private const string NonNegativeRule = "ReflectNonNegative";
    private const string PositiveRule = "ReflectPositive";
    private const string PositiveWithFallbackRule = "ReflectPositiveWithFallback";
    private const string DefaultRule = "ReflectDefault";
    private const string RangeRule = "ReflectRange";
    private const string TokenListInterface = "DOMTokenList";
    private const string ElementInterface = "Element";

    // The part of the interfaces that all links have in common, and its member with a special rule for a missing address.
    private const string LinkInterface = "HyperlinkElementUtils";
    private const string ProtocolMember = "protocol";

    // What a length has if the attribute is missing.
    private const string MissingLength = "-1";

    private static readonly string[] Rules = [PlainRule, AddressRule, NonNegativeRule, PositiveRule, PositiveWithFallbackRule];

    // The members that show a part of the address of a link.
    private static readonly Dictionary<string, string> LinkSummaries = new()
    {
        ["origin"] = "The scheme, the host and the port of the address.",
        [ProtocolMember] = "The scheme of the address with a colon. For a missing address, this is only a colon.",
        ["username"] = "The name of the user in the address.",
        ["password"] = "The password in the address.",
        ["host"] = "The host in the address with its port, if this is not the usual one of the scheme.",
        ["hostname"] = "The host in the address, but not the port.",
        ["port"] = "The port in the address, or an empty string for the usual one of the scheme.",
        ["pathname"] = "The path in the address.",
        ["search"] = "The query of the address with its question mark.",
        ["hash"] = "The place in the target document with its number sign.",
    };

    private readonly MemberNameMap _names;
    private readonly List<KeywordSet> _keywordSets;
    private readonly List<TokenSet> _tokenSets;
    private readonly Dictionary<string, string> _identifiers;
    private readonly SvgPropertyFactory _svgFactory;

    public ReflectedPropertyFactory(
        MemberNameMap names,
        List<KeywordSet> keywordSets,
        List<TokenSet> tokenSets,
        List<NameDefinition> attributes,
        SvgPropertyFactory svgFactory)
    {
        _names = names;
        _keywordSets = keywordSets;
        _tokenSets = tokenSets;
        _identifiers = attributes.ToDictionary(attribute => attribute.Name, attribute => attribute.Identifier);
        _svgFactory = svgFactory;
    }

    // The result is null if the member has a behavior of its own.
    public ReflectedProperty? Create(string interfaceName, AttributeDefinition member)
    {
        var memberName = member.Name!.Text;
        var name = _names.GetName(interfaceName, memberName);
        if (_keywordSets.Find(item => item.Members.Exists(reference => reference.Matches(interfaceName, memberName))) is { } keywordSet)
        {
            var reference = keywordSet.Members.Find(item => item.Matches(interfaceName, memberName))!;
            return CreateKeyword(name, reference.Attribute, member.Type.Nullable, keywordSet);
        }

        if (SvgPropertyFactory.IsValue(member))
        {
            return _svgFactory.Create(interfaceName, name, member);
        }

        if ((interfaceName is LinkInterface || member.Origin?.Name.Text is LinkInterface) && LinkSummaries.TryGetValue(memberName, out var linkSummary))
        {
            return CreateLinkPart(name, memberName, linkSummary, member.ReadOnly);
        }

        if (Rules.FirstOrDefault(member.ExtendedAttributes.Has) is not { } rule)
        {
            return null;
        }

        var markupName = member.ExtendedAttributes.Find<ExtendedAttributeString>(rule)?.Value.Value ?? memberName.ToLowerInvariant();
        switch (member.Type.Target)
        {
            case DomString or UsvString when rule is AddressRule:
                return CreateAddress(name, markupName);
            case DomString or UsvString:
                return CreateText(name, markupName, member.Type.Nullable);
            case Bool:
                return CreateFlag(name, markupName);
            case Long or UnsignedLong or Float64:
                return CreateNumber(name, markupName, rule, member);
            case InterfaceDefinition { Name.Text: TokenListInterface }:
                return CreateTokenList(name, markupName, interfaceName, memberName);
            case InterfaceDefinition { Name.Text: ElementInterface }:
                return CreateReference(name, markupName);
            case FrozenArray:
                return CreateReferences(name, markupName);
            default:
                throw new InvalidDataException($"The type of {interfaceName}.{memberName} is not supported: {member.Type}");
        }
    }

    private static string ListKeywords(List<string> keywords)
    {
        var marked = keywords.ConvertAll(keyword => $"<c>{keyword}</c>");
        return marked.Count == 1
            ? marked[0]
            : $"{string.Join(", ", marked.SkipLast(1))} or {marked[^1]}";
    }

    private static string DescribeDefault(KeywordSet set, bool isNullable)
    {
        var nothing = isNullable
            ? "null"
            : "an empty string";
        var missing = set.Missing is null
            ? nothing
            : $"<c>{set.Missing}</c>";
        var invalid = set.Invalid is null
            ? nothing
            : $"<c>{set.Invalid}</c>";
        if (set.Empty != set.Invalid)
        {
            return $"This is {missing} if the attribute is missing, <c>{set.Empty}</c> if it is empty, and {invalid} if it has another value.";
        }

        return missing == invalid
            ? $"This is {missing} if the attribute is missing or has another value."
            : $"This is {missing} if the attribute is missing, and {invalid} if it has another value.";
    }

    // The parts have the same names in the class for addresses.
    private static ReflectedProperty CreateLinkPart(string name, string memberName, string summary, bool isReadOnly)
    {
        var getter = memberName is ProtocolMember
            ? "GetLinkProtocol()"
            : $"GetLinkPart(address => address.{name})";
        var setter = isReadOnly
            ? null
            : $"ChangeLink(address => address.{name} = value)";
        return new ReflectedProperty("string", name, summary, getter, setter);
    }

    private ReflectedProperty CreateKeyword(string name, string markupName, bool isNullable, KeywordSet set)
    {
        var attribute = GetAttribute(markupName);
        var summary = $"The keyword in the <c>{markupName}</c> attribute: {ListKeywords(set.Keywords)}. {DescribeDefault(set, isNullable)}";
        return isNullable
            ? new ReflectedProperty("string?", name, summary, $"AttributeKeywords.{set.Name}.Find(GetAttribute({attribute}))", $"SetOptionalAttribute({attribute}, value)")
            : new ReflectedProperty("string", name, summary, $"AttributeKeywords.{set.Name}.Find(GetAttribute({attribute})) ?? \"\"", $"SetAttribute({attribute}, value)");
    }

    private ReflectedProperty CreateText(string name, string markupName, bool isNullable)
    {
        var attribute = GetAttribute(markupName);
        return isNullable
            ? new ReflectedProperty("string?", name, $"The <c>{markupName}</c> attribute, or null if it is missing.", $"GetAttribute({attribute})", $"SetOptionalAttribute({attribute}, value)")
            : new ReflectedProperty("string", name, $"The <c>{markupName}</c> attribute, or an empty string.", $"GetAttribute({attribute}) ?? \"\"", $"SetAttribute({attribute}, value)");
    }

    private ReflectedProperty CreateAddress(string name, string markupName)
    {
        var attribute = GetAttribute(markupName);
        var summary = $"The absolute address from the <c>{markupName}</c> attribute, or its text if that is not an address.";
        return new ReflectedProperty("string", name, summary, $"GetAddress({attribute})", $"SetAttribute({attribute}, value)");
    }

    private ReflectedProperty CreateFlag(string name, string markupName)
    {
        var attribute = GetAttribute(markupName);
        var summary = $"Whether the element has the <c>{markupName}</c> attribute.";
        return new ReflectedProperty("bool", name, summary, $"HasAttribute({attribute})", $"SetFlag({attribute}, value)");
    }

    private ReflectedProperty CreateTokenList(string name, string markupName, string interfaceName, string memberName)
    {
        var tokenSet = _tokenSets.Find(item => item.Members.Exists(reference => reference.Matches(interfaceName, memberName)));
        var supportedTokens = tokenSet is null
            ? ""
            : $", SupportedTokens.{tokenSet.Name}";
        var getter = $"new(this, HtmlAttributeNames.{GetIdentifier(markupName)}{supportedTokens})";
        return new ReflectedProperty("TokenList", name, $"A live view of the words in the <c>{markupName}</c> attribute.", getter, null);
    }

    private ReflectedProperty CreateReference(string name, string markupName)
    {
        var attribute = GetAttribute(markupName);
        var summary = $"The element that the <c>{markupName}</c> attribute refers to, or null.";
        return new ReflectedProperty("Element?", name, summary, $"GetReference({attribute})", $"SetReference({attribute}, value)");
    }

    private ReflectedProperty CreateReferences(string name, string markupName)
    {
        var attribute = GetAttribute(markupName);
        var summary = $"The elements that the <c>{markupName}</c> attribute refers to, or null if it is missing.";
        return new ReflectedProperty("ImmutableArray<Element>?", name, summary, $"GetReferences({attribute})", $"SetReferences({attribute}, value)");
    }

    private ReflectedProperty CreateNumber(string name, string markupName, string rule, AttributeDefinition member)
    {
        var attribute = GetAttribute(markupName);
        var usualDefault = rule is NonNegativeRule
            ? MissingLength
            : "0";
        var defaultValue = member.ExtendedAttributes.Find(DefaultRule) switch
        {
            ExtendedAttributeInteger integer => integer.Value.ToString(),
            ExtendedAttributeDecimal number => number.Value.ToString(),
            null => usualDefault,
            _ => throw new InvalidDataException($"The default of the attribute '{markupName}' is not a number"),
        };
        var range = member.ExtendedAttributes.Find<ExtendedAttributeIntegerList>(RangeRule);
        var rangeText = range is null
            ? ""
            : $", from {range.Values[0]} to {range.Values[1]}";
        var summary = $"The number in the <c>{markupName}</c> attribute{rangeText}. If this is missing or not valid, the value is {defaultValue}.";
        switch (member.Type.Target)
        {
            case Float64 when rule is PositiveRule:
                return new ReflectedProperty("double", name, summary, $"GetPositiveNumber({attribute}, {defaultValue})", $"SetPositiveNumber({attribute}, value)");
            case Float64 when rule is PlainRule:
                return new ReflectedProperty("double", name, summary, $"GetNumber({attribute}, {defaultValue})", $"SetNumber({attribute}, value)");
            case Long when rule is NonNegativeRule:
                return new ReflectedProperty("int", name, summary, $"GetNonNegativeInteger({attribute}, {defaultValue})", $"SetLength({attribute}, value)");
            case Long when rule is PlainRule:
                return new ReflectedProperty("int", name, summary, $"GetInteger({attribute}, {defaultValue})", $"SetInteger({attribute}, value)");
            case UnsignedLong when rule is PositiveRule:
                return new ReflectedProperty("int", name, summary, $"GetPositiveInteger({attribute}, {defaultValue})", $"SetSize({attribute}, value)");
            case UnsignedLong when rule is PositiveWithFallbackRule:
                return new ReflectedProperty("int", name, summary, $"GetPositiveInteger({attribute}, {defaultValue})", $"SetPositiveInteger({attribute}, value, {defaultValue})");
            case UnsignedLong when rule is PlainRule && range is not null:
                var limits = $"{range.Values[0]}, {range.Values[1]}";
                return new ReflectedProperty("int", name, summary, $"GetClampedInteger({attribute}, {defaultValue}, {limits})", $"SetNonNegativeInteger({attribute}, value, {defaultValue})");
            case UnsignedLong when rule is PlainRule:
                return new ReflectedProperty("int", name, summary, $"GetNonNegativeInteger({attribute}, {defaultValue})", $"SetNonNegativeInteger({attribute}, value, {defaultValue})");
            default:
                throw new InvalidDataException($"The rule {rule} is not supported for {member.Type}");
        }
    }

    private string GetAttribute(string markupName)
    {
        return $"HtmlAttribute.{GetIdentifier(markupName)}";
    }

    private string GetIdentifier(string markupName)
    {
        return _identifiers.GetValueOrDefault(markupName)
            ?? throw new InvalidDataException($"The attribute '{markupName}' is not in the list of attributes");
    }
}
