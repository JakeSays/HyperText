using System.Collections.Generic;

namespace HyperText.CodeGenerator;

// Finds the C# name for a member of an interface. If the definition file lacks an entry, only the
// first letter changes.
internal sealed class MemberNameMap
{
    private readonly Dictionary<string, string> _names = [];

    public static MemberNameMap Read(string path)
    {
        var map = new MemberNameMap();
        foreach (var line in DefinitionLine.ReadAll(path))
        {
            if (line.Text.Split(' ') is not [var member, [>= 'A' and <= 'Z', ..] name])
            {
                throw line.CreateException("A line needs a member and a name with a capital letter");
            }

            if (!map._names.TryAdd(member, name))
            {
                throw line.CreateException($"The member '{member}' has a name already");
            }
        }

        return map;
    }

    public string GetName(string interfaceName, string member)
    {
        return _names.GetValueOrDefault($"{interfaceName}.{member}")
            ?? _names.GetValueOrDefault(member)
            ?? char.ToUpperInvariant(member[0]) + member[1..];
    }
}
