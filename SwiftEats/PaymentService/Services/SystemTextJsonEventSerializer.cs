using System.Text.Json;

namespace PaymentService.Services;

public class SystemTextJsonEventSerializer : IEventSerializer
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false
    };

    public string Serialize<T>(T evt) => JsonSerializer.Serialize(evt, Options);
    public T? Deserialize<T>(string json) => JsonSerializer.Deserialize<T>(json, Options);
}
