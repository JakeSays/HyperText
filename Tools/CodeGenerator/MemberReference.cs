using System.Collections.Generic;

namespace HyperText.CodeGenerator;

// A member of one or of all interfaces in a definition file, such as
// "HTMLFormElement.encoding=enctype" or "*.loading".
internal sealed class MemberReference
{
    private const string AnyInterface = "*";

    private readonly string _interfaceName;
    private readonly string _memberName;

    // The text after "=", or null. Its meaning depends on the file.
    public string? Detail { get; }

    // The name in the markup, for the files with attributes of HTML.
    public string Attribute => Detail ?? _memberName.ToLowerInvariant();

    private MemberReference(string interfaceName, string memberName, string? detail)
    {
        _interfaceName = interfaceName;
        _memberName = memberName;
        Detail = detail;
    }

    public static List<MemberReference> ReadAll(DefinitionLine line, string text)
    {
        var references = new List<MemberReference>();
        foreach (var item in text.Split(' '))
        {
            var parts = item.Split('=');
            if (parts.Length > 2 || parts[0].Split('.') is not [var interfaceName, var memberName])
            {
                throw line.CreateException($"'{item}' is not a member of an interface");
            }

            var detail = parts.Length == 2
                ? parts[1]
                : null;
            references.Add(new MemberReference(interfaceName, memberName, detail));
        }

        return references;
    }

    public bool Matches(string interfaceName, string memberName)
    {
        return _memberName == memberName && (_interfaceName is AnyInterface || _interfaceName == interfaceName);
    }
}
