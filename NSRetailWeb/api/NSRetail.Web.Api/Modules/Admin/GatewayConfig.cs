using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using NSRetail.Web.Api.Core;

namespace NSRetail.Web.Api.Modules.Admin;

/// <summary>Reads and writes the settings of a payment gateway, which the counters read as JSON.</summary>
public static class GatewayConfig
{
    private static readonly JsonSerializerOptions Plain = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    /// <summary>The names of the first and second setting of each gateway type.</summary>
    private static (string First, string? Second) Names(string type) => type.ToLowerInvariant() switch
    {
        "pinelabs" => ("ClientID", "StoreID"),
        "bharathpe" => ("UserName", "Password"),
        "mobikwik" => ("smid", null),
        _ => throw new UserException("Select a supported payment gateway or clear the selection.")
    };

    public static bool HasPassword(string type) => type.Equals("BharathPe", StringComparison.OrdinalIgnoreCase);

    public static GatewaySettings Read(string? type, string? json)
    {
        if (type is null) return new GatewaySettings(null, null, false);
        var (first, second) = Names(type);
        var stored = Parse(json);
        string? secondValue = second is null ? null : Value(stored, second);
        return HasPassword(type) ? new GatewaySettings(Value(stored, first), null, !string.IsNullOrEmpty(secondValue))
            : new GatewaySettings(Value(stored, first), secondValue, false);
    }

    public static string? Password(string? json) => Value(Parse(json), "Password") is { Length: > 0 } password ? password : null;

    /// <param name="json">The stored settings of the same gateway. Other values in it are kept.</param>
    public static string Write(string type, string? json, string? first, string? second)
    {
        var (firstName, secondName) = Names(type);
        var settings = Parse(json);
        first = first?.Trim() ?? "";
        if (secondName is null && first.Length == 0) settings.Remove(firstName); // Optional for Mobikwik.
        else settings[firstName] = first;
        if (secondName is not null) settings[secondName] = HasPassword(type) ? second ?? "" : second?.Trim() ?? "";
        return settings.ToJsonString(Plain);
    }

    private static JsonObject Parse(string? json) => string.IsNullOrWhiteSpace(json) ? [] : JsonNode.Parse(json) as JsonObject ?? [];
    private static string? Value(JsonObject settings, string name) => settings[name]?.ToString();
}
