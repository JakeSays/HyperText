using System.Collections.Generic;

namespace HyperText.CodeGenerator;

// The words that have a meaning in an attribute with a list of words.
internal sealed class TokenSet
{
    public string Name { get; }

    public List<MemberReference> Members { get; }

    public List<string> Tokens { get; }

    public TokenSet(string name, List<MemberReference> members, List<string> tokens)
    {
        Name = name;
        Members = members;
        Tokens = tokens;
    }
}
