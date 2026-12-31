// CodeGenerator produced this file from SupportedTokens.txt. Change that file and run the tool
// again.

using System.Collections.Immutable;

namespace HyperText.Dom;

internal static class SupportedTokens
{
    public static ImmutableArray<string> LinkRelations { get; } =
    [
        "alternate", "dns-prefetch", "expect", "icon", "manifest", "modulepreload", "next", "pingback", "preconnect",
        "prefetch", "preload", "search", "stylesheet",
    ];

    public static ImmutableArray<string> HyperlinkRelations { get; } =
    [
        "noopener", "noreferrer", "opener",
    ];

    public static ImmutableArray<string> Blocking { get; } =
    [
        "render",
    ];

    public static ImmutableArray<string> Sandbox { get; } =
    [
        "allow-downloads", "allow-forms", "allow-modals", "allow-orientation-lock", "allow-pointer-lock",
        "allow-popups", "allow-popups-to-escape-sandbox", "allow-presentation", "allow-same-origin", "allow-scripts",
        "allow-top-navigation", "allow-top-navigation-by-user-activation", "allow-top-navigation-to-custom-protocols",
    ];
}
