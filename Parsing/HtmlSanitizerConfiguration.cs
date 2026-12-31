using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using HyperText.Dom;

namespace HyperText.Parsing;

/// <summary>
/// The rules of an <see cref="HtmlSanitizer" />, as in the HTML Standard's <c>SanitizerConfig</c>.
/// </summary>
/// <remarks>
/// Elements, attributes and processing instructions each have either a list of allowed ones or a
/// list of removed ones. A property that is null is not specified.
/// </remarks>
public sealed class HtmlSanitizerConfiguration
{
    /// <summary>The elements to keep. All others are removed together with their content.</summary>
    public ImmutableList<SanitizerElement>? AllowedElements { get; }

    /// <summary>The elements to remove together with their content. All others stay.</summary>
    public ImmutableList<ElementName>? RemovedElements { get; }

    /// <summary>The elements to remove while their content stays.</summary>
    public ImmutableList<ElementName>? ReplacedElements { get; }

    /// <summary>The attributes to keep on every element.</summary>
    public ImmutableList<AttributeName>? AllowedAttributes { get; }

    /// <summary>The attributes to remove from every element.</summary>
    public ImmutableList<AttributeName>? RemovedAttributes { get; }

    /// <summary>The targets of the processing instructions to keep.</summary>
    public ImmutableList<string>? AllowedInstructions { get; }

    /// <summary>The targets of the processing instructions to remove.</summary>
    public ImmutableList<string>? RemovedInstructions { get; }

    /// <summary>Whether comments stay.</summary>
    public bool? KeepsComments { get; }

    /// <summary>
    /// Whether every attribute stays whose name starts with <c>data-</c>. This is only possible
    /// together with <see cref="AllowedAttributes" />.
    /// </summary>
    public bool? KeepsDataAttributes { get; }

    /// <summary>Whether links and forms keep URIs that start with <c>javascript:</c>.</summary>
    public bool? KeepsJavaScriptUris { get; }

    // The standard treats a list with a repeated entry as an error.
    internal bool HasDuplicates
    {
        get
        {
            var elements = AllowedElements ?? [];
            return ContainsDuplicate(elements.ConvertAll(element => element.Name))
                || elements.Any(element => ContainsDuplicate(element.AllowedAttributes) || ContainsDuplicate(element.RemovedAttributes))
                || ContainsDuplicate(RemovedElements)
                || ContainsDuplicate(ReplacedElements)
                || ContainsDuplicate(AllowedAttributes)
                || ContainsDuplicate(RemovedAttributes)
                || ContainsDuplicate(AllowedInstructions)
                || ContainsDuplicate(RemovedInstructions);
        }
    }

    /// <summary>Creates a configuration. Everything that is left out is not specified.</summary>
    /// <param name="allowedElements">The elements to keep.</param>
    /// <param name="removedElements">The elements to remove together with their content.</param>
    /// <param name="replacedElements">The elements to remove while their content stays.</param>
    /// <param name="allowedAttributes">The attributes to keep on every element.</param>
    /// <param name="removedAttributes">The attributes to remove from every element.</param>
    /// <param name="allowedInstructions">
    /// The targets of the processing instructions to keep.
    /// </param>
    /// <param name="removedInstructions">
    /// The targets of the processing instructions to remove.
    /// </param>
    /// <param name="keepsComments">Whether comments stay.</param>
    /// <param name="keepsDataAttributes">
    /// Whether every attribute stays whose name starts with <c>data-</c>.
    /// </param>
    /// <param name="keepsJavaScriptUris">
    /// Whether URIs stay that start with <c>javascript:</c>.
    /// </param>
    public HtmlSanitizerConfiguration(
        ImmutableList<SanitizerElement>? allowedElements = null,
        ImmutableList<ElementName>? removedElements = null,
        ImmutableList<ElementName>? replacedElements = null,
        ImmutableList<AttributeName>? allowedAttributes = null,
        ImmutableList<AttributeName>? removedAttributes = null,
        ImmutableList<string>? allowedInstructions = null,
        ImmutableList<string>? removedInstructions = null,
        bool? keepsComments = null,
        bool? keepsDataAttributes = null,
        bool? keepsJavaScriptUris = null)
    {
        AllowedElements = allowedElements;
        RemovedElements = removedElements;
        ReplacedElements = replacedElements;
        AllowedAttributes = allowedAttributes;
        RemovedAttributes = removedAttributes;
        AllowedInstructions = allowedInstructions;
        RemovedInstructions = removedInstructions;
        KeepsComments = keepsComments;
        KeepsDataAttributes = keepsDataAttributes;
        KeepsJavaScriptUris = keepsJavaScriptUris;
    }

    private static bool ContainsDuplicate<TItem>(ImmutableList<TItem>? items)
    {
        return items is not null && new HashSet<TItem>(items).Count != items.Count;
    }
}
