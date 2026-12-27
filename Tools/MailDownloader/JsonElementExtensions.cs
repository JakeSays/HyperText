using System.Text.Json;

namespace Std.Html.MailDownloader;

internal static class JsonElementExtensions
{
    public static string GetText(this JsonElement element, string name)
    {
        return element.ValueKind == JsonValueKind.Object
            && element.TryGetProperty(name, out var value)
            && value.ValueKind == JsonValueKind.String
                ? value.GetString() ?? ""
                : "";
    }
}
