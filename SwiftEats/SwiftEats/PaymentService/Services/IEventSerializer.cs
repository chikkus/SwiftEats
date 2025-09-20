namespace PaymentService.Services;

public interface IEventSerializer
{
    string Serialize<T>(T evt);
    T? Deserialize<T>(string json);
}
