using System.Text.Json;
using System.Text.Json.Serialization;

namespace AzurLaneModManager.Core;

/// <summary>
/// The JSON conventions the Api and its clients share: the web defaults (camelCase names) with enums as text.
/// </summary>
public static class ApiJson
{
    public static JsonSerializerOptions CreateOptions()
    {
        JsonSerializerOptions options = new(JsonSerializerDefaults.Web);
        Configure(options);

        return options;
    }

    /// <summary>
    /// Add what the web defaults do not cover to options that already have them (the Api's own JSON options).
    /// </summary>
    public static void Configure(JsonSerializerOptions options)
    {
        options.Converters.Add(new JsonStringEnumConverter());
    }
}
