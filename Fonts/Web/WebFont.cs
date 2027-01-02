using System;
using System.Collections.Immutable;
using System.Runtime.CompilerServices;
using HarfBuzzSharp;
using HyperText.Css;
using HyperText.Css.Rules;
using HyperText.Css.Values;
using HyperText.Dom;
using HyperText.Dom.Uris;
using HyperText.Layout.Loading;
using HyperText.Style;

namespace HyperText.Fonts.Web;

// A rule "@font-face": the files of a font, and what it is for
internal sealed class WebFont
{
    private const float FullPercentage = 100;
    private const int BoldThreshold = 600;

    private readonly ImmutableArray<CssValue> _sources;
    private readonly CharacterSet? _characters;
    private readonly float _sizeFactor;
    private readonly float? _ascent;
    private readonly float? _descent;
    private readonly float? _lineGap;
    private readonly ImmutableArray<Feature> _features;
    private readonly CssValue? _variations;

    // The files that the style sheet contains itself, for each source. Their URIs are often very
    // long, so they are only read once.
    private readonly StrongBox<WebFontFile?>?[] _includedFiles;

    public string Family { get; }

    public FontCapabilities Capabilities { get; }

    private WebFont(CssDescriptorRule rule, string family, ImmutableArray<CssValue> sources)
    {
        Family = family;
        Capabilities = FontCapabilities.Create(rule);
        _sources = sources;
        _includedFiles = new StrongBox<WebFontFile?>?[sources.Length];
        _characters = CharacterSet.Create(rule.Find(CssDescriptor.UnicodeRange));
        _sizeFactor = FindShare(rule, CssDescriptor.SizeAdjust) ?? 1;
        _ascent = FindShare(rule, CssDescriptor.AscentOverride);
        _descent = FindShare(rule, CssDescriptor.DescentOverride);
        _lineGap = FindShare(rule, CssDescriptor.LineGapOverride);
        _features = FontFeatures.CreateSettings(rule.Find(CssDescriptor.FontFeatureSettings));
        _variations = rule.Find(CssDescriptor.FontVariationSettings);
    }

    // The result is null if the rule does not have a name or a file.
    public static WebFont? Create(CssDescriptorRule rule)
    {
        return rule.Find(CssDescriptor.FontFamily) is CssFontFamilyValue family && rule.Find(CssDescriptor.Src) is CssListValue sources
            ? new WebFont(rule, family.Name, sources.Values)
            : null;
    }

    // Finds the first file that is available. The result is null if there is none, and the next
    // font of the style then replaces this one.
    public FontCandidate? CreateCandidate(WebFontContext context, FontStyleGroup style, FontRequest request, float size)
    {
        var features = _features.AddRange(context.Alternates.FindFeatures(Family, style.FontVariantAlternates));
        for (var i = 0; i < _sources.Length; i++)
        {
            if (_sources[i] is not CssFontSourceValue value)
            {
                continue;
            }

            WebFontFile? file;
            if (value.LocalName is { } name)
            {
                file = context.Library.FindByFullName(name) is { } face
                    ? context.Store.InstalledFonts.GetFile(face)
                    : null;
            }
            else if (_includedFiles[i] is { } includedFile)
            {
                file = includedFile.Value;
            }
            else if (FindUri(context.Document, value) is not { } uri)
            {
                continue;
            }
            else if (!context.Store.Find(uri, out file))
            {
                var webRequest = new ResourceRequest(ResourceKind.Font, value.Url!.Uri, uri);
                return new FontCandidate(context.Store, webRequest, CreateAdjustment(false, false, features));
            }
            else if (DataUri.IsData(uri))
            {
                _includedFiles[i] = new StrongBox<WebFontFile?>(file);
            }

            if (file is not null)
            {
                return CreateCandidate(file, context, style, request, features, size);
            }
        }

        return null;
    }

    // The URI of a file, or null if browsers do not support its format.
    private static string? FindUri(Document document, CssFontSourceValue source)
    {
        const string OldFormat = ".eot";
        if (source.Url is not { } url || StyleUris.Resolve(document, url) is not { } uri)
        {
            return null;
        }

        var isOldFile = source.Format.Length == 0
            && !DataUri.IsData(uri)
            && uri.EndsWith(OldFormat, StringComparison.OrdinalIgnoreCase);
        return isOldFile
            ? null
            : uri;
    }

    private static float? FindShare(CssDescriptorRule rule, CssDescriptor descriptor)
    {
        return FontNumbers.Find(rule.Find(descriptor)) is { } percentage
            ? percentage / FullPercentage
            : null;
    }

    private FontCandidate CreateCandidate(
        WebFontFile file,
        WebFontContext context,
        FontStyleGroup style,
        FontRequest request,
        ImmutableArray<Feature> features,
        float size)
    {
        var typeface = file.Face.Typeface;
        var isBoldSynthetic = Capabilities.Weight.Maximum < BoldThreshold
            && request.Weight >= BoldThreshold
            && style.FontSynthesisWeight is CssValueKeyword.Auto
            && typeface.FontWeight < BoldThreshold;
        var isSlantSynthetic = Capabilities.Slant.Maximum < FontRequest.ItalicSlant
            && request.Slant >= FontRequest.ItalicSlant
            && style.FontSynthesisStyle is CssValueKeyword.Auto
            && !typeface.IsItalic;
        var colors = file.Palettes is null
            ? null
            : context.Palettes.FindColors(style.FontPalette, Family, file.Palettes);
        var selector = new AxisSelector(file, Capabilities, request);

        // As in Chrome, an installed font has its own style, unless there are settings for it.
        var hasSettings = colors is not null || selector.ChangesAxis(_variations) || selector.ChangesAxis(style.FontVariationSettings);
        if (!file.Axes.IsEmpty && (hasSettings || !file.IsInstalled))
        {
            selector.SelectStyle();
            selector.ApplySettings(_variations);
            selector.ApplySettings(style.FontVariationSettings);
            isBoldSynthetic &= !selector.HasBold;
            isSlantSynthetic &= !selector.HasSlant;
            if (!file.IsInstalled)
            {
                selector.SelectOpticalSize(style.FontOpticalSizing, size * _sizeFactor / context.Zoom);
            }
        }

        return new FontCandidate(file.GetVariant(selector.Axes, colors), CreateAdjustment(isBoldSynthetic, isSlantSynthetic, features));
    }

    private FontAdjustment CreateAdjustment(bool isBoldSynthetic, bool isSlantSynthetic, ImmutableArray<Feature> features)
    {
        return new FontAdjustment(
            isBoldSynthetic,
            isSlantSynthetic,
            _sizeFactor,
            _ascent,
            _descent,
            _lineGap,
            _characters,
            features);
    }
}
