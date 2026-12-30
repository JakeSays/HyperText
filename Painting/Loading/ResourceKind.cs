namespace HyperText.Painting.Loading;

/// <summary>The kinds of files that a document can refer to.</summary>
public enum ResourceKind
{
    /// <summary>A picture of an element or of a style sheet.</summary>
    Image,

    /// <summary>A style sheet of a <c>link</c> element or of an <c>@import</c> rule.</summary>
    StyleSheet,

    /// <summary>A font of an <c>@font-face</c> rule.</summary>
    Font,
}
