using System;
using System.ComponentModel.DataAnnotations.Schema;

namespace OrderPublisher.Models
{
    [Table("outbox")]
    public class OutboxRecord
    {
        [Column("id")] public long Id { get; set; }
        [Column("order_id")] public long OrderId { get; set; }
        [Column("event_type")] public string EventType { get; set; } = string.Empty;
        [Column("payload")] public string Payload { get; set; } = string.Empty;
        [Column("published")] public bool Published { get; set; }
        [Column("created_at")] public DateTime CreatedAt { get; set; }
        [Column("published_at")] public DateTime? PublishedAt { get; set; }
    }
}
