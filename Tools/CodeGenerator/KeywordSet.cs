using System.Collections.Generic;

namespace HyperText.CodeGenerator;

// The keywords that an attribute allows, and what counts in all other cases. Null means nothing.
internal sealed class KeywordSet
{
    public string Name { get; }

    public List<MemberReference> Members { get; }

    public string? Missing { get; }

    public string? Invalid { get; }

    public string? Empty { get; }

    public List<string> Keywords { get; }

    public KeywordSet(string name, List<MemberReference> members, string? missing, string? invalid, string? empty, List<string> keywords)
    {
        Name = name;
        Members = members;
        Missing = missing;
        Invalid = invalid;
        Empty = empty;
        Keywords = keywords;
    }
}
