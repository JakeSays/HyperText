namespace HyperText.Dom.Svg;

public sealed partial class SvgRootElement
{
    /// <summary>Finds the first element with an id inside of this image.</summary>
    /// <param name="id">The id. The search is case-sensitive.</param>
    /// <returns>The element, or null if the id does not occur.</returns>
    public Element? FindElementById(string id)
    {
        return id is ""
            ? null
            : FindDescendantById(id);
    }
}
