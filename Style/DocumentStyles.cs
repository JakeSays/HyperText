using System;
using System.Collections.Immutable;
using System.Threading;
using HyperText.Css;
using HyperText.Css.ObjectModel;
using HyperText.Dom;
using HyperText.Style.Environment;
using HyperText.Style.Rules;

namespace HyperText.Style;

/// <summary>
/// The styles of a document, for example to find the color of an element after parsing.
/// </summary>
/// <remarks>
/// <para>
/// The values are the result of all style sheets, <c>style</c> attributes, old attributes such as
/// <c>bgcolor</c>, inheritance, variables and calculations. They always fit the current state of
/// the document, also after changes.
/// </para>
/// <para>
/// Their text is that of <c>getComputedStyle</c> in browsers. For example, a line height of
/// <c>1.5</c> is a number of pixels, and the width of a border whose style is <c>none</c> is
/// <c>0px</c>.
/// </para>
/// <para>
/// This class does not calculate any places or sizes. A width of <c>auto</c> or <c>50%</c>
/// therefore stays as it is, and so do the functions of <c>transform</c>. Rules in
/// <c>@container</c> that depend on a size do not apply, and units such as <c>ch</c> use the usual
/// proportions of a font. The class <c>DocumentRenderer</c> does all of this. Animations look as if
/// they were finished.
/// </para>
/// <para>
/// A document can only have one object of this class at a time. Like the document, it is for a
/// single thread.
/// </para>
/// </remarks>
public sealed class DocumentStyles : IDisposable
{
    private readonly StyleEngine _engine;
    private readonly StyleReader _reader;
    private readonly EditableSheets _sheets;
    private string? _userStyleSheet;
    private bool _isDisposed;

    /// <summary>
    /// The names of all properties with a value of their own. Shorthands such as <c>margin</c> are
    /// not in the list, and neither are other names for the same value, such as
    /// <c>margin-inline-start</c>.
    /// </summary>
    public static ImmutableArray<string> PropertyNames { get; } = FindPropertyNames();

    /// <summary>The document.</summary>
    public Document Document => _engine.Document;

    /// <summary>Connects the styles with a document.</summary>
    /// <param name="document">
    /// The document. If it refers to files with relative URIs, it needs a URI itself.
    /// </param>
    /// <param name="options">
    /// The window and the settings of the user, or null for the default of each.
    /// </param>
    /// <param name="limits">
    /// The limits of the style engine, or null for the default of each.
    /// </param>
    /// <param name="parserLimits">
    /// The limits of the CSS parser, or null for the default of each.
    /// </param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// A size in the options is negative or not a number.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// A control or another object already uses the document.
    /// </exception>
    public DocumentStyles(
        Document document,
        DocumentStyleOptions? options = null,
        StyleOptions? limits = null,
        CssParserOptions? parserLimits = null)
    {
        var usedOptions = options ?? new DocumentStyleOptions();
        var environment = CreateEnvironment(usedOptions);
        StyleEngine.PrepareDocument(document);
        _engine = new StyleEngine(document, environment, limits, parserLimits);
        _reader = new StyleReader(_engine, usedOptions.DefaultFontFamily);
        _sheets = new EditableSheets(_engine);
        ChangeUserStyleSheet(usedOptions.UserStyleSheet);
    }

    /// <summary>
    /// Ends the connection with the document. After that, another object can use it.
    /// </summary>
    public void Dispose()
    {
        if (!_isDisposed)
        {
            _isDisposed = true;
            _engine.Dispose();
            StyleEngine.ClearStyles(Document);
        }
    }

    /// <summary>Changes the window or the settings of the user.</summary>
    /// <param name="options">
    /// The new options. Later changes of this object do not have an effect.
    /// </param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// A size in the options is negative or not a number.
    /// </exception>
    public void ChangeOptions(DocumentStyleOptions options)
    {
        ObjectDisposedException.ThrowIf(_isDisposed, this);
        _engine.ChangeEnvironment(CreateEnvironment(options));
        _reader.DefaultFontFamily = options.DefaultFontFamily;
        ChangeUserStyleSheet(options.UserStyleSheet);
    }

    /// <summary>Finds the value of a property.</summary>
    /// <param name="element">
    /// An element of the document. It can also be one with <c>display: none</c>.
    /// </param>
    /// <param name="property">
    /// The name of a property such as <c>color</c>, of a shorthand such as <c>margin</c>, or of a
    /// variable such as <c>--accent</c>.
    /// </param>
    /// <returns>
    /// The value as text, for example <c>rgb(255, 0, 0)</c> or <c>12px</c>. It is empty for a
    /// variable that is not defined, and for a shorthand that cannot express the values of its
    /// parts, for example <c>border</c> if the sides differ.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// The element is not in the document, or the property does not exist.
    /// </exception>
    public string GetValue(Element element, string property)
    {
        ObjectDisposedException.ThrowIf(_isDisposed, this);
        return _reader.GetValue(element, property);
    }

    /// <summary>
    /// Finds the value of a property for a part of an element, such as <c>::before</c>.
    /// </summary>
    /// <param name="element">An element of the document.</param>
    /// <param name="part">
    /// The name of the part, for example <c>::before</c>, <c>::marker</c> or <c>::placeholder</c>.
    /// </param>
    /// <param name="property">The name of a property, a shorthand or a variable.</param>
    /// <returns>
    /// The value as text, or null if the style sheets lack rules for this part of the element. The
    /// colors of highlights such as <c>::selection</c> are not available.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// The element is not in the document, or the property does not exist.
    /// </exception>
    public string? FindPartValue(Element element, string part, string property)
    {
        ObjectDisposedException.ThrowIf(_isDisposed, this);
        return _reader.FindPartValue(element, part, property);
    }

    /// <summary>
    /// Finds all style sheets of the document, so that the application can read and change their
    /// rules.
    /// </summary>
    /// <remarks>
    /// The result contains <c>&lt;style&gt;</c> elements, files of <c>&lt;link&gt;</c> elements,
    /// and files that other style sheets import, if <see cref="AddStyleSheet(string, string?)" />
    /// added them. An imported one is directly in front of the one that imports it. A change has an
    /// effect on all values at once. For a file, the change stays in memory: the application can
    /// save <see cref="StyleSheet.ToString" />.
    /// </remarks>
    /// <returns>
    /// The style sheets in the order of the document, whether they apply to this window or not.
    /// </returns>
    public ImmutableArray<StyleSheet> FindStyleSheets()
    {
        ObjectDisposedException.ThrowIf(_isDisposed, this);
        return _sheets.FindAll();
    }

    /// <summary>
    /// Finds the URIs of all style sheets that the document refers to and that
    /// <see cref="AddStyleSheet(string, string?)" /> has not added yet.
    /// </summary>
    /// <remarks>
    /// This class never loads anything itself. A new style sheet can import others, so an
    /// application that loads them calls this method again until the result is empty.
    /// </remarks>
    /// <returns>The absolute URIs.</returns>
    public ImmutableArray<string> FindMissingStyleSheets()
    {
        ObjectDisposedException.ThrowIf(_isDisposed, this);

        // This reads all style sheets, which finds the URIs.
        _engine.FindSheets();
        return [.. _engine.ExternalSheets.MissingSheets.Keys];
    }

    /// <summary>Adds a style sheet that the document refers to.</summary>
    /// <param name="uri">The URI from <see cref="FindMissingStyleSheets" />.</param>
    /// <param name="text">The CSS, or null if the style sheet is not available.</param>
    public void AddStyleSheet(string uri, string? text)
    {
        ObjectDisposedException.ThrowIf(_isDisposed, this);
        _engine.AddExternalSheet(uri, text);
    }

    /// <summary>Adds a style sheet that the document refers to, as the bytes of its file.</summary>
    /// <param name="uri">The URI from <see cref="FindMissingStyleSheets" />.</param>
    /// <param name="bytes">The content of the file.</param>
    /// <param name="encoding">
    /// The name of the encoding from the response of the server, for example <c>utf-8</c>, or null.
    /// The file can also contain it.
    /// </param>
    public void AddStyleSheet(string uri, ReadOnlySpan<byte> bytes, string? encoding)
    {
        AddStyleSheet(uri, StyleSheetDecoder.Decode(bytes, encoding));
    }

    /// <summary>
    /// Computes the styles of all elements at once. This is only necessary to cancel the work for a
    /// large document. All other methods compute what they need themselves.
    /// </summary>
    /// <param name="cancellationToken">Cancels the work.</param>
    /// <exception cref="OperationCanceledException">The work was canceled.</exception>
    public void Update(CancellationToken cancellationToken)
    {
        ObjectDisposedException.ThrowIf(_isDisposed, this);
        _engine.Update(cancellationToken);
    }

    private static ImmutableArray<string> FindPropertyNames()
    {
        var names = ImmutableArray.CreateBuilder<string>();
        for (var property = CssProperties.FirstLonghand; property < CssProperties.FirstShorthand; property++)
        {
            if (StyleProperties.HasField(property))
            {
                names.Add(CssProperties.GetName(property));
            }
        }

        return names.DrainToImmutable();
    }

    private static StyleEnvironment CreateEnvironment(DocumentStyleOptions options)
    {
        return new StyleEnvironment(options.CreateMedia(), fontSize: (float)options.DefaultFontSize);
    }

    private void ChangeUserStyleSheet(string? text)
    {
        if (text != _userStyleSheet)
        {
            _userStyleSheet = text;
            _engine.ChangeUserSheet(text);
        }
    }
}
