using System;
using System.IO;

namespace HyperText.Fonts.Tests;

// Small fonts from the Web Platform Tests. Their letters are as wide as their size or a little
// wider.
internal static class TestFonts
{
    // Only has the letter "A" and a space.
    public const string MarkA = "mark-a.ttf";

    // Only has the letter "B" and a space.
    public const string MarkB = "mark-b.ttf";

    // The letters "P" and "F" in the older compressed format
    public const string Pass = "pass.woff";

    // The Chinese character for water in the newer compressed format
    public const string Water = "water.woff2";

    // The letters "e", "t" and "x" with axes for the weight, the width and the optical size
    public const string Axes = "axes.ttf";

    // The letter "A" as a picture with the colors of a palette
    public const string Colors = "colors.ttf";

    // Pictures with all kinds of gradients and mixtures, from the tests of Skia. Their characters
    // start at U+F0100.
    public const string Gradients = "gradients.ttf";

    // The sign for information as a simple form
    public const string SimpleEmoji = "simple-emoji.ttf";

    // Latin letters, Japanese punctuation marks with narrow forms, and two ideographs
    public const string Japanese = "japanese.otf";

    // Fonts with the table for formulas. In the first one, the line of a fraction is as thick as
    // the size of the font, and seven times this size above the baseline.
    public const string FormulaFraction = "formula-fraction.woff";

    // Scripts have 80 percent of the usual size, and scripts of scripts 40 percent.
    public const string FormulaScripts = "formula-scripts.woff";

    // The operator U+2AFF as a square, and as three rectangles for a large form
    public const string FormulaOperator = "formula-operator.woff";

    // The arrows U+295A and U+295C in several sizes, and with rectangles for any size
    public const string FormulaArrows = "formula-arrows.woff";

    public static byte[] Load(string name)
    {
        return File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "TestData", "Fonts", name));
    }
}
