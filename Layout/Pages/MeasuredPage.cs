using System.Threading;
using HyperText.Dom;
using HyperText.Layout.Boxes;
using HyperText.Layout.Floats;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Images;
using HyperText.Layout.Svg;
using HyperText.Layout.Text;
using HyperText.Style.Environment;

namespace HyperText.Layout.Pages;

// Lays out a document that the application draws itself. The images only have a size.
internal sealed class MeasuredPage : DocumentLayout
{
    private PageSettings _settings;

    public override SizedImageStore Images { get; }

    public MeasuredPage(Document document, PageSettings settings)
        : this(document, settings, settings.Fonts.CreateFonts(document, settings.Environment, settings.DefaultFontFamily, settings.Limits))
    {
    }

    private MeasuredPage(Document document, PageSettings settings, DocumentFonts fonts)
        : base(document, fonts, settings.Limits, settings.Formats)
    {
        _settings = settings;
        Images = new SizedImageStore(CreateSelector(settings.Environment), settings, document);
    }

    // Lays out the current state of the document in a window with this size in pixels of the
    // screen.
    public LaidOutPage Layout(PhysicalSize window, CancellationToken cancellationToken)
    {
        return Layout(window, window, cancellationToken);
    }

    // Changes the size of the window or the settings of the user.
    public void ChangeEnvironment(StyleEnvironment environment, string defaultFontFamily)
    {
        var hasOtherFonts = DocumentFonts.ChangeEnvironment(environment, defaultFontFamily);
        var needsNewBoxes = hasOtherFonts || !environment.HasSameDefaults(_settings.Environment);
        _settings = _settings.WithEnvironment(environment, defaultFontFamily);
        if (needsNewBoxes)
        {
            Images.ChangeSettings(_settings);
        }

        ChangeEnvironment(environment, needsNewBoxes);
    }

    protected override SvgScene CreateScene(LayoutTree tree, BoxFragment root)
    {
        return SvgScene.Create(tree, root, _settings.Limits.MaximumSvgShapeCount);
    }

    protected override FloatShapeFactory CreateFloatShapes()
    {
        return new CalculatedShapeCreator(_settings);
    }
}
