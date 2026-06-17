using System.Text.Json;
using System.Text.Json.Serialization;

namespace Battleship;

/// <summary>
/// Canonical JSON serialization settings for the API: camelCase property names
/// and string (camelCase) enum values. Used to configure MVC and shared with
/// tests so client-side deserialization matches the wire contract.
/// </summary>
public static class AppJson
{
    public static void Configure(JsonSerializerOptions options)
    {
        options.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
        options.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase));
    }

    /// <summary>A fresh options instance matching the API contract (for test deserialization).</summary>
    public static JsonSerializerOptions Options()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        Configure(options);
        return options;
    }
}
