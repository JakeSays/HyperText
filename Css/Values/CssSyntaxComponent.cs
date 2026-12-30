using System;
using System.Text;
using HyperText.Css.Syntax;

namespace HyperText.Css.Values;

// One of the alternatives of a syntax, such as "<length>+".
internal readonly struct CssSyntaxComponent
{
    public CssSyntaxType Type { get; }

    public CssSyntaxRepetition Repetition { get; }

    // The word if the syntax is a certain one.
    public string? Word { get; }

    public CssSyntaxComponent(CssSyntaxType type, CssSyntaxRepetition repetition, string? word = null)
    {
        Type = type;
        Repetition = repetition;
        Word = word;
    }

    public static string GetTypeName(CssSyntaxType type)
    {
        return type switch
        {
            CssSyntaxType.Angle => "angle",
            CssSyntaxType.Color => "color",
            CssSyntaxType.CustomIdentifier => "custom-ident",
            CssSyntaxType.Image => "image",
            CssSyntaxType.Integer => "integer",
            CssSyntaxType.Length => "length",
            CssSyntaxType.LengthPercentage => "length-percentage",
            CssSyntaxType.Number => "number",
            CssSyntaxType.Percentage => "percentage",
            CssSyntaxType.Resolution => "resolution",
            CssSyntaxType.String => "string",
            CssSyntaxType.Time => "time",
            CssSyntaxType.TransformFunction => "transform-function",
            CssSyntaxType.TransformList => "transform-list",
            CssSyntaxType.Url => "url",
            _ => throw new ArgumentOutOfRangeException(nameof(type), type, "The type does not have a name."),
        };
    }

    // The case matters here, unlike in most of CSS.
    public static CssSyntaxType? FindType(ReadOnlySpan<char> name)
    {
        return name switch
        {
            "angle" => CssSyntaxType.Angle,
            "color" => CssSyntaxType.Color,
            "custom-ident" => CssSyntaxType.CustomIdentifier,
            "image" => CssSyntaxType.Image,
            "integer" => CssSyntaxType.Integer,
            "length" => CssSyntaxType.Length,
            "length-percentage" => CssSyntaxType.LengthPercentage,
            "number" => CssSyntaxType.Number,
            "percentage" => CssSyntaxType.Percentage,
            "resolution" => CssSyntaxType.Resolution,
            "string" => CssSyntaxType.String,
            "time" => CssSyntaxType.Time,
            "transform-function" => CssSyntaxType.TransformFunction,
            "transform-list" => CssSyntaxType.TransformList,
            "url" => CssSyntaxType.Url,
            _ => null,
        };
    }

    public void AppendTo(StringBuilder output)
    {
        if (Word is null)
        {
            output.Append('<').Append(GetTypeName(Type)).Append('>');
        }
        else
        {
            CssTextFormat.AppendIdentifier(output, Word);
        }

        switch (Repetition)
        {
            case CssSyntaxRepetition.None:
                break;
            case CssSyntaxRepetition.SpaceSeparated:
                output.Append('+');
                break;
            case CssSyntaxRepetition.CommaSeparated:
                output.Append('#');
                break;
            default:
                throw new InvalidOperationException("The repetition is not defined.");
        }
    }
}
