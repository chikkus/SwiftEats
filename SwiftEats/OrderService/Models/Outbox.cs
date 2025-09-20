using System;
using System.ComponentModel.DataAnnotations.Schema;

namespace OrderService.Models
{
    public class Outbox
    {
        [Column("id")]
        public long Id { get; set; }
        [Column("order_id")]
        public long OrderId { get; set; }
        [Column("event_type")]
        public string EventType { get; set; }
        [Column("payload")]
        public string Payload { get; set; }
        [Column("published")]
        public bool Published { get; set; }
        [Column("created_at")]
        public DateTime CreatedAt { get; set; }
        [Column("published_at")]
        public DateTime? PublishedAt { get; set; }
    }
}
