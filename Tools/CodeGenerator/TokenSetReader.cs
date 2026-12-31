using System.Collections.Generic;

namespace HyperText.CodeGenerator;

// Reads the attributes with a list of known words. A line looks like "Blocking | *.blocking |
// render".
internal static class TokenSetReader
{
    private const int FieldCount = 3;

    public static List<TokenSet> Read(string path)
    {
        var sets = new List<TokenSet>();
        foreach (var line in DefinitionLine.ReadAll(path))
        {
            var fields = line.SplitFields(FieldCount);
            var members = MemberReference.ReadAll(line, fields[1]);
            sets.Add(new TokenSet(fields[0], members, [.. fields[2].Split(' ')]));
        }

        return sets;
    }
}
