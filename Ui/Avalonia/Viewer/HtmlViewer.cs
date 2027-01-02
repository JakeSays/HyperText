using System;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using HyperText.Dom;
using HyperText.Painting.Loading;
using HyperText.Ui.Avalonia.Hosting;
using HyperText.Ui.Avalonia.Html;
using HyperText.Ui.Common.Fields;
using HyperText.Ui.Common.Viewer;

namespace HyperText.Ui.Avalonia.Viewer;

/// <summary>
/// Displays an HTML message. The control uses the width of its container and reports the height
/// that it needs, so it usually is inside a <see cref="ScrollViewer" />.
/// </summary>
public sealed class HtmlViewer : HtmlControl
{
    /// <summary>Defines the property <see cref="InputEnabled" />.</summary>
    public static readonly StyledProperty<bool> InputEnabledProperty =
        AvaloniaProperty.Register<HtmlViewer, bool>(nameof(InputEnabled));

    /// <summary>Defines the property <see cref="FocusedLink" />.</summary>
    public static readonly DirectProperty<HtmlViewer, string?> FocusedLinkProperty =
        AvaloniaProperty.RegisterDirect<HtmlViewer, string?>(nameof(FocusedLink), static viewer => viewer.FocusedLink);

    private static readonly SettingMap<HtmlViewer> Settings = new();

    private string? _focusedLink;

    /// <summary>
    /// Whether the user can fill out the forms of a message. The default is false: the control
    /// displays the fields, but they do not react.
    /// </summary>
    /// <remarks>
    /// The control never sends anything itself. The event <see cref="FormSubmitted" /> reports the
    /// data to the host. Forms in messages are a common way to steal passwords, so a host should
    /// display where the data would go. The host can also read the current values of all fields
    /// from the <see cref="HtmlControl.Document" />.
    /// </remarks>
    public bool InputEnabled
    {
        get => GetValue(InputEnabledProperty);
        set => SetValue(InputEnabledProperty, value);
    }

    /// <summary>
    /// The URI of the link that the user has selected with the Tab key, or null. The message
    /// displays a ring around this link, and the Enter key activates it. An application should
    /// display the URI in the same place as <see cref="HtmlControl.HoveredLink" />.
    /// </summary>
    public string? FocusedLink
    {
        get => _focusedLink;
        private set => SetAndRaise(FocusedLinkProperty, ref _focusedLink, value);
    }

    internal new ViewerController Controller => (ViewerController)base.Controller;

    /// <summary>
    /// The user has submitted a form, and all of its values are valid. This only happens if
    /// <see cref="InputEnabled" /> is true. The host decides whether the data goes anywhere.
    /// </summary>
    public event EventHandler<FormSubmittedEventArgs>? FormSubmitted;

    static HtmlViewer()
    {
        Settings.Add(InputEnabledProperty, static viewer => viewer.Controller.InputEnabled = viewer.InputEnabled);
    }

    /// <summary>Creates an empty control.</summary>
    public HtmlViewer()
        : base(static host => new ViewerController(host))
    {
        Settings.CopyAll(this);
        Controller.FocusedLinkChanged += (_, _) => FocusedLink = Controller.FocusedLink;
        Controller.FormSubmitted += (_, e) => FormSubmitted?.Invoke(this, e);
    }

    /// <summary>
    /// Displays a message. The work happens in the background, and the previous message stays
    /// visible until the new one is ready.
    /// </summary>
    /// <param name="markup">The HTML text.</param>
    /// <param name="uri">The URI of the message for relative links, or null.</param>
    /// <returns>Whether the control displays all of the message.</returns>
    public Task<LoadOutcome> Load(string markup, string? uri = null)
    {
        return Controller.Load(markup, uri);
    }

    /// <summary>
    /// Displays a message. The work happens in the background, and the previous message stays
    /// visible until the new one is ready.
    /// </summary>
    /// <param name="content">
    /// The bytes of the HTML text. They must not change before the control has finished.
    /// </param>
    /// <param name="encoding">
    /// The encoding from the header of the message, or null. If it is missing, the text itself
    /// decides.
    /// </param>
    /// <param name="uri">The URI of the message for relative links, or null.</param>
    /// <returns>Whether the control displays all of the message.</returns>
    public Task<LoadOutcome> Load(ReadOnlyMemory<byte> content, string? encoding, string? uri = null)
    {
        return Controller.Load(content, encoding, uri);
    }

    /// <summary>
    /// Displays a document that the application has created. The work happens in the background,
    /// and the previous document stays visible until the new one is ready.
    /// </summary>
    /// <remarks>
    /// The control uses the document itself and not a copy. The application must not change it
    /// before the result is there. From then on, it can change the document on the thread of the
    /// control, and the page follows. A document only belongs to one control at a time.
    /// </remarks>
    /// <param name="document">The document.</param>
    /// <param name="uri">
    /// The URI of the document for relative links, or null if the document already has one.
    /// </param>
    /// <param name="keepFiles">
    /// Whether the new document can use the images, style sheets and fonts that the current one has
    /// loaded. This is useful for another version of the same document. Otherwise, the control
    /// requests them from the <see cref="HtmlControl.ResourceProvider" /> again.
    /// </param>
    /// <returns>Whether the control displays all of the document.</returns>
    /// <exception cref="InvalidOperationException">
    /// Another control already uses the document.
    /// </exception>
    public Task<LoadOutcome> Load(Document document, string? uri = null, bool keepFiles = false)
    {
        ArgumentNullException.ThrowIfNull(document);
        return Controller.Load(document, uri, keepFiles);
    }

    /// <summary>Removes the current message, and stops the preparation of another one.</summary>
    public void Clear()
    {
        Controller.Clear();
    }

    /// <summary>Applies the settings of the control.</summary>
    /// <param name="change">The property and its values.</param>
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        Settings.Copy(this, change.Property);
    }
}
