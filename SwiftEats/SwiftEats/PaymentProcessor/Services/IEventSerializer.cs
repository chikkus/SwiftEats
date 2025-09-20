namespace PaymentProcessor.Services;

public interface IEventSerializer
{
    T? Deserialize<T>(string json);
    string Serialize<T>(T obj);
}
