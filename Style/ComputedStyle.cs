using HyperText.Css;
using HyperText.Css.Colors;
using HyperText.Css.Properties;
using HyperText.Css.Syntax;
using HyperText.Css.Values;
using HyperText.Dom;
using HyperText.Style.Anchors;
using HyperText.Style.CustomProperties;
using HyperText.Style.Formulas;
using HyperText.Style.Values;

namespace HyperText.Style;

// The value of every property for an element. Elements with equal styles share one object, and
// related styles share groups. A style never changes after the builder created it.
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

    // The color of the text is always known, because "currentcolor" stands for the color of the
    // parent there.
    public CssColor TextColor => Text.Color.Resolve(default);

    public CssWritingDirection Direction => new(Text.WritingMode, Text.Direction is CssValueKeyword.Rtl);

    // Whether there are sizes between a word such as "auto" and a length for animations.
    public bool AllowsKeywordSizes => User.InterpolateSize is CssValueKeyword.AllowKeywords;

    // Whether a declaration uses the value of the parent for a property that children do not
    // inherit otherwise, as in "border: inherit".
    public bool UsesParentValues { get; }

    // The document or shadow root whose style sheets contain the animations, or null for the style
    // sheet of the host
    public ContainerNode? AnimationTree { get; }

    // Where the names of anchors come from
    public AnchorTrees AnchorTrees { get; } = AnchorTrees.None;

    // The lengths from the attributes of an element in a formula, or null if it does not have any
    public FormulaSizes? FormulaSizes { get; }

    // Whether a value contains the place or the size of an anchor. The layout creates another style
    // with the actual lengths then.
    public bool UsesAnchors { get; }

    // Whether an effect makes the element the container of all absolute and fixed boxes in it.
    private bool HasContainerEffect => !IsNone(Effect.Transform)
        || !IsNone(Effect.Translate)
        || !IsNone(Effect.Rotate)
        || !IsNone(Effect.Scale)
        || !IsNone(Effect.Perspective)
        || !IsNone(Effect.Filter)
        || !IsNone(Effect.BackdropFilter)
        || !IsNone(Rare.OffsetPath)
        || Effect.TransformStyle is CssValueKeyword.Preserve3d;

    public ComputedStyle(StyleBuilder builder)
    {
        ShareGroups(builder);
        CustomProperties = builder.CustomProperties;
        EffectiveZoom = builder.EffectiveZoom;
        IsDark = builder.IsDark;
        IsInRuby = builder.IsInRuby;
        UsesParentValues = builder.UsesParentValues;
        AnimationTree = builder.AnimationTree;
        AnchorTrees = builder.AnchorTrees;
        FormulaSizes = builder.FormulaSizes;
        UsesAnchors = builder.UsesAnchors;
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

    // The value that a browser reports: sizes do not contain the factor of "zoom", and all colors
    // are known. The layout uses the groups instead.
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

    private static bool IsNone(CssValue value)
    {
        return value is CssKeywordValue { Keyword: CssValueKeyword.None };
    }

    // The usual shape of the marks depends on the direction of the lines.
    private CssValue AddEmphasisShape(CssValue value)
    {
        var isHorizontal = Text.WritingMode is CssValueKeyword.HorizontalTb or CssValueKeyword.SidewaysLr or CssValueKeyword.SidewaysRl;
        var shapeKeyword = isHorizontal
            ? CssValueKeyword.Dot
            : CssValueKeyword.Sesame;
        var shape = CssKeywordValue.Create(shapeKeyword);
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

    // The computed value that animations start from. The size of the font is that before the zoom
    // and all limits.
    public CssValue GetAnimatedValue(CssPropertyId property)
    {
        return property is CssPropertyId.FontSize
            ? CssNumericValue.Create(Font.SpecifiedSize, CssUnit.Pixel)
            : GetValue(property);
    }

    // Whether children have the same style with both, unless a declaration mentions a value of the
    // parent.
    public bool HasSameInheritance(ComputedStyle other)
    {
        return this == other
            || (EffectiveZoom == other.EffectiveZoom
                && IsDark == other.IsDark
                && IsInRuby == other.IsInRuby
                && Box.Display == other.Box.Display
                && CssValue.AreEqual(Flex.JustifyItems, other.Flex.JustifyItems)
                && Font.Compare(other.Font) is StyleChange.None
                && List.Compare(other.List) is StyleChange.None
                && Shape.Compare(other.Shape) is StyleChange.None
                && Text.Compare(other.Text) is StyleChange.None
                && User.Compare(other.User) is StyleChange.None
                && Text.Decorations == other.Text.Decorations
                && CustomPropertyValues.AreEqual(CustomProperties, other.CustomProperties));
    }

    // Whether all properties of an element with several positions have the same values. Everything
    // else is equal then in any case.
    public bool HasSameValues(ComputedStyle other)
    {
        return this == other || CompareGroups(other) is StyleChange.None;
    }

    public StyleChange Compare(ComputedStyle other)
    {
        if (this == other)
        {
            return StyleChange.None;
        }

        // The values do not contain the functions for anchors and the rules for other positions, so
        // nobody knows whether these are still the same.
        var hasUnknownPosition = UsesAnchors || other.UsesAnchors || !IsNone(Rare.PositionTryFallbacks);
        if (hasUnknownPosition || EffectiveZoom != other.EffectiveZoom || IsInRuby != other.IsInRuby || !AnchorTrees.HasSameTrees(other.AnchorTrees))
        {
            return StyleChange.Layout;
        }

        var change = CompareGroups(other);
        if (change is StyleChange.Layout || HasContainerEffect != other.HasContainerEffect || !Equals(FormulaSizes, other.FormulaSizes))
        {
            // The value of an effect only matters for drawing, but its start and its end can move
            // other boxes.
            return StyleChange.Layout;
        }

        var hasNewLook = Text.Decorations != other.Text.Decorations
            || Rare.ControlAppearance != other.Rare.ControlAppearance
            || IsDark != other.IsDark;
        if (hasNewLook)
        {
            return StyleChanges.Max(change, StyleChange.Paint);
        }

        // The children read these values from the style of their parent, so it must not keep old
        // ones.
        return CustomPropertyValues.AreEqual(CustomProperties, other.CustomProperties)
            ? change
            : StyleChanges.Max(change, StyleChange.Invisible);
    }
}
