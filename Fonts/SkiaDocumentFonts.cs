using System;
using System.Collections.Generic;
using System.Linq;
using HyperText.Dom;
using HyperText.Fonts.Web;
using HyperText.Layout.Loading;
using HyperText.Layout.Text;
using HyperText.Style.Environment;
using HyperText.Style.Rules;

namespace HyperText.Fonts;

// The fonts of one document. Installed fonts come from the library, which several documents can
// share.
internal sealed class SkiaDocumentFonts : DocumentFonts
{
    private readonly Document _document;
    private readonly FontLibrary _library;
    private readonly int _maximumCachedLength;

    // The settings of the owner, which do not contain the fonts of the document
    private StyleEnvironment _environment;

    // Fonts depend on the size of the text, so every document has its own.
    private SkiaFontProvider _provider;

    // The fonts of the style sheets, and the settings for all other fonts
    private WebFontCollection _webFonts;
    private bool _hasFontRules;

    // The measurer of the owner, and the same one together with the fonts of the document. A new
    // one would mean that all styles have changed.
    private SkiaFontMeasurer? _baseMeasurer;
    private SkiaFontMeasurer? _measurer;

    // The state of the rules and of the files for these fonts, or null if they have to be created
    // again
    private StyleDefinitions? _definitions;
    private int _fileChangeCount;

    public FontSettings Settings { get; private set; }

    public FontRendering Rendering { get; private set; }

    // The files of the fonts in the style sheets
    public WebFontStore Files { get; }

    public override SkiaFontProvider Provider => _provider;

    // If the owner has a measurer of another kind, that stays.
    public override StyleEnvironment Environment
    {
        get
        {
            if (_environment.Fonts is not SkiaFontMeasurer measurer)
            {
                return _environment;
            }

            if (_measurer is null || _baseMeasurer != measurer || !_measurer.Uses(_webFonts))
            {
                _baseMeasurer = measurer;
                _measurer = measurer.WithWebFonts(_webFonts);
            }

            return _environment.WithFonts(_measurer);
        }
    }

    public override bool IsBlocking
    {
        get => Files.IsBlocking;
        set => Files.IsBlocking = value;
    }

    public SkiaDocumentFonts(
        Document document,
        StyleEnvironment environment,
        FontSettings settings,
        FontRendering rendering,
        WebFontStore files,
        FontLibrary library,
        int maximumCachedLength)
    {
        _document = document;
        _environment = environment;
        _library = library;
        _maximumCachedLength = maximumCachedLength;
        Settings = settings;
        Rendering = rendering;
        Files = files;
        _webFonts = CreateWebFonts(null);
        _provider = CreateProvider(false);
    }

    public override bool ChangeEnvironment(StyleEnvironment environment, string defaultFamily)
    {
        var settings = Settings.WithStandard(defaultFamily);
        var rendering = Rendering.Unadapted.Adapt(environment.Media.PixelRatio);

        // A new measurer makes the styles start again.
        var measurer = settings.Equals(Settings) && rendering.Equals(Rendering)
            ? _environment.Fonts
            : new SkiaFontMeasurer(settings, rendering, _library);
        return ChangeSettings(environment.WithFonts(measurer), settings, rendering);
    }

    // The same for an owner with a measurer of its own. The result is true if the text can look
    // different.
    public bool ChangeSettings(StyleEnvironment environment, FontSettings settings, FontRendering rendering)
    {
        var hasOtherFonts = !settings.Equals(Settings) || !rendering.Equals(Rendering);
        var hasOtherZoom = environment.Zoom != _environment.Zoom;
        _environment = environment;
        if (!hasOtherFonts && !hasOtherZoom)
        {
            return false;
        }

        // The old fonts have sizes that the text does not have anymore.
        Settings = settings;
        Rendering = rendering;
        _webFonts = CreateWebFonts(null);
        _hasFontRules = false;
        _definitions = null;
        _provider = CreateProvider(false);
        return true;
    }

    public override bool Update(StyleDefinitions definitions)
    {
        var changeCount = Files.ChangeCount;
        if (changeCount == _fileChangeCount && _definitions is not null && HasSameFonts(definitions, _definitions))
        {
            _definitions = definitions;
            return false;
        }

        _definitions = definitions;
        _fileChangeCount = changeCount;
        var hasRules = !definitions.Fonts.IsEmpty || !definitions.FontFeatures.IsEmpty || !definitions.FontPalettes.IsEmpty;
        if (!hasRules && !_hasFontRules)
        {
            return false;
        }

        _hasFontRules = hasRules;
        _webFonts = CreateWebFonts(definitions);
        _provider = CreateProvider(false);
        return true;
    }

    // The same fonts for a PDF file, which needs the characters of all glyphs
    public SkiaFontProvider CreateProviderForPaper()
    {
        return CreateProvider(true);
    }

    public override List<ResourceRequest> DequeueRequests()
    {
        return Files.DequeueRequests();
    }

    public override void Add(string uri, ReadOnlyMemory<byte> content)
    {
        Files.Add(uri, content);
    }

    public override void AddFailure(string uri)
    {
        Files.AddFailure(uri);
    }

    public override void ForgetFailures()
    {
        Files.ForgetFailures();
    }

    private static bool HasSameFonts(StyleDefinitions first, StyleDefinitions second)
    {
        return first == second
            || (first.Fonts.SequenceEqual(second.Fonts)
                && first.FontPalettes.SequenceEqual(second.FontPalettes)
                && first.FontFeatures.SequenceEqual(second.FontFeatures));
    }

    private SkiaFontProvider CreateProvider(bool keepsText)
    {
        return new SkiaFontProvider(Settings, Rendering, _webFonts, keepsText, _maximumCachedLength, _library);
    }

    // Most documents do not have any rules for fonts. Their styles can still contain settings for
    // installed fonts.
    private WebFontCollection CreateWebFonts(StyleDefinitions? definitions)
    {
        var context = new WebFontContext(
            _document,
            Files,
            _library,
            new FontPaletteSelector(definitions?.FontPalettes ?? [], new MediaValueContext(_environment)),
            new FontAlternates(definitions?.FontFeatures ?? []),
            _environment.Zoom);
        return new WebFontCollection(definitions?.Fonts ?? [], context);
    }
}
