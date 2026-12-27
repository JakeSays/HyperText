using System.Text;

namespace Std.Html.TableGenerator;

// One tag or attribute, with the C# identifier for it: "http-equiv" becomes HttpEquiv.
internal sealed class NameDefinition
{
    public string Name { get; }

    public string Identifier { get; }

    public NameDefinition(string name)
    {
        Name = name;
        Identifier = CreateIdentifier(name);
    }

    private static string CreateIdentifier(string name)
    {
        var identifier = new StringBuilder(name.Length);
        var startsWord = true;
        foreach (var character in name)
        {
            if (character is '-')
            {
                startsWord = true;
                continue;
            }

            var next = startsWord
                ? char.ToUpperInvariant(character)
                : character;
            identifier.Append(next);
            startsWord = false;
        }

        return identifier.ToString();
    }
}
