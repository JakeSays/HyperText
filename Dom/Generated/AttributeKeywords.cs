// CodeGenerator produced this file from AttributeKeywords.txt. Change that file and run the tool
// again.

namespace HyperText.Dom;

internal static class AttributeKeywords
{
    public static KeywordRules CrossOrigin { get; } = new(
        null,
        "anonymous",
        "anonymous",
        "anonymous", "use-credentials");

    public static KeywordRules ReferrerPolicy { get; } = new(
        null,
        null,
        null,
        "no-referrer", "no-referrer-when-downgrade", "same-origin", "origin", "strict-origin",
        "origin-when-cross-origin", "strict-origin-when-cross-origin", "unsafe-url");

    public static KeywordRules FetchPriority { get; } = new(
        "auto",
        "auto",
        "auto",
        "high", "low", "auto");

    public static KeywordRules ImageDecoding { get; } = new(
        "auto",
        "auto",
        "auto",
        "sync", "async", "auto");

    public static KeywordRules Loading { get; } = new(
        "eager",
        "eager",
        "eager",
        "lazy", "eager");

    public static KeywordRules LinkDestination { get; } = new(
        null,
        null,
        null,
        "audio", "audioworklet", "document", "embed", "fetch", "font", "frame", "iframe", "image", "json", "manifest",
        "object", "paintworklet", "report", "script", "serviceworker", "sharedworker", "style", "text", "track",
        "video", "webidentity", "worker", "xslt");

    public static KeywordRules EnterKeyHint { get; } = new(
        null,
        null,
        null,
        "enter", "done", "go", "next", "previous", "search", "send");

    public static KeywordRules InputMode { get; } = new(
        null,
        null,
        null,
        "none", "text", "tel", "url", "email", "numeric", "decimal", "search");

    public static KeywordRules Popover { get; } = new(
        null,
        "manual",
        "auto",
        "auto", "manual", "hint");

    public static KeywordRules TextDirection { get; } = new(
        null,
        null,
        null,
        "ltr", "rtl", "auto");

    public static KeywordRules TrackKind { get; } = new(
        "subtitles",
        "metadata",
        "metadata",
        "subtitles", "captions", "descriptions", "chapters", "metadata");

    public static KeywordRules MediaPreload { get; } = new(
        "metadata",
        "metadata",
        "auto",
        "none", "metadata", "auto");

    public static KeywordRules CellScope { get; } = new(
        null,
        null,
        null,
        "row", "col", "rowgroup", "colgroup");

    public static KeywordRules FormAutocomplete { get; } = new(
        "on",
        "on",
        "on",
        "on", "off");

    public static KeywordRules FormEncoding { get; } = new(
        "application/x-www-form-urlencoded",
        "application/x-www-form-urlencoded",
        "application/x-www-form-urlencoded",
        "application/x-www-form-urlencoded", "multipart/form-data", "text/plain");

    public static KeywordRules FormMethod { get; } = new(
        "get",
        "get",
        "get",
        "get", "post", "dialog");

    public static KeywordRules SubmitterEncoding { get; } = new(
        null,
        "application/x-www-form-urlencoded",
        "application/x-www-form-urlencoded",
        "application/x-www-form-urlencoded", "multipart/form-data", "text/plain");

    public static KeywordRules SubmitterMethod { get; } = new(
        null,
        "get",
        "get",
        "get", "post", "dialog");

    public static KeywordRules InputColorSpace { get; } = new(
        "limited-srgb",
        "limited-srgb",
        "limited-srgb",
        "limited-srgb", "display-p3");

    public static KeywordRules InputType { get; } = new(
        "text",
        "text",
        "text",
        "hidden", "text", "search", "tel", "url", "email", "password", "date", "month", "week", "time",
        "datetime-local", "number", "range", "color", "checkbox", "radio", "file", "submit", "image", "reset",
        "button");

    public static KeywordRules PopoverTargetAction { get; } = new(
        "toggle",
        "toggle",
        "toggle",
        "toggle", "show", "hide");

    public static KeywordRules ShadowRootMode { get; } = new(
        null,
        null,
        null,
        "open", "closed");

    public static KeywordRules ShadowRootSlotAssignment { get; } = new(
        "named",
        "named",
        "named",
        "named", "manual");
}
