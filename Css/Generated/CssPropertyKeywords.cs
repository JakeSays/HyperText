// CodeGenerator produced this file from CssLonghands.txt. Change that file and run the tool again.

using System;

namespace HyperText.Css;

// The properties whose value is a single keyword.
internal static class CssPropertyKeywords
{
    public static bool IsValid(CssPropertyId property, CssValueKeyword keyword)
    {
        switch (property)
        {
            case CssPropertyId.WebkitBoxAlign:
                return keyword is
                    CssValueKeyword.Baseline or CssValueKeyword.Center or CssValueKeyword.End or
                    CssValueKeyword.Start or CssValueKeyword.Stretch;
            case CssPropertyId.WebkitBoxDecorationBreak:
            case CssPropertyId.BoxDecorationBreak:
                return keyword is
                    CssValueKeyword.Clone or CssValueKeyword.Slice;
            case CssPropertyId.WebkitBoxDirection:
                return keyword is
                    CssValueKeyword.Normal or CssValueKeyword.Reverse;
            case CssPropertyId.WebkitBoxOrient:
                return keyword is
                    CssValueKeyword.BlockAxis or CssValueKeyword.Horizontal or CssValueKeyword.InlineAxis or
                    CssValueKeyword.Vertical;
            case CssPropertyId.WebkitBoxPack:
                return keyword is
                    CssValueKeyword.Center or CssValueKeyword.End or CssValueKeyword.Justify or CssValueKeyword.Start;
            case CssPropertyId.WebkitFontSmoothing:
                return keyword is
                    CssValueKeyword.Antialiased or CssValueKeyword.Auto or CssValueKeyword.None or
                    CssValueKeyword.SubpixelAntialiased;
            case CssPropertyId.WebkitLineBreak:
                return keyword is
                    CssValueKeyword.AfterWhiteSpace or CssValueKeyword.Auto or CssValueKeyword.Loose or
                    CssValueKeyword.Normal or CssValueKeyword.Strict;
            case CssPropertyId.WebkitRtlOrdering:
                return keyword is
                    CssValueKeyword.Logical or CssValueKeyword.Visual;
            case CssPropertyId.WebkitRubyPosition:
                return keyword is
                    CssValueKeyword.After or CssValueKeyword.Before;
            case CssPropertyId.WebkitTextCombine:
                return keyword is
                    CssValueKeyword.Horizontal or CssValueKeyword.None;
            case CssPropertyId.WebkitTextOrientation:
                return keyword is
                    CssValueKeyword.Sideways or CssValueKeyword.SidewaysRight or CssValueKeyword.Upright or
                    CssValueKeyword.VerticalRight;
            case CssPropertyId.WebkitTextSecurity:
                return keyword is
                    CssValueKeyword.Circle or CssValueKeyword.Disc or CssValueKeyword.None or CssValueKeyword.Square;
            case CssPropertyId.WebkitUserDrag:
                return keyword is
                    CssValueKeyword.Auto or CssValueKeyword.Element or CssValueKeyword.None;
            case CssPropertyId.WebkitUserModify:
                return keyword is
                    CssValueKeyword.ReadOnly or CssValueKeyword.ReadWrite or CssValueKeyword.ReadWritePlaintextOnly;
            case CssPropertyId.WebkitWritingMode:
                return keyword is
                    CssValueKeyword.HorizontalTb or CssValueKeyword.VerticalLr or CssValueKeyword.VerticalRl;
            case CssPropertyId.AlignmentBaseline:
                return keyword is
                    CssValueKeyword.AfterEdge or CssValueKeyword.Alphabetic or CssValueKeyword.Auto or
                    CssValueKeyword.Baseline or CssValueKeyword.BeforeEdge or CssValueKeyword.Central or
                    CssValueKeyword.Hanging or CssValueKeyword.Ideographic or CssValueKeyword.Mathematical or
                    CssValueKeyword.Middle or CssValueKeyword.TextAfterEdge or CssValueKeyword.TextBeforeEdge;
            case CssPropertyId.AppRegion:
                return keyword is
                    CssValueKeyword.Drag or CssValueKeyword.NoDrag or CssValueKeyword.None;
            case CssPropertyId.Appearance:
                return keyword is
                    CssValueKeyword.Auto or CssValueKeyword.BaseSelect or CssValueKeyword.Button or
                    CssValueKeyword.Checkbox or CssValueKeyword.Listbox or CssValueKeyword.Menulist or
                    CssValueKeyword.MenulistButton or CssValueKeyword.Meter or CssValueKeyword.None or
                    CssValueKeyword.ProgressBar or CssValueKeyword.Radio or CssValueKeyword.Searchfield or
                    CssValueKeyword.SliderVertical or CssValueKeyword.Textarea or CssValueKeyword.Textfield;
            case CssPropertyId.BackfaceVisibility:
                return keyword is
                    CssValueKeyword.Hidden or CssValueKeyword.Visible;
            case CssPropertyId.BaselineSource:
                return keyword is
                    CssValueKeyword.Auto or CssValueKeyword.First or CssValueKeyword.Last;
            case CssPropertyId.BorderBlockEndStyle:
            case CssPropertyId.BorderBlockStartStyle:
            case CssPropertyId.BorderBottomStyle:
            case CssPropertyId.BorderInlineEndStyle:
            case CssPropertyId.BorderInlineStartStyle:
            case CssPropertyId.BorderLeftStyle:
            case CssPropertyId.BorderRightStyle:
            case CssPropertyId.BorderTopStyle:
                return keyword is
                    CssValueKeyword.Dashed or CssValueKeyword.Dotted or CssValueKeyword.Double or
                    CssValueKeyword.Groove or CssValueKeyword.Hidden or CssValueKeyword.Inset or CssValueKeyword.None or
                    CssValueKeyword.Outset or CssValueKeyword.Ridge or CssValueKeyword.Solid;
            case CssPropertyId.BorderCollapse:
                return keyword is
                    CssValueKeyword.Collapse or CssValueKeyword.Separate;
            case CssPropertyId.BoxSizing:
                return keyword is
                    CssValueKeyword.BorderBox or CssValueKeyword.ContentBox;
            case CssPropertyId.BreakAfter:
            case CssPropertyId.BreakBefore:
                return keyword is
                    CssValueKeyword.Auto or CssValueKeyword.Avoid or CssValueKeyword.AvoidColumn or
                    CssValueKeyword.AvoidPage or CssValueKeyword.Column or CssValueKeyword.Left or
                    CssValueKeyword.Page or CssValueKeyword.Recto or CssValueKeyword.Right or CssValueKeyword.Verso;
            case CssPropertyId.BreakInside:
                return keyword is
                    CssValueKeyword.Auto or CssValueKeyword.Avoid or CssValueKeyword.AvoidColumn or
                    CssValueKeyword.AvoidPage;
            case CssPropertyId.BufferedRendering:
                return keyword is
                    CssValueKeyword.Auto or CssValueKeyword.Dynamic or CssValueKeyword.Static;
            case CssPropertyId.CaptionSide:
                return keyword is
                    CssValueKeyword.Bottom or CssValueKeyword.Top;
            case CssPropertyId.CaretAnimation:
                return keyword is
                    CssValueKeyword.Auto or CssValueKeyword.Manual;
            case CssPropertyId.CaretShape:
                return keyword is
                    CssValueKeyword.Auto or CssValueKeyword.Bar or CssValueKeyword.Block or CssValueKeyword.Underscore;
            case CssPropertyId.Clear:
                return keyword is
                    CssValueKeyword.Both or CssValueKeyword.InlineEnd or CssValueKeyword.InlineStart or
                    CssValueKeyword.Left or CssValueKeyword.None or CssValueKeyword.Right;
            case CssPropertyId.ClipRule:
            case CssPropertyId.FillRule:
                return keyword is
                    CssValueKeyword.Evenodd or CssValueKeyword.Nonzero;
            case CssPropertyId.ColorInterpolation:
            case CssPropertyId.ColorInterpolationFilters:
                return keyword is
                    CssValueKeyword.Auto or CssValueKeyword.Linearrgb or CssValueKeyword.Srgb;
            case CssPropertyId.ColorRendering:
                return keyword is
                    CssValueKeyword.Auto or CssValueKeyword.Optimizequality or CssValueKeyword.Optimizespeed;
            case CssPropertyId.ColumnFill:
                return keyword is
                    CssValueKeyword.Auto or CssValueKeyword.Balance;
            case CssPropertyId.ColumnRuleBreak:
            case CssPropertyId.RowRuleBreak:
                return keyword is
                    CssValueKeyword.Intersection or CssValueKeyword.None or CssValueKeyword.Normal;
            case CssPropertyId.ColumnRuleVisibilityItems:
            case CssPropertyId.RowRuleVisibilityItems:
                return keyword is
                    CssValueKeyword.All or CssValueKeyword.Around or CssValueKeyword.Between or CssValueKeyword.Normal;
            case CssPropertyId.ColumnSpan:
            case CssPropertyId.TextCombineUpright:
            case CssPropertyId.ViewTransitionScope:
                return keyword is
                    CssValueKeyword.All or CssValueKeyword.None;
            case CssPropertyId.ColumnWrap:
                return keyword is
                    CssValueKeyword.Auto or CssValueKeyword.Nowrap or CssValueKeyword.Wrap;
            case CssPropertyId.ContentVisibility:
                return keyword is
                    CssValueKeyword.Auto or CssValueKeyword.Hidden or CssValueKeyword.Visible;
            case CssPropertyId.Direction:
                return keyword is
                    CssValueKeyword.Ltr or CssValueKeyword.Rtl;
            case CssPropertyId.DominantBaseline:
                return keyword is
                    CssValueKeyword.Alphabetic or CssValueKeyword.Auto or CssValueKeyword.Central or
                    CssValueKeyword.Hanging or CssValueKeyword.Ideographic or CssValueKeyword.Mathematical or
                    CssValueKeyword.Middle or CssValueKeyword.NoChange or CssValueKeyword.ResetSize or
                    CssValueKeyword.TextAfterEdge or CssValueKeyword.TextBeforeEdge or CssValueKeyword.UseScript;
            case CssPropertyId.EmptyCells:
                return keyword is
                    CssValueKeyword.Hide or CssValueKeyword.Show;
            case CssPropertyId.FieldSizing:
                return keyword is
                    CssValueKeyword.Content or CssValueKeyword.Fixed;
            case CssPropertyId.FlexDirection:
                return keyword is
                    CssValueKeyword.Column or CssValueKeyword.ColumnReverse or CssValueKeyword.Row or
                    CssValueKeyword.RowReverse;
            case CssPropertyId.Float:
                return keyword is
                    CssValueKeyword.InlineEnd or CssValueKeyword.InlineStart or CssValueKeyword.Left or
                    CssValueKeyword.None or CssValueKeyword.Right;
            case CssPropertyId.FontKerning:
                return keyword is
                    CssValueKeyword.Auto or CssValueKeyword.None or CssValueKeyword.Normal;
            case CssPropertyId.FontOpticalSizing:
            case CssPropertyId.FontSynthesisSmallCaps:
            case CssPropertyId.FontSynthesisStyle:
            case CssPropertyId.FontSynthesisWeight:
            case CssPropertyId.Overlay:
            case CssPropertyId.ScrollAxisLock:
            case CssPropertyId.ScrollTargetGroup:
                return keyword is
                    CssValueKeyword.Auto or CssValueKeyword.None;
            case CssPropertyId.FontVariantEmoji:
                return keyword is
                    CssValueKeyword.Emoji or CssValueKeyword.Normal or CssValueKeyword.Text or CssValueKeyword.Unicode;
            case CssPropertyId.FontVariantPosition:
                return keyword is
                    CssValueKeyword.Normal or CssValueKeyword.Sub or CssValueKeyword.Super;
            case CssPropertyId.ForcedColorAdjust:
                return keyword is
                    CssValueKeyword.Auto or CssValueKeyword.None or CssValueKeyword.PreserveParentColor;
            case CssPropertyId.FrameSizing:
                return keyword is
                    CssValueKeyword.Auto or CssValueKeyword.ContentBlockSize or CssValueKeyword.ContentHeight or
                    CssValueKeyword.ContentInlineSize or CssValueKeyword.ContentWidth;
            case CssPropertyId.Hyphens:
                return keyword is
                    CssValueKeyword.Auto or CssValueKeyword.Manual or CssValueKeyword.None;
            case CssPropertyId.ImageOrientation:
                return keyword is
                    CssValueKeyword.FromImage or CssValueKeyword.None;
            case CssPropertyId.ImageRendering:
                return keyword is
                    CssValueKeyword.WebkitOptimizeContrast or CssValueKeyword.Auto or CssValueKeyword.CrispEdges or
                    CssValueKeyword.Pixelated;
            case CssPropertyId.Interactivity:
                return keyword is
                    CssValueKeyword.Auto or CssValueKeyword.Inert;
            case CssPropertyId.InterpolateSize:
                return keyword is
                    CssValueKeyword.AllowKeywords or CssValueKeyword.NumericOnly;
            case CssPropertyId.Isolation:
                return keyword is
                    CssValueKeyword.Auto or CssValueKeyword.Isolate;
            case CssPropertyId.LineBreak:
                return keyword is
                    CssValueKeyword.Anywhere or CssValueKeyword.Auto or CssValueKeyword.Loose or
                    CssValueKeyword.Normal or CssValueKeyword.Strict;
            case CssPropertyId.ListStylePosition:
                return keyword is
                    CssValueKeyword.Inside or CssValueKeyword.Outside;
            case CssPropertyId.MaskType:
                return keyword is
                    CssValueKeyword.Alpha or CssValueKeyword.Luminance;
            case CssPropertyId.MathShift:
            case CssPropertyId.MathStyle:
                return keyword is
                    CssValueKeyword.Compact or CssValueKeyword.Normal;
            case CssPropertyId.MixBlendMode:
                return keyword is
                    CssValueKeyword.Color or CssValueKeyword.ColorBurn or CssValueKeyword.ColorDodge or
                    CssValueKeyword.Darken or CssValueKeyword.Difference or CssValueKeyword.Exclusion or
                    CssValueKeyword.HardLight or CssValueKeyword.Hue or CssValueKeyword.Lighten or
                    CssValueKeyword.Luminosity or CssValueKeyword.Multiply or CssValueKeyword.Normal or
                    CssValueKeyword.Overlay or CssValueKeyword.PlusLighter or CssValueKeyword.Saturation or
                    CssValueKeyword.Screen or CssValueKeyword.SoftLight;
            case CssPropertyId.ObjectFit:
                return keyword is
                    CssValueKeyword.Contain or CssValueKeyword.Cover or CssValueKeyword.Fill or CssValueKeyword.None or
                    CssValueKeyword.ScaleDown;
            case CssPropertyId.OutlineStyle:
                return keyword is
                    CssValueKeyword.Auto or CssValueKeyword.Dashed or CssValueKeyword.Dotted or
                    CssValueKeyword.Double or CssValueKeyword.Groove or CssValueKeyword.Inset or CssValueKeyword.None or
                    CssValueKeyword.Outset or CssValueKeyword.Ridge or CssValueKeyword.Solid;
            case CssPropertyId.OverflowAnchor:
                return keyword is
                    CssValueKeyword.Auto or CssValueKeyword.None or CssValueKeyword.Visible;
            case CssPropertyId.OverflowBlock:
            case CssPropertyId.OverflowInline:
            case CssPropertyId.OverflowX:
            case CssPropertyId.OverflowY:
                return keyword is
                    CssValueKeyword.Auto or CssValueKeyword.Clip or CssValueKeyword.Hidden or CssValueKeyword.Overlay or
                    CssValueKeyword.Scroll or CssValueKeyword.Visible;
            case CssPropertyId.OverflowWrap:
                return keyword is
                    CssValueKeyword.Anywhere or CssValueKeyword.BreakWord or CssValueKeyword.Normal;
            case CssPropertyId.OverscrollBehaviorBlock:
            case CssPropertyId.OverscrollBehaviorInline:
            case CssPropertyId.OverscrollBehaviorX:
            case CssPropertyId.OverscrollBehaviorY:
                return keyword is
                    CssValueKeyword.Auto or CssValueKeyword.Chain or CssValueKeyword.Contain or CssValueKeyword.None;
            case CssPropertyId.PageMarginSafety:
                return keyword is
                    CssValueKeyword.Add or CssValueKeyword.Clamp or CssValueKeyword.None;
            case CssPropertyId.PageOrientation:
                return keyword is
                    CssValueKeyword.RotateLeft or CssValueKeyword.RotateRight or CssValueKeyword.Upright;
            case CssPropertyId.PointerEvents:
                return keyword is
                    CssValueKeyword.All or CssValueKeyword.Auto or CssValueKeyword.BoundingBox or
                    CssValueKeyword.Fill or CssValueKeyword.None or CssValueKeyword.Painted or CssValueKeyword.Stroke or
                    CssValueKeyword.Visible or CssValueKeyword.Visiblefill or CssValueKeyword.Visiblepainted or
                    CssValueKeyword.Visiblestroke;
            case CssPropertyId.Position:
                return keyword is
                    CssValueKeyword.Absolute or CssValueKeyword.Fixed or CssValueKeyword.Relative or
                    CssValueKeyword.Static or CssValueKeyword.Sticky;
            case CssPropertyId.PositionTryOrder:
                return keyword is
                    CssValueKeyword.MostBlockSize or CssValueKeyword.MostHeight or CssValueKeyword.MostInlineSize or
                    CssValueKeyword.MostWidth or CssValueKeyword.Normal;
            case CssPropertyId.PrintColorAdjust:
                return keyword is
                    CssValueKeyword.Economy or CssValueKeyword.Exact;
            case CssPropertyId.ReadingFlow:
                return keyword is
                    CssValueKeyword.FlexFlow or CssValueKeyword.FlexVisual or CssValueKeyword.GridColumns or
                    CssValueKeyword.GridOrder or CssValueKeyword.GridRows or CssValueKeyword.Normal or
                    CssValueKeyword.SourceOrder;
            case CssPropertyId.Resize:
                return keyword is
                    CssValueKeyword.Auto or CssValueKeyword.Block or CssValueKeyword.Both or
                    CssValueKeyword.Horizontal or CssValueKeyword.Inline or CssValueKeyword.None or
                    CssValueKeyword.Vertical;
            case CssPropertyId.RubyAlign:
                return keyword is
                    CssValueKeyword.Center or CssValueKeyword.SpaceAround or CssValueKeyword.SpaceBetween or
                    CssValueKeyword.Start;
            case CssPropertyId.RubyPosition:
                return keyword is
                    CssValueKeyword.Over or CssValueKeyword.Under;
            case CssPropertyId.RuleOverlap:
                return keyword is
                    CssValueKeyword.ColumnOverRow or CssValueKeyword.RowOverColumn;
            case CssPropertyId.ScrollBehavior:
                return keyword is
                    CssValueKeyword.Auto or CssValueKeyword.Smooth;
            case CssPropertyId.ScrollInitialTarget:
                return keyword is
                    CssValueKeyword.Nearest or CssValueKeyword.None;
            case CssPropertyId.ScrollSnapStop:
                return keyword is
                    CssValueKeyword.Always or CssValueKeyword.Normal;
            case CssPropertyId.ScrollbarWidth:
                return keyword is
                    CssValueKeyword.Auto or CssValueKeyword.None or CssValueKeyword.Thin;
            case CssPropertyId.ShapeRendering:
                return keyword is
                    CssValueKeyword.Auto or CssValueKeyword.Crispedges or CssValueKeyword.Geometricprecision or
                    CssValueKeyword.Optimizespeed;
            case CssPropertyId.Speak:
                return keyword is
                    CssValueKeyword.Digits or CssValueKeyword.LiteralPunctuation or CssValueKeyword.NoPunctuation or
                    CssValueKeyword.None or CssValueKeyword.Normal or CssValueKeyword.SpellOut;
            case CssPropertyId.StrokeLinecap:
                return keyword is
                    CssValueKeyword.Butt or CssValueKeyword.Round or CssValueKeyword.Square;
            case CssPropertyId.StrokeLinejoin:
                return keyword is
                    CssValueKeyword.Bevel or CssValueKeyword.Miter or CssValueKeyword.Round;
            case CssPropertyId.TableLayout:
                return keyword is
                    CssValueKeyword.Auto or CssValueKeyword.Fixed;
            case CssPropertyId.TextAlign:
                return keyword is
                    CssValueKeyword.WebkitAuto or CssValueKeyword.WebkitCenter or CssValueKeyword.WebkitLeft or
                    CssValueKeyword.WebkitMatchParent or CssValueKeyword.WebkitRight or CssValueKeyword.Center or
                    CssValueKeyword.End or CssValueKeyword.Justify or CssValueKeyword.Left or CssValueKeyword.Right or
                    CssValueKeyword.Start;
            case CssPropertyId.TextAlignLast:
                return keyword is
                    CssValueKeyword.Auto or CssValueKeyword.Center or CssValueKeyword.End or CssValueKeyword.Justify or
                    CssValueKeyword.Left or CssValueKeyword.Right or CssValueKeyword.Start;
            case CssPropertyId.TextAnchor:
                return keyword is
                    CssValueKeyword.End or CssValueKeyword.Middle or CssValueKeyword.Start;
            case CssPropertyId.TextAutospace:
                return keyword is
                    CssValueKeyword.NoAutospace or CssValueKeyword.Normal;
            case CssPropertyId.TextBoxTrim:
                return keyword is
                    CssValueKeyword.None or CssValueKeyword.TrimBoth or CssValueKeyword.TrimEnd or
                    CssValueKeyword.TrimStart;
            case CssPropertyId.TextDecorationSkipInk:
                return keyword is
                    CssValueKeyword.All or CssValueKeyword.Auto or CssValueKeyword.None;
            case CssPropertyId.TextDecorationStyle:
                return keyword is
                    CssValueKeyword.Dashed or CssValueKeyword.Dotted or CssValueKeyword.Double or
                    CssValueKeyword.Solid or CssValueKeyword.Wavy;
            case CssPropertyId.TextOrientation:
                return keyword is
                    CssValueKeyword.Mixed or CssValueKeyword.Sideways or CssValueKeyword.SidewaysRight or
                    CssValueKeyword.Upright;
            case CssPropertyId.TextRendering:
                return keyword is
                    CssValueKeyword.Auto or CssValueKeyword.Geometricprecision or CssValueKeyword.Optimizelegibility or
                    CssValueKeyword.Optimizespeed;
            case CssPropertyId.TextSpacingTrim:
                return keyword is
                    CssValueKeyword.Normal or CssValueKeyword.SpaceAll or CssValueKeyword.SpaceFirst or
                    CssValueKeyword.TrimStart;
            case CssPropertyId.TextWrapMode:
                return keyword is
                    CssValueKeyword.Nowrap or CssValueKeyword.Wrap;
            case CssPropertyId.TextWrapStyle:
                return keyword is
                    CssValueKeyword.Auto or CssValueKeyword.Balance or CssValueKeyword.Pretty or CssValueKeyword.Stable;
            case CssPropertyId.TransformBox:
                return keyword is
                    CssValueKeyword.BorderBox or CssValueKeyword.ContentBox or CssValueKeyword.FillBox or
                    CssValueKeyword.StrokeBox or CssValueKeyword.ViewBox;
            case CssPropertyId.TransformStyle:
                return keyword is
                    CssValueKeyword.Flat or CssValueKeyword.Preserve3d;
            case CssPropertyId.UnicodeBidi:
                return keyword is
                    CssValueKeyword.WebkitIsolate or CssValueKeyword.WebkitIsolateOverride or
                    CssValueKeyword.WebkitPlaintext or CssValueKeyword.BidiOverride or CssValueKeyword.Embed or
                    CssValueKeyword.Isolate or CssValueKeyword.IsolateOverride or CssValueKeyword.Normal or
                    CssValueKeyword.Plaintext;
            case CssPropertyId.UserSelect:
                return keyword is
                    CssValueKeyword.All or CssValueKeyword.Auto or CssValueKeyword.None or CssValueKeyword.Text;
            case CssPropertyId.VectorEffect:
                return keyword is
                    CssValueKeyword.NonScalingStroke or CssValueKeyword.None;
            case CssPropertyId.Visibility:
                return keyword is
                    CssValueKeyword.Collapse or CssValueKeyword.Hidden or CssValueKeyword.Visible;
            case CssPropertyId.WhiteSpaceCollapse:
                return keyword is
                    CssValueKeyword.BreakSpaces or CssValueKeyword.Collapse or CssValueKeyword.Preserve or
                    CssValueKeyword.PreserveBreaks;
            case CssPropertyId.WindowDrag:
                return keyword is
                    CssValueKeyword.Move or CssValueKeyword.None;
            case CssPropertyId.WordBreak:
                return keyword is
                    CssValueKeyword.AutoPhrase or CssValueKeyword.BreakAll or CssValueKeyword.BreakWord or
                    CssValueKeyword.KeepAll or CssValueKeyword.Normal;
            case CssPropertyId.WritingMode:
                return keyword is
                    CssValueKeyword.HorizontalTb or CssValueKeyword.Lr or CssValueKeyword.LrTb or CssValueKeyword.Rl or
                    CssValueKeyword.RlTb or CssValueKeyword.SidewaysLr or CssValueKeyword.SidewaysRl or
                    CssValueKeyword.Tb or CssValueKeyword.TbRl or CssValueKeyword.VerticalLr or
                    CssValueKeyword.VerticalRl;
            case CssPropertyId.WebkitBorderHorizontalSpacing:
            case CssPropertyId.WebkitBorderImage:
            case CssPropertyId.WebkitBorderVerticalSpacing:
            case CssPropertyId.WebkitBoxFlex:
            case CssPropertyId.WebkitBoxOrdinalGroup:
            case CssPropertyId.WebkitBoxReflect:
            case CssPropertyId.WebkitLineClamp:
            case CssPropertyId.WebkitLocale:
            case CssPropertyId.WebkitMaskBoxImageOutset:
            case CssPropertyId.WebkitMaskBoxImageRepeat:
            case CssPropertyId.WebkitMaskBoxImageSlice:
            case CssPropertyId.WebkitMaskBoxImageSource:
            case CssPropertyId.WebkitMaskBoxImageWidth:
            case CssPropertyId.WebkitMaskPositionX:
            case CssPropertyId.WebkitMaskPositionY:
            case CssPropertyId.WebkitPerspectiveOriginX:
            case CssPropertyId.WebkitPerspectiveOriginY:
            case CssPropertyId.WebkitTapHighlightColor:
            case CssPropertyId.WebkitTextDecorationsInEffect:
            case CssPropertyId.WebkitTextFillColor:
            case CssPropertyId.WebkitTextStrokeColor:
            case CssPropertyId.WebkitTextStrokeWidth:
            case CssPropertyId.WebkitTransformOriginX:
            case CssPropertyId.WebkitTransformOriginY:
            case CssPropertyId.WebkitTransformOriginZ:
            case CssPropertyId.AccentColor:
            case CssPropertyId.AlignContent:
            case CssPropertyId.AlignItems:
            case CssPropertyId.AlignSelf:
            case CssPropertyId.AnchorName:
            case CssPropertyId.AnchorScope:
            case CssPropertyId.AnimationComposition:
            case CssPropertyId.AnimationDelay:
            case CssPropertyId.AnimationDirection:
            case CssPropertyId.AnimationDuration:
            case CssPropertyId.AnimationFillMode:
            case CssPropertyId.AnimationIterationCount:
            case CssPropertyId.AnimationName:
            case CssPropertyId.AnimationPlayState:
            case CssPropertyId.AnimationRangeEnd:
            case CssPropertyId.AnimationRangeStart:
            case CssPropertyId.AnimationTimeline:
            case CssPropertyId.AnimationTimingFunction:
            case CssPropertyId.AnimationTrigger:
            case CssPropertyId.AspectRatio:
            case CssPropertyId.BackdropFilter:
            case CssPropertyId.BackgroundAttachment:
            case CssPropertyId.BackgroundBlendMode:
            case CssPropertyId.BackgroundClip:
            case CssPropertyId.BackgroundColor:
            case CssPropertyId.BackgroundImage:
            case CssPropertyId.BackgroundOrigin:
            case CssPropertyId.BackgroundPositionX:
            case CssPropertyId.BackgroundPositionY:
            case CssPropertyId.BackgroundRepeat:
            case CssPropertyId.BackgroundSize:
            case CssPropertyId.BaselineShift:
            case CssPropertyId.BlockSize:
            case CssPropertyId.BorderBlockEndColor:
            case CssPropertyId.BorderBlockEndWidth:
            case CssPropertyId.BorderBlockStartColor:
            case CssPropertyId.BorderBlockStartWidth:
            case CssPropertyId.BorderBottomColor:
            case CssPropertyId.BorderBottomLeftRadius:
            case CssPropertyId.BorderBottomRightRadius:
            case CssPropertyId.BorderBottomWidth:
            case CssPropertyId.BorderEndEndRadius:
            case CssPropertyId.BorderEndStartRadius:
            case CssPropertyId.BorderImageOutset:
            case CssPropertyId.BorderImageRepeat:
            case CssPropertyId.BorderImageSlice:
            case CssPropertyId.BorderImageSource:
            case CssPropertyId.BorderImageWidth:
            case CssPropertyId.BorderInlineEndColor:
            case CssPropertyId.BorderInlineEndWidth:
            case CssPropertyId.BorderInlineStartColor:
            case CssPropertyId.BorderInlineStartWidth:
            case CssPropertyId.BorderLeftColor:
            case CssPropertyId.BorderLeftWidth:
            case CssPropertyId.BorderRightColor:
            case CssPropertyId.BorderRightWidth:
            case CssPropertyId.BorderShape:
            case CssPropertyId.BorderStartEndRadius:
            case CssPropertyId.BorderStartStartRadius:
            case CssPropertyId.BorderTopColor:
            case CssPropertyId.BorderTopLeftRadius:
            case CssPropertyId.BorderTopRightRadius:
            case CssPropertyId.BorderTopWidth:
            case CssPropertyId.Bottom:
            case CssPropertyId.BoxShadow:
            case CssPropertyId.CaretColor:
            case CssPropertyId.Clip:
            case CssPropertyId.ClipPath:
            case CssPropertyId.Color:
            case CssPropertyId.ColorScheme:
            case CssPropertyId.ColumnCount:
            case CssPropertyId.ColumnGap:
            case CssPropertyId.ColumnHeight:
            case CssPropertyId.ColumnRuleColor:
            case CssPropertyId.ColumnRuleInsetCapEnd:
            case CssPropertyId.ColumnRuleInsetCapStart:
            case CssPropertyId.ColumnRuleInsetJunctionEnd:
            case CssPropertyId.ColumnRuleInsetJunctionStart:
            case CssPropertyId.ColumnRuleStyle:
            case CssPropertyId.ColumnRuleWidth:
            case CssPropertyId.ColumnWidth:
            case CssPropertyId.Contain:
            case CssPropertyId.ContainIntrinsicBlockSize:
            case CssPropertyId.ContainIntrinsicHeight:
            case CssPropertyId.ContainIntrinsicInlineSize:
            case CssPropertyId.ContainIntrinsicWidth:
            case CssPropertyId.ContainerName:
            case CssPropertyId.ContainerType:
            case CssPropertyId.Content:
            case CssPropertyId.CornerBottomLeftShape:
            case CssPropertyId.CornerBottomRightShape:
            case CssPropertyId.CornerEndEndShape:
            case CssPropertyId.CornerEndStartShape:
            case CssPropertyId.CornerStartEndShape:
            case CssPropertyId.CornerStartStartShape:
            case CssPropertyId.CornerTopLeftShape:
            case CssPropertyId.CornerTopRightShape:
            case CssPropertyId.CounterIncrement:
            case CssPropertyId.CounterReset:
            case CssPropertyId.CounterSet:
            case CssPropertyId.Cursor:
            case CssPropertyId.Cx:
            case CssPropertyId.Cy:
            case CssPropertyId.D:
            case CssPropertyId.Display:
            case CssPropertyId.DynamicRangeLimit:
            case CssPropertyId.Fill:
            case CssPropertyId.FillOpacity:
            case CssPropertyId.Filter:
            case CssPropertyId.FlexBasis:
            case CssPropertyId.FlexGrow:
            case CssPropertyId.FlexLineCount:
            case CssPropertyId.FlexShrink:
            case CssPropertyId.FlexWrap:
            case CssPropertyId.FloodColor:
            case CssPropertyId.FloodOpacity:
            case CssPropertyId.FontFamily:
            case CssPropertyId.FontFeatureSettings:
            case CssPropertyId.FontLanguageOverride:
            case CssPropertyId.FontPalette:
            case CssPropertyId.FontSize:
            case CssPropertyId.FontSizeAdjust:
            case CssPropertyId.FontStretch:
            case CssPropertyId.FontStyle:
            case CssPropertyId.FontVariantAlternates:
            case CssPropertyId.FontVariantCaps:
            case CssPropertyId.FontVariantEastAsian:
            case CssPropertyId.FontVariantLigatures:
            case CssPropertyId.FontVariantNumeric:
            case CssPropertyId.FontVariationSettings:
            case CssPropertyId.FontWeight:
            case CssPropertyId.GridAutoColumns:
            case CssPropertyId.GridAutoFlow:
            case CssPropertyId.GridAutoRows:
            case CssPropertyId.GridColumnEnd:
            case CssPropertyId.GridColumnStart:
            case CssPropertyId.GridRowEnd:
            case CssPropertyId.GridRowStart:
            case CssPropertyId.GridTemplateAreas:
            case CssPropertyId.GridTemplateColumns:
            case CssPropertyId.GridTemplateRows:
            case CssPropertyId.Height:
            case CssPropertyId.HyphenateCharacter:
            case CssPropertyId.HyphenateLimitChars:
            case CssPropertyId.InitialLetter:
            case CssPropertyId.InlineSize:
            case CssPropertyId.InsetBlockEnd:
            case CssPropertyId.InsetBlockStart:
            case CssPropertyId.InsetInlineEnd:
            case CssPropertyId.InsetInlineStart:
            case CssPropertyId.InterestDelayEnd:
            case CssPropertyId.InterestDelayStart:
            case CssPropertyId.JustifyContent:
            case CssPropertyId.JustifyItems:
            case CssPropertyId.JustifySelf:
            case CssPropertyId.Left:
            case CssPropertyId.LetterSpacing:
            case CssPropertyId.LightingColor:
            case CssPropertyId.LineHeight:
            case CssPropertyId.ListStyleImage:
            case CssPropertyId.ListStyleType:
            case CssPropertyId.MarginBlockEnd:
            case CssPropertyId.MarginBlockStart:
            case CssPropertyId.MarginBottom:
            case CssPropertyId.MarginInlineEnd:
            case CssPropertyId.MarginInlineStart:
            case CssPropertyId.MarginLeft:
            case CssPropertyId.MarginRight:
            case CssPropertyId.MarginTop:
            case CssPropertyId.MarginTrim:
            case CssPropertyId.MarkerEnd:
            case CssPropertyId.MarkerMid:
            case CssPropertyId.MarkerStart:
            case CssPropertyId.MaskClip:
            case CssPropertyId.MaskComposite:
            case CssPropertyId.MaskImage:
            case CssPropertyId.MaskMode:
            case CssPropertyId.MaskOrigin:
            case CssPropertyId.MaskRepeat:
            case CssPropertyId.MaskSize:
            case CssPropertyId.MathDepth:
            case CssPropertyId.MaxBlockSize:
            case CssPropertyId.MaxHeight:
            case CssPropertyId.MaxInlineSize:
            case CssPropertyId.MaxWidth:
            case CssPropertyId.MinBlockSize:
            case CssPropertyId.MinHeight:
            case CssPropertyId.MinInlineSize:
            case CssPropertyId.MinWidth:
            case CssPropertyId.ObjectPosition:
            case CssPropertyId.ObjectViewBox:
            case CssPropertyId.OffsetAnchor:
            case CssPropertyId.OffsetDistance:
            case CssPropertyId.OffsetPath:
            case CssPropertyId.OffsetPosition:
            case CssPropertyId.OffsetRotate:
            case CssPropertyId.Opacity:
            case CssPropertyId.Order:
            case CssPropertyId.Orphans:
            case CssPropertyId.OutlineColor:
            case CssPropertyId.OutlineOffset:
            case CssPropertyId.OutlineWidth:
            case CssPropertyId.OverflowClipMargin:
            case CssPropertyId.PaddingBlockEnd:
            case CssPropertyId.PaddingBlockStart:
            case CssPropertyId.PaddingBottom:
            case CssPropertyId.PaddingInlineEnd:
            case CssPropertyId.PaddingInlineStart:
            case CssPropertyId.PaddingLeft:
            case CssPropertyId.PaddingRight:
            case CssPropertyId.PaddingTop:
            case CssPropertyId.Page:
            case CssPropertyId.PaintOrder:
            case CssPropertyId.Perspective:
            case CssPropertyId.PerspectiveOrigin:
            case CssPropertyId.PositionAnchor:
            case CssPropertyId.PositionArea:
            case CssPropertyId.PositionTryFallbacks:
            case CssPropertyId.PositionVisibility:
            case CssPropertyId.Quotes:
            case CssPropertyId.R:
            case CssPropertyId.ReadingOrder:
            case CssPropertyId.Right:
            case CssPropertyId.Rotate:
            case CssPropertyId.RowGap:
            case CssPropertyId.RowRuleColor:
            case CssPropertyId.RowRuleInsetCapEnd:
            case CssPropertyId.RowRuleInsetCapStart:
            case CssPropertyId.RowRuleInsetJunctionEnd:
            case CssPropertyId.RowRuleInsetJunctionStart:
            case CssPropertyId.RowRuleStyle:
            case CssPropertyId.RowRuleWidth:
            case CssPropertyId.RubyOverhang:
            case CssPropertyId.Rx:
            case CssPropertyId.Ry:
            case CssPropertyId.Scale:
            case CssPropertyId.ScrollMarginBlockEnd:
            case CssPropertyId.ScrollMarginBlockStart:
            case CssPropertyId.ScrollMarginBottom:
            case CssPropertyId.ScrollMarginInlineEnd:
            case CssPropertyId.ScrollMarginInlineStart:
            case CssPropertyId.ScrollMarginLeft:
            case CssPropertyId.ScrollMarginRight:
            case CssPropertyId.ScrollMarginTop:
            case CssPropertyId.ScrollMarkerGroup:
            case CssPropertyId.ScrollPaddingBlockEnd:
            case CssPropertyId.ScrollPaddingBlockStart:
            case CssPropertyId.ScrollPaddingBottom:
            case CssPropertyId.ScrollPaddingInlineEnd:
            case CssPropertyId.ScrollPaddingInlineStart:
            case CssPropertyId.ScrollPaddingLeft:
            case CssPropertyId.ScrollPaddingRight:
            case CssPropertyId.ScrollPaddingTop:
            case CssPropertyId.ScrollSnapAlign:
            case CssPropertyId.ScrollSnapType:
            case CssPropertyId.ScrollTimelineAxis:
            case CssPropertyId.ScrollTimelineName:
            case CssPropertyId.ScrollbarColor:
            case CssPropertyId.ScrollbarGutter:
            case CssPropertyId.ShapeImageThreshold:
            case CssPropertyId.ShapeMargin:
            case CssPropertyId.ShapeOutside:
            case CssPropertyId.Size:
            case CssPropertyId.StopColor:
            case CssPropertyId.StopOpacity:
            case CssPropertyId.Stroke:
            case CssPropertyId.StrokeDasharray:
            case CssPropertyId.StrokeDashoffset:
            case CssPropertyId.StrokeMiterlimit:
            case CssPropertyId.StrokeOpacity:
            case CssPropertyId.StrokeWidth:
            case CssPropertyId.TabSize:
            case CssPropertyId.TextBoxEdge:
            case CssPropertyId.TextDecorationColor:
            case CssPropertyId.TextDecorationInset:
            case CssPropertyId.TextDecorationLine:
            case CssPropertyId.TextDecorationThickness:
            case CssPropertyId.TextEmphasisColor:
            case CssPropertyId.TextEmphasisPosition:
            case CssPropertyId.TextEmphasisStyle:
            case CssPropertyId.TextFit:
            case CssPropertyId.TextIndent:
            case CssPropertyId.TextJustify:
            case CssPropertyId.TextOverflow:
            case CssPropertyId.TextShadow:
            case CssPropertyId.TextSizeAdjust:
            case CssPropertyId.TextTransform:
            case CssPropertyId.TextUnderlineOffset:
            case CssPropertyId.TextUnderlinePosition:
            case CssPropertyId.TimelineScope:
            case CssPropertyId.TimelineTriggerActivationRangeEnd:
            case CssPropertyId.TimelineTriggerActivationRangeStart:
            case CssPropertyId.TimelineTriggerActiveRangeEnd:
            case CssPropertyId.TimelineTriggerActiveRangeStart:
            case CssPropertyId.TimelineTriggerName:
            case CssPropertyId.TimelineTriggerSource:
            case CssPropertyId.Top:
            case CssPropertyId.TouchAction:
            case CssPropertyId.Transform:
            case CssPropertyId.TransformOrigin:
            case CssPropertyId.TransitionBehavior:
            case CssPropertyId.TransitionDelay:
            case CssPropertyId.TransitionDuration:
            case CssPropertyId.TransitionProperty:
            case CssPropertyId.TransitionTimingFunction:
            case CssPropertyId.Translate:
            case CssPropertyId.TriggerScope:
            case CssPropertyId.VerticalAlign:
            case CssPropertyId.ViewTimelineAxis:
            case CssPropertyId.ViewTimelineInset:
            case CssPropertyId.ViewTimelineName:
            case CssPropertyId.ViewTransitionClass:
            case CssPropertyId.ViewTransitionGroup:
            case CssPropertyId.ViewTransitionName:
            case CssPropertyId.Widows:
            case CssPropertyId.Width:
            case CssPropertyId.WillChange:
            case CssPropertyId.WordSpacing:
            case CssPropertyId.X:
            case CssPropertyId.Y:
            case CssPropertyId.ZIndex:
            case CssPropertyId.Zoom:
                return false;
            default:
                throw new ArgumentOutOfRangeException(nameof(property), property, "The property has a different kind.");
        }
    }
}
