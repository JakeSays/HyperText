using System;

namespace HyperText.Parsing;

/// <summary>The limits and rules of an <see cref="HtmlParser" />.</summary>
public sealed class HtmlParserOptions
{
    private const int DefaultMaximumNodeCount = 500_000;
    private const int DefaultMaximumOpenElementCount = 5_000;
    private const int DefaultMaximumTreeDepth = 512;

    /// <summary>The number of nodes at which the parser stops.</summary>
    /// <remarks>
    /// A short message can contain markup that produces billions of nodes, because open formatting
    /// elements are repeated in every new paragraph. The last tag before the limit can still exceed
    /// it slightly.
    /// </remarks>
    public int MaximumNodeCount { get; }

    /// <summary>
    /// The number of elements that are open at the same time at which the parser stops.
    /// </summary>
    /// <remarks>
    /// Some tags make the parser search the open elements, so markup with very many missing end
    /// tags could keep it busy for minutes. A host that shows such markup from a source that it
    /// trusts can use a larger value.
    /// </remarks>
    public int MaximumOpenElementCount { get; }

    /// <summary>
    /// The number of open elements from which on a new element becomes a sibling of the last one.
    /// </summary>
    /// <remarks>
    /// Nothing is lost at this limit. Browsers based on Chromium use 512, so with another value the
    /// tree of deeply nested markup differs from theirs.
    /// </remarks>
    public int MaximumTreeDepth { get; }

    /// <summary>
    /// Whether a template with a <c>shadowrootmode</c> attribute creates a shadow root, as when a
    /// browser loads a page.
    /// </summary>
    /// <remarks>
    /// If the value is false, such a template is an ordinary one, and its content is invisible.
    /// </remarks>
    public bool AllowsShadowRoots { get; }

    /// <summary>
    /// Whether the content of <c>noscript</c> is only text, as in a browser that runs scripts.
    /// Scripts never run here, so the usual value is false.
    /// </summary>
    public bool IsScriptingEnabled { get; }

    internal HtmlSanitizer? Sanitizer { get; }

    /// <summary>Creates options. Every value that is left out has its default.</summary>
    /// <param name="maximumNodeCount">
    /// The number of nodes at which the parser stops, which is at least 1.
    /// </param>
    /// <param name="maximumOpenElementCount">
    /// The number of open elements at which the parser stops, which is at least 1.
    /// </param>
    /// <param name="maximumTreeDepth">
    /// The number of open elements from which on new elements become siblings, which is at least 1.
    /// </param>
    /// <param name="allowsShadowRoots">Whether a template can create a shadow root.</param>
    /// <param name="isScriptingEnabled">
    /// Whether the markup is read as in a browser that runs scripts.
    /// </param>
    /// <param name="sanitizer">
    /// Decides which parts of the markup stay, or null to keep everything. The options keep a copy,
    /// so later changes to the object do not affect them.
    /// </param>
    public HtmlParserOptions(int maximumNodeCount = DefaultMaximumNodeCount, int maximumOpenElementCount = DefaultMaximumOpenElementCount,
        int maximumTreeDepth = DefaultMaximumTreeDepth, bool allowsShadowRoots = true, bool isScriptingEnabled = false, HtmlSanitizer? sanitizer = null)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(maximumNodeCount, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(maximumOpenElementCount, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(maximumTreeDepth, 1);
        MaximumNodeCount = maximumNodeCount;
        MaximumOpenElementCount = maximumOpenElementCount;
        MaximumTreeDepth = maximumTreeDepth;
        AllowsShadowRoots = allowsShadowRoots;
        IsScriptingEnabled = isScriptingEnabled;
        Sanitizer = sanitizer?.Clone();
    }
}
