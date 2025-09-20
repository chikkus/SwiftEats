using System.Text.Json;

namespace PaymentProcessor.Services;

public class SystemTextJsonEventSerializer : IEventSerializer
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false
    };
    public T? Deserialize<T>(string json) => JsonSerializer.Deserialize<T>(json, Options);
    public string Serialize<T>(T obj) => JsonSerializer.Serialize(obj, Options);
}
