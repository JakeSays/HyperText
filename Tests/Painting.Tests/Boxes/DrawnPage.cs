using System;
using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using System.Text;
using HyperText.Dom;
using HyperText.Layout.Boxes;
using HyperText.Layout.Geometry;
using HyperText.Layout.Positions;
using HyperText.Layout.Scrolling;
using HyperText.Painting.Display;
using HyperText.Painting.Images;
using HyperText.Painting.Pages;
using HyperText.Painting.Recoloring;
using HyperText.Painting.Skia;
using HyperText.Parsing;
using HyperText.Style.Environment;
using HyperText.Style.Selectors;
using SkiaSharp;
using Xunit;

namespace HyperText.Painting.Tests.Boxes;

// A picture of a small document. Its body starts in the corner of the picture.
internal sealed class DrawnPage : IDisposable
{
    private const int Width = 400;
    private const int Height = 300;

    private readonly SKBitmap _bitmap = new(new SKImageInfo(Width, Height, SKColorType.Bgra8888, SKAlphaType.Premul));
    private readonly PageRenderer _renderer;
    private readonly Document _document;
    private readonly bool _isDark;
    private PhysicalOffset _window;

    public RenderedPage Page { get; private set; }

    public ImageStore Images => _renderer.Images;

    // Whether the page looks different at another position of the window.
    public bool DependsOnVisibleArea => _renderer.DependsOnVisibleArea;

    // A dark page gets its colors from the renderer, because its style sheet does not contain any.
    public DrawnPage(string markup, ScrollbarKind scrollbars = ScrollbarKind.Hidden, bool isDark = false)
    {
        _isDark = isDark;
        const string StyleSheet = "<style>body { margin: 0; font: 10px/1 Arial }</style>";
        _document = new HtmlParser(new HtmlParserOptions())
            .ParseDocument("<!DOCTYPE html>" + StyleSheet + markup, TestContext.Current.CancellationToken)
            .Document;
        _renderer = new PageRenderer(_document, new StyleEnvironment(new MediaEnvironment(isDark: isDark), fonts: PageRenderer.CreateMeasurer())) { ScrollbarKind = scrollbars };
        if (isDark)
        {
            _renderer.DarkPalette = new DarkPalette(new PaintColor(new Vector3(0.1f), 1), new PaintColor(new Vector3(0.9f), 1));
        }

        Draw();
    }

    public void Dispose()
    {
        _renderer.Dispose();
        _bitmap.Dispose();
    }

    // Scrolls the box of an element, and draws the page again.
    public void Scroll(string id, int left, int top)
    {
        var box = (LayoutBox)Page.Text.FindBox(GetElement(id))!;
        _renderer.ScrollPositions.Change(box, CreateOffset(left, top));
        Draw();
    }

    // Scrolls the box of an element by a distance, as the wheel of the mouse does.
    public void ScrollByUser(string id, int left, int top)
    {
        var box = (LayoutBox)Page.Text.FindBox(GetElement(id))!;
        var distance = CreateOffset(left, top);
        _renderer.ScrollPositions.RememberDirection(box, distance);
        _renderer.ScrollPositions.Change(box, _renderer.ScrollPositions.Find(box) + distance);
        Draw();
    }

    // Scrolls the window. The picture contains the part of the page that is visible then.
    public void ScrollWindow(int left, int top)
    {
        _window = CreateOffset(left, top);
        _renderer.VisibleArea = new PhysicalRect(_window, CreateSize());
        Draw();
    }

    // Draws the page again after a change of the document.
    [MemberNotNull(nameof(Page))]
    public void Draw()
    {
        var size = CreateSize();
        Page = _renderer.Render(size, size, TestContext.Current.CancellationToken);
        DrawAgain();
    }

    // Delivers a file with this text in place of the host, and draws the page again.
    public void AddFile(string uri, string file)
    {
        Images.Add(uri, Encoding.UTF8.GetBytes(file));
        UpdateFiles();
    }

    // Draws the page again after the host has reported something about its files.
    public void UpdateFiles()
    {
        _renderer.InvalidateBoxes();
        Draw();
    }

    // Draws the same page again, whose images can look different now.
    public void DrawAgain()
    {
        using var canvas = new SKCanvas(_bitmap);
        canvas.Clear(SKColors.White);
        canvas.Translate(-_window.Left.ToSingle(), -_window.Top.ToSingle());
        SkiaPainter.Draw(canvas, Page.DisplayList);
    }

    // Draws marks on top of the page.
    public void DrawMarks(PageMarks marks, MarkColors colors)
    {
        DrawAgain();
        using var canvas = new SKCanvas(_bitmap);
        SkiaPainter.Draw(canvas, MarkPainter.Paint(Page, marks, colors) ?? throw new ArgumentException("Nothing is marked.", nameof(marks)));
    }

    // Draws the page again with images that move or stand still. The time of the page itself always
    // stands still.
    public void ChangeAnimations(bool isPlaying, int? loopCount = null)
    {
        Func<double>? clock = isPlaying
            ? static () => 0
            : null;
        _renderer.ChangeClock(clock, loopCount);
        Draw();
    }

    // Draws the page again while the mouse points at something or presses it. The user can fill out
    // forms from now on.
    public void ChangePointer(PointerTarget? hovered, PointerTarget? active)
    {
        _renderer.Styles.InputEnabled = true;
        _renderer.Styles.ChangePointerTargets(hovered, active);
        Draw();
    }

    // Whether the page looks exactly like a new one with the same content.
    public bool LooksLikeNewPage()
    {
        using var page = new DrawnPage(_document.Body!.InnerHtml, isDark: _isDark);
        return _bitmap.GetPixelSpan().SequenceEqual(page._bitmap.GetPixelSpan());
    }

    // The color of a pixel, such as "#ff0000"
    public string FindColor(int x, int y)
    {
        var color = _bitmap.GetPixel(x, y);
        return $"#{color.Red:x2}{color.Green:x2}{color.Blue:x2}";
    }

    public Element GetElement(string id)
    {
        return _document.FindElementById(id) ?? throw new ArgumentException($"The page does not contain an element \"{id}\".", nameof(id));
    }

    // The colors in the middle of the squares from the left to the right, each as one letter. A
    // square has 10 pixels, and the row is that of this number of squares from the top.
    public string DescribeRow(int row, int count)
    {
        const int SquareSize = 10;
        const int Half = SquareSize / 2;
        var letters = new char[count];
        for (var i = 0; i < count; i++)
        {
            letters[i] = FindLetter(_bitmap.GetPixel((i * SquareSize) + Half, (row * SquareSize) + Half));
        }

        return new string(letters);
    }

    private static PhysicalOffset CreateOffset(int left, int top)
    {
        return new PhysicalOffset(LayoutUnit.FromPixels(left), LayoutUnit.FromPixels(top));
    }

    private static PhysicalSize CreateSize()
    {
        return new PhysicalSize(LayoutUnit.FromPixels(Width), LayoutUnit.FromPixels(Height));
    }

    private static char FindLetter(SKColor color)
    {
        if (color == SKColors.White)
        {
            return '-';
        }

        if (color.Red > color.Green && color.Red > color.Blue)
        {
            return 'r';
        }

        return color.Green > color.Blue
            ? 'g'
            : 'b';
    }
}
