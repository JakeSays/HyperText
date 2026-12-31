using System.Collections.Immutable;
using HyperText.Dom;

namespace HyperText.Parsing;

/// <summary>What the markup of a tree contains besides the ordinary nodes.</summary>
public sealed class HtmlSerializerOptions
{
    /// <summary>
    /// Whether shadow roots that are marked as serializable are included as templates.
    /// </summary>
    public bool IncludesSerializableShadowRoots { get; }

    /// <summary>Other shadow roots to include, also closed ones.</summary>
    public ImmutableArray<ShadowRoot> ShadowRoots { get; }

    /// <summary>
    /// Whether text inside of <c>noscript</c> is markup already. The value must be the same as in
    /// <see cref="HtmlParserOptions.IsScriptingEnabled" />, so that the parser creates the same
    /// tree again.
    /// </summary>
    public bool IsScriptingEnabled { get; }

    /// <summary>Creates the options.</summary>
    /// <param name="includesSerializableShadowRoots">
    /// Whether serializable shadow roots are included.
    /// </param>
    /// <param name="shadowRoots">Other shadow roots to include.</param>
    /// <param name="isScriptingEnabled">
    /// Whether text inside of <c>noscript</c> is markup already.
    /// </param>
    public HtmlSerializerOptions(
        bool includesSerializableShadowRoots = false,
        ImmutableArray<ShadowRoot> shadowRoots = default,
        bool isScriptingEnabled = false)
    {
        IncludesSerializableShadowRoots = includesSerializableShadowRoots;
        ShadowRoots = shadowRoots.IsDefault
            ? []
            : shadowRoots;
        IsScriptingEnabled = isScriptingEnabled;
    }

    internal bool Includes(ShadowRoot shadowRoot)
    {
        return (IncludesSerializableShadowRoots && shadowRoot.Options.IsSerializable) || ShadowRoots.Contains(shadowRoot);
    }
}
