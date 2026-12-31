using System;
using System.Collections.Generic;

namespace HyperText.CodeGenerator;

// Where and how the computed style stores the value of a property.
internal sealed class CssStyleField
{
    // The C# type for each type in the definitions. The name of the type also selects the method
    // that converts the value.
    private static readonly Dictionary<string, string> TypeNames = new(StringComparer.Ordinal)
    {
        ["Keyword"] = "CssValueKeyword",
        ["Value"] = "CssValue",
        ["Alignment"] = "CssValue",
        ["Axes"] = "CssValue",
        ["Boxes"] = "CssValue",
        ["Content"] = "CssValue",
        ["CornerShape"] = "CssValue",
        ["Cursor"] = "CssValue",
        ["Dashes"] = "CssValue",
        ["Emphasis"] = "CssValue",
        ["EmphasisPosition"] = "CssValue",
        ["FontSettings"] = "CssValue",
        ["FontVariants"] = "CssValue",
        ["ImageSizes"] = "CssValue",
        ["LineWidths"] = "CssValue",
        ["PathRotation"] = "CssValue",
        ["Position"] = "CssValue",
        ["Scale"] = "CssValue",
        ["Length"] = "StyleLength",
        ["LineHeight"] = "StyleLength",
        ["LetterSpacing"] = "StyleLength",
        ["Spacing"] = "StyleLength",
        ["SvgLength"] = "StyleLength",
        ["TextAdjustment"] = "StyleLength",
        ["WholeNumber"] = "StyleLength",
        ["Color"] = "StyleColor",
        ["Display"] = "StyleDisplay",
        ["Lines"] = "StyleTextLines",
        ["Integer"] = "int",
        ["MathDepth"] = "int",
        ["Number"] = "float",
        ["Fraction"] = "float",
        ["Pixels"] = "float",
        ["LineWidth"] = "float",
        ["LineDistance"] = "float",
        ["StrokeWidth"] = "float",
        ["FontSize"] = "float",
        ["FontWeight"] = "float",
        ["FontStretch"] = "float",
        ["Zoom"] = "float",
    };

    public string Group { get; }

    public string Type { get; }

    // What a change of the property makes necessary: a new layout, only painting, or neither.
    public string Effect { get; }

    public string TypeName => TypeNames[Type];

    // The method that turns the stored value into a value of the parser again.
    public string Writer => TypeName switch
    {
        "CssValue" => "WriteValue",
        "StyleLength" => "WriteLength",
        "int" => "WriteInteger",
        "float" when Type is "Pixels" or "LineWidth" or "LineDistance" or "StrokeWidth" or "FontSize" => "WritePixels",
        "float" when Type is not "FontStretch" => "WriteNumber",
        _ => $"Write{Type}",
    };

    public CssStyleField(string group, string type, string effect)
    {
        Group = group;
        Type = type;
        Effect = effect;
    }

    public static bool IsType(string type)
    {
        return TypeNames.ContainsKey(type);
    }
}
