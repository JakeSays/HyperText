using System.Collections.Generic;

namespace Std.Html.TableGenerator;

// Where the value of a property of SVG comes from.
internal sealed class SvgMember
{
    public List<MemberReference> Members { get; }

    // Whether the property is not generated.
    public bool IsOwn { get; }

    // Null if the name in the markup is the same as the one of the member.
    public string? Attribute { get; }

    public SvgMemberPart Part { get; }

    // An empty text stands for 0.
    public string InitialValue { get; }

    public SvgMember(List<MemberReference> members, bool isOwn, string? attribute, SvgMemberPart part, string initialValue)
    {
        Members = members;
        IsOwn = isOwn;
        Attribute = attribute;
        Part = part;
        InitialValue = initialValue;
    }
}
