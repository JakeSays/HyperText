using System;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using HyperText.Dom;
using HyperText.Layout.Loading;
using HyperText.Painting;
using HyperText.Painting.Printing;
using HyperText.Ui.Avalonia.Editor;
using HyperText.Ui.Avalonia.Email;
using HyperText.Ui.Avalonia.Hosting;
using HyperText.Ui.Avalonia.Viewer;
using HyperText.Ui.Common.Fields;
using HyperText.Ui.Common.Hosting;
using HyperText.Ui.Common.Html;
using ResourceProvider = HyperText.Painting.Loading.ResourceProvider;

namespace HyperText.Ui.Avalonia.Html;

/// <summary>
/// The common base of <see cref="HtmlViewer" /> and <see cref="HtmlEditor" />. It displays an HTML
/// document, for example an email message, and lets the user select, copy and search text.
/// </summary>
/// <remarks>
/// The control uses the width of its container and reports the height that it needs, so it is
/// usually inside a <see cref="ScrollViewer" />. It never loads anything from the internet, never
/// runs a script, and never opens a link. The host does all of this, or decides against it. The
/// application has to draw with Skia, which is the default of Avalonia.
/// </remarks>
public abstract partial class HtmlControl : Control
{
    /// <summary>Defines the property <see cref="ResourceProvider" />.</summary>
    public static readonly StyledProperty<ResourceProvider?> ResourceProviderProperty =
        AvaloniaProperty.Register<HtmlControl, ResourceProvider?>(nameof(ResourceProvider));

    /// <summary>Defines the property <see cref="Zoom" />.</summary>
    public static readonly StyledProperty<double> ZoomProperty =
        AvaloniaProperty.Register<HtmlControl, double>(nameof(Zoom), HtmlController.DefaultZoom, validate: IsPositive);

    /// <summary>Defines the property <see cref="DefaultFontFamily" />.</summary>
    public static readonly StyledProperty<string> DefaultFontFamilyProperty =
        AvaloniaProperty.Register<HtmlControl, string>(nameof(DefaultFontFamily), HtmlController.DefaultFamily);

    /// <summary>Defines the property <see cref="DefaultFontSize" />.</summary>
    public static readonly StyledProperty<double> DefaultFontSizeProperty =
        AvaloniaProperty.Register<HtmlControl, double>(nameof(DefaultFontSize), HtmlController.DefaultSize, validate: IsPositive);

    /// <summary>Defines the property <see cref="UserStyleSheet" />.</summary>
    public static readonly StyledProperty<string?> UserStyleSheetProperty =
        AvaloniaProperty.Register<HtmlControl, string?>(nameof(UserStyleSheet));

    /// <summary>Defines the property <see cref="Limits" />.</summary>
    public static readonly StyledProperty<HtmlLimits> LimitsProperty =
        AvaloniaProperty.Register<HtmlControl, HtmlLimits>(nameof(Limits), HtmlLimits.Default);

    /// <summary>Defines the property <see cref="ColorScheme" />.</summary>
    public static readonly StyledProperty<ColorScheme> ColorSchemeProperty =
        AvaloniaProperty.Register<HtmlControl, ColorScheme>(nameof(ColorScheme));

    /// <summary>Defines the property <see cref="UnsupportedDarkMode" />.</summary>
    public static readonly StyledProperty<UnsupportedDarkMode> UnsupportedDarkModeProperty =
        AvaloniaProperty.Register<HtmlControl, UnsupportedDarkMode>(nameof(UnsupportedDarkMode));

    /// <summary>Defines the property <see cref="DarkBackground" />.</summary>
    public static readonly StyledProperty<Color> DarkBackgroundProperty =
        AvaloniaProperty.Register<HtmlControl, Color>(nameof(DarkBackground), ToolkitConverter.Convert(HtmlController.DefaultDarkBackground));

    /// <summary>Defines the property <see cref="DarkText" />.</summary>
    public static readonly StyledProperty<Color> DarkTextProperty =
        AvaloniaProperty.Register<HtmlControl, Color>(nameof(DarkText), ToolkitConverter.Convert(HtmlController.DefaultDarkText));

    /// <summary>Defines the property <see cref="PlayAnimations" />.</summary>
    public static readonly StyledProperty<bool> PlayAnimationsProperty =
        AvaloniaProperty.Register<HtmlControl, bool>(nameof(PlayAnimations), true);

    /// <summary>Defines the property <see cref="AnimationLoopCount" />.</summary>
    public static readonly StyledProperty<int?> AnimationLoopCountProperty =
        AvaloniaProperty.Register<HtmlControl, int?>(nameof(AnimationLoopCount), validate: static count => count is null or > 0);

    /// <summary>Defines the property <see cref="OverlayScrollBars" />.</summary>
    public static readonly StyledProperty<bool> OverlayScrollBarsProperty =
        AvaloniaProperty.Register<HtmlControl, bool>(nameof(OverlayScrollBars));

    /// <summary>Defines the property <see cref="ShowImagePlaceholders" />.</summary>
    public static readonly StyledProperty<bool> ShowImagePlaceholdersProperty =
        AvaloniaProperty.Register<HtmlControl, bool>(nameof(ShowImagePlaceholders), true);

    /// <summary>Defines the property <see cref="UseCustomCursors" />.</summary>
    public static readonly StyledProperty<bool> UseCustomCursorsProperty =
        AvaloniaProperty.Register<HtmlControl, bool>(nameof(UseCustomCursors), true);

    /// <summary>Defines the property <see cref="IsLoadingResources" />.</summary>
    public static readonly DirectProperty<HtmlControl, bool> IsLoadingResourcesProperty =
        AvaloniaProperty.RegisterDirect<HtmlControl, bool>(nameof(IsLoadingResources), static control => control.IsLoadingResources);

    private static readonly SettingMap<HtmlControl> Settings = new();

    private readonly ControlHost _host;
    private bool _isLoadingResources;

    /// <summary>
    /// Supplies images and other files. If it is null, the control only displays what the message
    /// itself contains.
    /// </summary>
    public ResourceProvider? ResourceProvider
    {
        get => GetValue(ResourceProviderProperty);
        set => SetValue(ResourceProviderProperty, value);
    }

    /// <summary>The factor for the size of everything. The default is 1.</summary>
    public double Zoom
    {
        get => GetValue(ZoomProperty);
        set => SetValue(ZoomProperty, value);
    }

    /// <summary>
    /// The font for messages that do not choose one. The default is Times New Roman.
    /// </summary>
    public string DefaultFontFamily
    {
        get => GetValue(DefaultFontFamilyProperty);
        set => SetValue(DefaultFontFamilyProperty, value);
    }

    /// <summary>
    /// The size of the font for messages that do not choose one. The default is 16.
    /// </summary>
    public double DefaultFontSize
    {
        get => GetValue(DefaultFontSizeProperty);
        set => SetValue(DefaultFontSizeProperty, value);
    }

    /// <summary>
    /// A style sheet for every message, or null. Its rules have less weight than those of the
    /// message, except for important ones, which have more. For example,
    /// <c>body { font-family: Arial !important }</c> replaces the font of most messages.
    /// </summary>
    /// <remarks>
    /// The style sheet only changes how the control displays a message. A message from the editor
    /// never contains any of its rules.
    /// </remarks>
    public string? UserStyleSheet
    {
        get => GetValue(UserStyleSheetProperty);
        set => SetValue(UserStyleSheetProperty, value);
    }

    /// <summary>The limits for the next message.</summary>
    public HtmlLimits Limits
    {
        get => GetValue(LimitsProperty);
        set => SetValue(LimitsProperty, value);
    }

    /// <summary>
    /// The colors that the user prefers. The default is <see cref="ColorScheme.Light" />.
    /// </summary>
    public ColorScheme ColorScheme
    {
        get => GetValue(ColorSchemeProperty);
        set => SetValue(ColorSchemeProperty, value);
    }

    /// <summary>
    /// What happens with a message that does not have a design for dark colors if
    /// <see cref="ColorScheme" /> is <see cref="ColorScheme.Dark" />. The default is
    /// <see cref="UnsupportedDarkMode.ShowAsDesigned" />.
    /// </summary>
    public UnsupportedDarkMode UnsupportedDarkMode
    {
        get => GetValue(UnsupportedDarkModeProperty);
        set => SetValue(UnsupportedDarkModeProperty, value);
    }

    /// <summary>
    /// The color that replaces white with <see cref="UnsupportedDarkMode.Recolor" />, for example
    /// the background of the application. The message then looks like a part of the window.
    /// </summary>
    public Color DarkBackground
    {
        get => GetValue(DarkBackgroundProperty);
        set => SetValue(DarkBackgroundProperty, value);
    }

    /// <summary>
    /// The color that replaces black with <see cref="UnsupportedDarkMode.Recolor" />.
    /// </summary>
    public Color DarkText
    {
        get => GetValue(DarkTextProperty);
        set => SetValue(DarkTextProperty, value);
    }

    /// <summary>
    /// Whether animations play. Otherwise, animated images show their first frame, and everything
    /// that a style sheet animates looks as if this was finished already. In both cases, a click on
    /// an animated image stops or plays it. If the image is a link, the user has to hold the Shift
    /// key. The default is true.
    /// </summary>
    public bool PlayAnimations
    {
        get => GetValue(PlayAnimationsProperty);
        set => SetValue(PlayAnimationsProperty, value);
    }

    /// <summary>
    /// How often an animated image plays before it stops at its last frame. If the value is null,
    /// the file of the image decides, and most of them never stop. This is the default. An
    /// animation of a style sheet repeats at most this often.
    /// </summary>
    public int? AnimationLoopCount
    {
        get => GetValue(AnimationLoopCountProperty);
        set => SetValue(AnimationLoopCountProperty, value);
    }

    /// <summary>
    /// Whether the scroll bars of boxes in the message are on top of the content. They are thin
    /// lines then, until the mouse points at them. Otherwise, they have a place of their own beside
    /// the content, as in Chrome. This is the default.
    /// </summary>
    public bool OverlayScrollBars
    {
        get => GetValue(OverlayScrollBarsProperty);
        set => SetValue(OverlayScrollBarsProperty, value);
    }

    /// <summary>
    /// Whether an image that the host has not downloaded appears as a frame with a small picture
    /// and the alternative text. If the message defines the size of the image, the frame already
    /// has it, so the text does not move when the image arrives. Otherwise, such an image looks
    /// broken. The default is true.
    /// </summary>
    /// <remarks>
    /// This applies to the images for which the host returns
    /// <see cref="ResourceContent.NotDownloaded" />, and to all missing images if there is no
    /// <see cref="ResourceProvider" />.
    /// </remarks>
    public bool ShowImagePlaceholders
    {
        get => GetValue(ShowImagePlaceholdersProperty);
        set => SetValue(ShowImagePlaceholdersProperty, value);
    }

    /// <summary>
    /// Whether the CSS property <c>cursor</c> can replace the mouse pointer by an image, or hide it
    /// with <c>none</c>. Otherwise, the pointer always has one of the shapes of the operating
    /// system. The default is true, but false in an <see cref="EmailEditor" />.
    /// </summary>
    /// <remarks>
    /// An image can look like a pointer at another place, so an application should set this to
    /// false for content from strangers, such as email. As in browsers, an image only appears if it
    /// has at most 128 × 128 CSS pixels, and if it is completely inside the visible part of the
    /// control. Its file comes from the <see cref="ResourceProvider" />.
    /// </remarks>
    public bool UseCustomCursors
    {
        get => GetValue(UseCustomCursorsProperty);
        set => SetValue(UseCustomCursorsProperty, value);
    }

    /// <summary>
    /// The words that form fields contain in addition to the content of the message. A host
    /// replaces them to translate them.
    /// </summary>
    public FieldLabels FieldLabels
    {
        get => Controller.FieldLabels;
        set => Controller.FieldLabels = value;
    }

    /// <summary>
    /// Whether the message still waits for images, style sheets or fonts from the
    /// <see cref="ResourceProvider" />. This starts with each new message, and ends when all files
    /// are visible or not available. A host can wait for this before it displays the control.
    /// </summary>
    public bool IsLoadingResources
    {
        get => _isLoadingResources;
        private set => SetAndRaise(IsLoadingResourcesProperty, ref _isLoadingResources, value);
    }

    /// <summary>
    /// The document of the current message, or null. A host can use it on the thread of the
    /// control.
    /// </summary>
    /// <remarks>
    /// In an <see cref="HtmlViewer" />, the host can also change the document. The page displays
    /// all changes with the next layout. In an <see cref="HtmlEditor" />, only commands may change
    /// it, because the user can undo them.
    /// </remarks>
    public Document? Document => Controller.Document;

    /// <summary>
    /// The vertical position to which the control has scrolled its container by itself, or null if
    /// this has not happened yet. The control does this if the page changes above the visible part,
    /// so that the visible text stays in its place. A host that follows the scroll position can
    /// distinguish this from a movement by the user.
    /// </summary>
    public double? AnchoredPosition => Controller.AnchoredPosition;

    // Contains the behavior of the control. This class only passes events and settings on to it.
    internal HtmlController Controller { get; }

    internal HtmlInputClient InputClient { get; }

    static HtmlControl()
    {
        ClipToBoundsProperty.OverrideDefaultValue<HtmlControl>(true);
        FocusableProperty.OverrideDefaultValue<HtmlControl>(true);
        Settings.Add(ResourceProviderProperty, static control => control.Controller.ResourceProvider = control.ResourceProvider);
        Settings.Add(ZoomProperty, static control => control.Controller.Zoom = control.Zoom);
        Settings.Add(DefaultFontFamilyProperty, static control => control.Controller.DefaultFontFamily = control.DefaultFontFamily);
        Settings.Add(DefaultFontSizeProperty, static control => control.Controller.DefaultFontSize = control.DefaultFontSize);
        Settings.Add(UserStyleSheetProperty, static control => control.Controller.UserStyleSheet = control.UserStyleSheet);
        Settings.Add(LimitsProperty, static control => control.Controller.Limits = control.Limits);
        Settings.Add(ColorSchemeProperty, static control => control.Controller.ColorScheme = control.ColorScheme);
        Settings.Add(UnsupportedDarkModeProperty, static control => control.Controller.UnsupportedDarkMode = control.UnsupportedDarkMode);
        Settings.Add(DarkBackgroundProperty, static control => control.Controller.DarkBackground = ToolkitConverter.Convert(control.DarkBackground));
        Settings.Add(DarkTextProperty, static control => control.Controller.DarkText = ToolkitConverter.Convert(control.DarkText));
        Settings.Add(PlayAnimationsProperty, static control => control.Controller.PlayAnimations = control.PlayAnimations);
        Settings.Add(AnimationLoopCountProperty, static control => control.Controller.AnimationLoopCount = control.AnimationLoopCount);
        Settings.Add(OverlayScrollBarsProperty, static control => control.Controller.OverlayScrollBars = control.OverlayScrollBars);
        Settings.Add(ShowImagePlaceholdersProperty, static control => control.Controller.ShowImagePlaceholders = control.ShowImagePlaceholders);
        Settings.Add(UseCustomCursorsProperty, static control => control.Controller.UseCustomCursors = control.UseCustomCursors);
        Settings.Add(SelectionColorProperty, static control => control.Controller.SelectionColor = ToolkitConverter.Convert(control.SelectionColor));
        AcceptInput();
    }

    private protected HtmlControl(Func<ControllerHost, HtmlController> createController)
    {
        _host = new ControlHost(this);
        InputClient = new HtmlInputClient(this);
        Controller = createController(_host);
        Settings.CopyAll(this);
        Controller.IsLoadingResourcesChanged += (_, _) => IsLoadingResources = Controller.IsLoadingResources;
        FollowSelection();
        LayoutUpdated += (_, _) => Controller.FollowLayout();
        StartTouch();
    }

    /// <summary>
    /// Requests all files again that were not available. A host calls this after the user has
    /// allowed remote images.
    /// </summary>
    public void ReloadResources()
    {
        Controller.ReloadResources();
    }

    /// <summary>
    /// Lays out the displayed document in pages for printing. This happens in the background with a
    /// copy of the document, so the control stays as it is, and the user can go on.
    /// </summary>
    /// <param name="options">The paper and the like, or null for the default options.</param>
    /// <param name="cancellationToken">
    /// Cancels the preparation. The result is empty in this case.
    /// </param>
    /// <returns>
    /// The pages. The result is empty while the control does not display a document.
    /// </returns>
    public Task<PaginatedDocument> Paginate(PrintOptions? options = null, CancellationToken cancellationToken = default)
    {
        return Controller.Paginate(options, cancellationToken);
    }

    /// <summary>Draws the visible part of the message.</summary>
    /// <param name="context">The target.</param>
    public override void Render(DrawingContext context)
    {
        if (Controller.CreatePicture() is { } picture)
        {
            context.Custom(new PageDrawOperation(new Rect(Bounds.Size), picture));
        }
    }

    /// <summary>Lays out the message for the width of the container.</summary>
    /// <param name="availableSize">The size of the container.</param>
    /// <returns>The size of the whole message.</returns>
    protected override Size MeasureOverride(Size availableSize)
    {
        return ToolkitConverter.Convert(Controller.Measure(availableSize.Width));
    }

    /// <summary>Uses all of the place that the container assigns.</summary>
    /// <param name="finalSize">The size of the place.</param>
    /// <returns>The same size.</returns>
    protected override Size ArrangeOverride(Size finalSize)
    {
        Controller.Arrange();
        ArrangePeers(finalSize);
        return finalSize;
    }

    /// <summary>Applies the settings of the control.</summary>
    /// <param name="change">The property and its values.</param>
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        Settings.Copy(this, change.Property);
    }

    /// <summary>Starts to follow the scale factor of the screen.</summary>
    /// <param name="e">The new place in the application.</param>
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        if (TopLevel.GetTopLevel(this) is { } window)
        {
            window.ScalingChanged += OnScalingChanged;
        }

        EffectiveViewportChanged += OnViewportChanged;
        InvalidateMeasure();
    }

    /// <summary>Stops to follow the scale factor of the screen.</summary>
    /// <param name="e">The previous place in the application.</param>
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        if (TopLevel.GetTopLevel(this) is { } window)
        {
            window.ScalingChanged -= OnScalingChanged;
        }

        EffectiveViewportChanged -= OnViewportChanged;
        _host.ShowPointer(null);
        base.OnDetachedFromVisualTree(e);
    }

    private static bool IsPositive(double number)
    {
        return number > 0 && double.IsFinite(number);
    }

    private void OnViewportChanged(object? sender, EffectiveViewportChangedEventArgs e)
    {
        Controller.ChangeViewport(ToolkitConverter.Convert(e.EffectiveViewport.Size));
    }

    private void OnScalingChanged(object? sender, EventArgs e)
    {
        InvalidateMeasure();
        InvalidateVisual();
    }
}
