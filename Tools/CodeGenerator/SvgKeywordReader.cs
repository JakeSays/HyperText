using System.Collections.Generic;

namespace HyperText.CodeGenerator;

// Reads the keywords of SVG. A line looks like "SvgEdgeMode |
// SVGFEGaussianBlurElement.edgeMode=none | … | duplicate wrap none".
internal static class SvgKeywordReader
{
    private const int FieldCount = 4;

    public static List<SvgKeywordSet> Read(string path)
    {
        var sets = new List<SvgKeywordSet>();
        foreach (var line in DefinitionLine.ReadAll(path))
        {
            var fields = line.SplitFields(FieldCount);
            var members = MemberReference.ReadAll(line, fields[1]);
            var keywords = new List<SvgKeyword>();
            foreach (var item in fields[3].Split(' '))
            {
                var newKeyword = item.Split(':') is [var text, var identifier]
                    ? new SvgKeyword(text, identifier)
                    : new SvgKeyword(item, new NameDefinition(item).Identifier);
                keywords.Add(newKeyword);
            }

            if (members.Find(member => !keywords.Exists(keyword => keyword.Text == member.Detail)) is { } wrongMember)
            {
                throw line.CreateException($"'{wrongMember.Detail}' is not one of the keywords");
            }

            sets.Add(new SvgKeywordSet(fields[0], members, fields[2], keywords));
        }

        return sets;
    }
}
