using System.Collections.Immutable;
using System.Text;
using HyperText.Css.Properties;
using HyperText.Css.Syntax;

namespace HyperText.Css.Conditions;

// The name of a container, a condition for it, or both.
internal sealed class CssContainerQuery
{
    public string? Name { get; }

    public CssCondition? Condition { get; }

    public CssContainerQuery(string? name, CssCondition? condition)
    {
        Name = name;
        Condition = condition;
    }

    // Reads the text between "@container" and the block. The result is empty if there is an error.
    public static ImmutableArray<CssContainerQuery> ReadList(CssTokenStream stream, CssParserContext context)
    {
        var queries = ImmutableArray.CreateBuilder<CssContainerQuery>(1);
        var values = new CssValueReader(stream, context, CssValueMode.Standard);
        do
        {
            var name = values.ReadContainerName();
            var parser = new CssContainerConditionParser(stream, context);
            stream.SkipWhiteSpace();
            var condition = parser.Read();
            if (condition is null && (name is null || parser.HasFailed))
            {
                return [];
            }

            queries.Add(new CssContainerQuery(name, condition));
            stream.SkipWhiteSpace();
        }
        while (values.SkipComma());

        return queries.DrainToImmutable();
    }

    public void AppendTo(StringBuilder output)
    {
        if (Name is not null)
        {
            CssTextFormat.AppendIdentifier(output, Name);
        }

        if (Condition is not null)
        {
            if (Name is not null)
            {
                output.Append(' ');
            }

            Condition.AppendTo(output);
        }
    }

    public override string ToString()
    {
        var output = new StringBuilder();
        AppendTo(output);
        return output.ToString();
    }
}
