using System.Collections.Generic;

namespace Std.Html.TableGenerator;

// A CSS property that stands for several others.
internal sealed class CssShorthand
{
    public string Name { get; }

    public string Identifier { get; }

    public List<CssLonghand> Longhands { get; }

    // Null if the method does not exist yet.
    public string? Reader { get; }

    public CssShorthand(string name, string identifier, List<CssLonghand> longhands, string? reader)
    {
        Name = name;
        Identifier = identifier;
        Longhands = longhands;
        Reader = reader;
    }
}
