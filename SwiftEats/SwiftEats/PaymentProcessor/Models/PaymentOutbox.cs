using System.ComponentModel.DataAnnotations.Schema;

namespace PaymentProcessor.Models;

[Table("PaymentOutbox")]
public class PaymentOutbox
{
    [Column("id")] public long Id { get; set; }
    [Column("payment_id")] public long PaymentId { get; set; }
    [Column("order_id")] public long OrderId { get; set; }
    [Column("event_type")] public string EventType { get; set; } = string.Empty;
    [Column("payload")] public string Payload { get; set; } = string.Empty;
    [Column("published")] public bool Published { get; set; }
    [Column("created_at")] public DateTime CreatedAt { get; set; }
    [Column("published_at")] public DateTime? PublishedAt { get; set; }
}
