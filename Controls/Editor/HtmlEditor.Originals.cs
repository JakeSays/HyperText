using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Std.Html.Controls.Messages;
using Std.Html.Controls.Resources;
using Std.Html.Dom;
using Std.Html.Dom.Elements;
using Std.Html.Dom.Svg;
using Std.Html.Editing.Cleaning;
using Std.Html.Editing.Content;
using Std.Html.Editing.Formats;
using Std.Html.Editing.Images;
using Std.Html.Editing.Outgoing;
using Std.Html.Painting.Images;
using Std.Html.Painting.Pages;
using Std.Html.Parsing;
using Std.Html.Style.Rules;

namespace Std.Html.Controls.Editor;

// Replies and forwarded messages, which contain a copy of the original
public sealed partial class HtmlEditor
{
    /// <summary>Defines the property <see cref="QuotedCss" />.</summary>
    public static readonly StyledProperty<QuotedCss> QuotedCssProperty =
        AvaloniaProperty.Register<HtmlEditor, QuotedCss>(nameof(QuotedCss));

    /// <summary>
    /// What happens to the CSS of the original in the next reply, forwarded message or draft. The default is
    /// <see cref="Editing.Cleaning.QuotedCss.Override" />. With <see cref="Editing.Cleaning.QuotedCss.KeepOriginal" />, the host should
    /// check <see cref="OutgoingMessage.HasHiddenContent" /> before sending. A draft needs the same setting as the message that it was
    /// saved from, because it would lose its <c>style</c> elements and its hidden elements otherwise.
    /// </summary>
    public QuotedCss QuotedCss
    {
        get => GetValue(QuotedCssProperty);
        set => SetValue(QuotedCssProperty, value);
    }

    /// <summary>
    /// Starts a reply. It contains an empty line for the new text, and the original as a quote. The quote looks like the original, but
    /// lacks scripts and images that track the reader. <see cref="QuotedCss" /> decides whether it also lacks everything else that the
    /// user cannot see.
    /// </summary>
    /// <param name="original">The HTML text of the original.</param>
    /// <param name="introduction">
    /// The plain text above the quote, for example with the sender and the date. It can have several lines, or be empty.
    /// </param>
    /// <param name="address">The address of the original for relative links, or null.</param>
    /// <returns>Whether the control displays all of the message.</returns>
    public Task<LoadOutcome> StartReply(string original, string introduction, string? address = null)
    {
        return StartWithOriginal(original, introduction, address, false);
    }

    /// <summary>
    /// Starts a message that forwards another one. This is the same as a reply, but the original does not look like a quote.
    /// </summary>
    /// <param name="original">The HTML text of the original.</param>
    /// <param name="introduction">
    /// The plain text above the original, for example with its sender, date and subject. It can have several lines, or be empty.
    /// </param>
    /// <param name="address">The address of the original for relative links, or null.</param>
    /// <returns>Whether the control displays all of the message.</returns>
    public Task<LoadOutcome> StartForward(string original, string introduction, string? address = null)
    {
        return StartWithOriginal(original, introduction, address, true);
    }

    private Task<LoadOutcome> StartWithOriginal(string original, string introduction, string? address, bool isForward)
    {
        ArgumentNullException.ThrowIfNull(introduction);

        // The host can change its settings while the work in the background goes on.
        var defaultFormats = new Dictionary<InheritedFormat, string>(_options.DefaultFormats);
        return LoadCopy(original, address, false, content => MessageMarkup.CreateReply(content, introduction, isForward, defaultFormats));
    }

    // The texts and pictures that the user cannot see. Only a quote with its original CSS can contain them.
    private HashSet<Node> FindHiddenNodes(Message message)
    {
        var hiddenNodes = new HashSet<Node>();
        if (MessageParts.FindSheets(message.Document).Count == 0 || FindUpdatedPage() is not { } page)
        {
            return hiddenNodes;
        }

        var visibleNodes = VisibleContentFinder.Find(page).Nodes;
        foreach (var node in message.Document.Body!.Descendants)
        {
            // The finder only knows an SVG image as a whole, so its texts always stay in it.
            var isVisible = node is not (Text or ImageElement)
                || IsInDrawing(node)
                || (page.Text.FindBox(node) is { } box && visibleNodes.Contains(box));
            if (!isVisible)
            {
                hiddenNodes.Add(node);
            }
        }

        return hiddenNodes;
    }

    private static bool IsInDrawing(Node node)
    {
        var ancestor = node.Parent;
        while (ancestor is not null and not SvgRootElement)
        {
            ancestor = ancestor.Parent;
        }

        return ancestor is not null;
    }

    // Displays a message with a clean copy of another one.
    private Task<LoadOutcome> LoadCopy(string original, string? address, bool isDraft, Func<DocumentFragment, string> createMarkup)
    {
        ArgumentNullException.ThrowIfNull(original);
        var baseAddress = NormalizeAddress(address);

        // A plain text does not have any CSS.
        var isPlainText = !AllowFormatting;
        var css = isPlainText
            ? QuotedCss.Override
            : QuotedCss;
        var defaultFormats = new Dictionary<InheritedFormat, string>(_options.DefaultFormats);

        // The addresses in the copy are complete, so the new message does not need one.
        return LoadMessage(CreateCopy, null);

        async Task<MessageSource> CreateCopy(CancellationToken cancellationToken)
        {
            var limits = Limits;
            var settings = CreateOriginalSettings();
            var source = await CreateSource(original, baseAddress, css, isDraft, null, null, createMarkup, cancellationToken);
            return isPlainText
                ? await Task.Run(() => ConvertToPlainText(source, defaultFormats, settings, limits, cancellationToken), cancellationToken)
                : source;
        }
    }

    // Cleans content for the editor. The filter can remove more of it. The existing images are those of the message that the content
    // becomes a part of, or null for a new message.
    private async Task<MessageSource> CreateSource(
        string original,
        string? baseAddress,
        QuotedCss css,
        bool isDraft,
        Action<DocumentFragment>? filter,
        ImageStore? existingImages,
        Func<DocumentFragment, string> createMarkup,
        CancellationToken cancellationToken)
    {
        var limits = Limits;
        var settings = CreateOriginalSettings();
        var source = new MessageSource(original);
        using var message = await Task.Run(() => Prepare(source, baseAddress, settings, limits, true, cancellationToken), cancellationToken);
        await AddStyleSheets(message, settings, cancellationToken);
        return await Task.Run(CopyOriginal, cancellationToken);

        MessageSource CopyOriginal()
        {
            var page = message.Render(settings, cancellationToken);
            var copy = css switch
            {
                QuotedCss.Override => new ContentCleaner(message.Styles, page, message.Images.Selector, isDraft).CreateCopy(cancellationToken),
                QuotedCss.KeepOriginal => OriginalCopier.CreateCopy(message.Styles, message.Images.Selector, isDraft, cancellationToken),
                _ => throw new ArgumentOutOfRangeException(nameof(css), css, "The value is not defined."),
            };
            filter?.Invoke(copy);
            var embedder = new ImageEmbedder(existingImages);
            embedder.Embed(copy);
            return new MessageSource(createMarkup(copy), embedder.Images, message.ParseOutcome is HtmlParseOutcome.Complete);
        }
    }

    // The original looks as it does for the user, but always in its light version, and with finished animations. The size of the text is the usual
    // one, and the style sheet of the host does not apply, because the reader of the new message has other settings.
    private PageSettings CreateOriginalSettings()
    {
        const double UsualScaling = 1;
        const double UsualFontSize = 16;
        var current = CreateSettings(Bounds.Width);
        return new PageSettings(
            current.Width / current.Zoom,
            current.WindowHeight / current.Zoom,
            UsualScaling,
            UsualScaling,
            false,
            null,
            current.Fonts,
            UsualFontSize,
            null,
            false,
            null,
            current.ScrollbarKind,
            false,
            current.FieldTexts,
            current.HasImagePlaceholders);
    }

    // Loads the style sheets that the original refers to with the help of the host. Each of them can refer to others.
    private async Task AddStyleSheets(Message message, PageSettings settings, CancellationToken cancellationToken)
    {
        if (ResourceProvider is not { } provider)
        {
            return;
        }

        var knownAddresses = new HashSet<string>(StringComparer.Ordinal);
        while (true)
        {
            var addresses = new List<string>();
            foreach (var address in message.Styles.ExternalSheets.MissingAddresses)
            {
                if (knownAddresses.Add(address))
                {
                    addresses.Add(address);
                }
            }

            if (addresses.Count == 0)
            {
                return;
            }

            var requests = addresses.ConvertAll(address => new ResourceRequest(ResourceKind.StyleSheet, address, address, null, null));
            var contents = await Task.WhenAll(requests.ConvertAll(request => LoadFile(provider, request, cancellationToken)));
            cancellationToken.ThrowIfCancellationRequested();
            for (var i = 0; i < addresses.Count; i++)
            {
                var text = contents[i] is { } content
                    ? StyleSheetDecoder.Decode(content.Data.Span, content.Charset)
                    : null;
                message.Styles.AddExternalSheet(addresses[i], text);
            }

            message.Invalidate();
            await Task.Run(() => message.Render(settings, cancellationToken), cancellationToken);
        }
    }
}
