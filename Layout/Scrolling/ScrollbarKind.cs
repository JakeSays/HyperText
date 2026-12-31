namespace HyperText.Layout.Scrolling;

/// <summary>
/// How the scroll bars of boxes in a document look, for example with <c>overflow: auto</c>.
/// </summary>
public enum ScrollbarKind : byte
{
    /// <summary>They are invisible and do not need any room, as on paper.</summary>
    Hidden,

    /// <summary>They are beside the content, which has less room because of them.</summary>
    Standard,

    /// <summary>They are on top of the content.</summary>
    Overlay,
}
