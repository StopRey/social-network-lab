using System.Text.Json;
using System.Text.Json.Serialization;

namespace SocialNetwork.Infrastructure;

/// <summary>
/// Stores objects in the session as JSON (the session itself keeps only strings and bytes).
/// </summary>
public static class SessionExtensions
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        ReferenceHandler = ReferenceHandler.IgnoreCycles
    };

    public static void SetObject<T>(this ISession session, string key, T value)
    {
        session.SetString(key, JsonSerializer.Serialize(value, JsonOptions));
    }

    public static T? GetObject<T>(this ISession session, string key)
    {
        var json = session.GetString(key);
        return json == null ? default : JsonSerializer.Deserialize<T>(json, JsonOptions);
    }
}
