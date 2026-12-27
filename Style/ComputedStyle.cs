using Std.Html.Css;
using Std.Html.Css.Colors;
using Std.Html.Css.Properties;
using Std.Html.Css.Values;
using Std.Html.Style.CustomProperties;
using Std.Html.Style.Values;

namespace Std.Html.Style;

// The value of every property for an element. Elements with equal styles share one object, and related styles share groups.
// A style never changes after the builder created it.
internal sealed partial class ComputedStyle
{
    // The values that properties have if nothing sets them
    public static readonly ComputedStyle Initial = StyleBuilder.CreateInitial();

    public CustomPropertyValues CustomProperties { get; }

    // The product of the property "zoom" of the element and all of its ancestors
    public float EffectiveZoom { get; }

    // Whether the element uses the dark variant of colors.
    public bool IsDark { get; }

    // Whether the element is a part of ruby text. Everything in such text has to fit into a line.
    public bool IsInRuby { get; }

    // Whether the children cannot be blocks.
    public bool HasOnlyInlineChildren => Box.Display is { Inside: CssValueKeyword.Ruby } or { Outside: CssValueKeyword.RubyText }
        || (IsInRuby && (Box.Display.IsContents || Box.Display.IsInlineFlow));

    // The color of the text is always known, because "currentcolor" stands for the color of the parent there.
    public CssColor TextColor => Text.Color.Resolve(default);

    public CssWritingDirection Direction => new(Text.WritingMode, Text.Direction is CssValueKeyword.Rtl);

    public ComputedStyle(StyleBuilder builder)
    {
        ShareGroups(builder);
        CustomProperties = builder.CustomProperties;
        EffectiveZoom = builder.EffectiveZoom;
        IsDark = builder.IsDark;
        IsInRuby = builder.IsInRuby;
    }

    private ComputedStyle()
    {
        CreateGroups();
        CustomProperties = CustomPropertyValues.Empty;
        EffectiveZoom = 1;
    }

    // The start for the first builder, which then sets all properties.
    public static ComputedStyle CreateBlank()
    {
        return new ComputedStyle();
    }

    // The value that a browser reports: sizes do not contain the factor of "zoom", and all colors are known. The layout uses
    // the groups instead.
    public CssValue GetResolvedValue(CssPropertyId property)
    {
        var value = GetValue(property);
        return property switch
        {
            CssPropertyId.JustifyItems when value is CssKeywordValue { Keyword: CssValueKeyword.Legacy } => CssKeywordValue.Create(CssValueKeyword.Normal),
            CssPropertyId.TextEmphasisStyle => AddEmphasisShape(value),
            _ => value.Compute(new ResolvedValueContext(EffectiveZoom, TextColor)),
        };
    }

    // The usual shape of the marks depends on the direction of the lines.
    private CssValue AddEmphasisShape(CssValue value)
    {
        var shape = CssKeywordValue.Create(Text.WritingMode is CssValueKeyword.HorizontalTb
            ? CssValueKeyword.Dot
            : CssValueKeyword.Sesame);
        return value switch
        {
            CssKeywordValue { Keyword: CssValueKeyword.Filled } => shape,
            CssKeywordValue { Keyword: CssValueKeyword.Open } => new CssListValue(CssListSeparator.Space, [value, shape]),
            _ => value,
        };
    }

    public CssColor Resolve(StyleColor color)
    {
        return color.Resolve(TextColor);
    }

    public StyleChange Compare(ComputedStyle other)
    {
        if (this == other)
        {
            return StyleChange.None;
        }

        if (EffectiveZoom != other.EffectiveZoom || IsInRuby != other.IsInRuby)
        {
            return StyleChange.Layout;
        }

        var change = CompareGroups(other);
        var hasNewLook = Text.Decorations != other.Text.Decorations
            || Rare.ControlAppearance != other.Rare.ControlAppearance
            || IsDark != other.IsDark;
        if (hasNewLook)
        {
            return StyleChanges.Max(change, StyleChange.Paint);
        }

        // The children read these values from the style of their parent, so it must not keep old ones.
        return CustomPropertyValues.AreEqual(CustomProperties, other.CustomProperties)
            ? change
            : StyleChanges.Max(change, StyleChange.Invisible);
    }
}
