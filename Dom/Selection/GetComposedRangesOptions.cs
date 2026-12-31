using System.Collections.Immutable;

namespace HyperText.Dom.Selection;

/// <summary>
/// Which shadow trees the caller of <see cref="DomSelection.GetComposedRanges" /> knows.
/// </summary>
public sealed class GetComposedRangesOptions
{
    /// <summary>
    /// The known shadow roots. An end of the selection in another shadow tree is reported as a
    /// place next to its host.
    /// </summary>
    public ImmutableArray<ShadowRoot> ShadowRoots { get; set; } = [];

    /// <summary>Creates options with the default values.</summary>
    public GetComposedRangesOptions()
    {
    }
}
