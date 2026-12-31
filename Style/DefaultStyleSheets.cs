using System;
using System.IO;
using HyperText.Css;
using HyperText.Css.Properties;
using HyperText.Css.Rules;

namespace HyperText.Style;

// The style sheets that every document has. They are parsed once for the whole process.
internal static class DefaultStyleSheets
{
    private static readonly CssParserContext Context = new(true, false, CssParserOptions.Default, null, CssValueMode.BuiltIn);
    private static readonly Lazy<CssStyleSheet> HtmlSheet = new(() => Read("Html.css"));
    private static readonly Lazy<CssStyleSheet> QuirksSheet = new(() => Read("Quirks.css"));
    private static readonly Lazy<CssStyleSheet> SvgSheet = new(() => Read("Svg.css"));
    private static readonly Lazy<CssStyleSheet> MathMlSheet = new(() => Read("MathMl.css"));
    private static readonly Lazy<CssStyleSheet> ScrollControlsSheet = new(() => Read("ScrollControls.css"));
    private static readonly Lazy<CssStyleSheet> FieldControlsSheet = new(() => Read("FieldControls.css"));
    private static readonly Lazy<CssStyleSheet> CounterStylesSheet = new(() => Read("CounterStyles.css"));

    public static CssStyleSheet Html => HtmlSheet.Value;

    public static CssStyleSheet Quirks => QuirksSheet.Value;

    public static CssStyleSheet Svg => SvgSheet.Value;

    public static CssStyleSheet MathMl => MathMlSheet.Value;

    // The rules for scroll buttons and marks. They only count for elements that have such parts.
    public static CssStyleSheet ScrollControls => ScrollControlsSheet.Value;

    // The rules for form fields that the user can fill out
    public static CssStyleSheet FieldControls => FieldControlsSheet.Value;

    // The numbers and bullets of lists, such as "lower-roman". The rules are not a part of the
    // cascade.
    public static CssStyleSheet CounterStyles => CounterStylesSheet.Value;

    private static CssStyleSheet Read(string name)
    {
        using var stream = typeof(DefaultStyleSheets).Assembly.GetManifestResourceStream(name)
            ?? throw new InvalidOperationException($"The style sheet '{name}' is missing.");
        using var reader = new StreamReader(stream);
        return CssStyleSheet.Parse(reader.ReadToEnd(), Context);
    }
}
