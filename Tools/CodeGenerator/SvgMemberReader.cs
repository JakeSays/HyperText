using System;
using System.Collections.Generic;

namespace HyperText.CodeGenerator;

// Reads the special properties of SVG. A line looks like "SVGFEConvolveMatrixElement.orderX | order
// first | 3".
internal static class SvgMemberReader
{
    private const int FieldCount = 3;
    private const string OwnWord = "own";

    public static List<SvgMember> Read(string path)
    {
        var members = new List<SvgMember>();
        foreach (var line in DefinitionLine.ReadAll(path))
        {
            var fields = line.SplitFields(FieldCount);
            var words = fields[1].Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var part = words switch
            {
                [] or [_] => SvgMemberPart.Whole,
                [_, "first"] => SvgMemberPart.First,
                [_, "second"] => SvgMemberPart.Second,
                [_, "commas"] => SvgMemberPart.Commas,
                _ => throw line.CreateException($"'{fields[1]}' is not a valid attribute"),
            };
            var attribute = words is [var name, ..]
                ? name
                : null;
            members.Add(new SvgMember(MemberReference.ReadAll(line, fields[0]), attribute is OwnWord, attribute, part, fields[2]));
        }

        return members;
    }
}
