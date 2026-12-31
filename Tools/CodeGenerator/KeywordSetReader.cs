using System.Collections.Generic;

namespace HyperText.CodeGenerator;

// Reads the attributes with keywords. A line looks like "Loading | *.loading | eager | eager |
// eager | lazy eager".
internal static class KeywordSetReader
{
    private const int FieldCount = 6;

    public static List<KeywordSet> Read(string path)
    {
        var sets = new List<KeywordSet>();
        foreach (var line in DefinitionLine.ReadAll(path))
        {
            var fields = line.SplitFields(FieldCount);
            List<string> keywords = [.. fields[5].Split(' ')];
            var missing = GetKeyword(line, fields[2], keywords);
            var invalid = GetKeyword(line, fields[3], keywords);
            var empty = GetKeyword(line, fields[4], keywords);
            var members = MemberReference.ReadAll(line, fields[1]);
            sets.Add(new KeywordSet(fields[0], members, missing, invalid, empty, keywords));
        }

        return sets;
    }

    private static string? GetKeyword(DefinitionLine line, string field, List<string> keywords)
    {
        if (field is "")
        {
            return null;
        }

        return keywords.Contains(field)
            ? field
            : throw line.CreateException($"'{field}' is not one of the keywords");
    }
}
