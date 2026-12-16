using System.Text.Json;
using System.Text.Json.Serialization;

namespace Infrastructure.Messaging;

public sealed class GcsObjectFinalizeNotification
{
    [JsonPropertyName("bucket")]
    public string? Bucket { get; init; }

    [JsonPropertyName("name")]
    public string? Name { get; init; }

    public static bool TryParse(string json, out GcsObjectFinalizeNotification? notification)
    {
        notification = null;
        if (string.IsNullOrWhiteSpace(json))
        {
            return false;
        }

        try
        {
            notification = JsonSerializer.Deserialize<GcsObjectFinalizeNotification>(json);
            return notification is not null
                && !string.IsNullOrWhiteSpace(notification.Bucket)
                && !string.IsNullOrWhiteSpace(notification.Name);
        }
        catch (JsonException)
        {
            return false;
        }
    }
}
