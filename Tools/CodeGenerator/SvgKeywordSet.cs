using System.Collections.Generic;

namespace HyperText.CodeGenerator;

// The keywords of attributes of SVG, which become an enum in C#.
internal sealed class SvgKeywordSet
{
    private const string Prefix = "Svg";

    public string EnumName { get; }

    // The name of the property with the keywords.
    public string PropertyName => EnumName[Prefix.Length..];

    // The detail of each member is its initial keyword.
    public List<MemberReference> Members { get; }

    public string Summary { get; }

    public List<SvgKeyword> Keywords { get; }

    public SvgKeywordSet(string enumName, List<MemberReference> members, string summary, List<SvgKeyword> keywords)
    {
        EnumName = enumName;
        Members = members;
        Summary = summary;
        Keywords = keywords;
    }

    // The value of the enum in C#.
    public string GetValue(string? keyword)
    {
        var identifier = Keywords.Find(item => item.Text == keyword)?.Identifier
            ?? throw new KeyNotFoundException($"'{keyword}' is not a keyword of {EnumName}");
        return $"{EnumName}.{identifier}";
    }
}
