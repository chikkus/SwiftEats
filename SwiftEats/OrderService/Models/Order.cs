using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;

namespace OrderService.Models
{
    public class Order
    {
        [Column("id")]
        public long Id { get; set; }
        [Column("customer_id")]
        public long CustomerId { get; set; }
        [Column("status")]
        public string Status { get; set; }
        [Column("total_amount")]
        public decimal TotalAmount { get; set; }
        [Column("created_at")]
        public DateTime CreatedAt { get; set; }
        [Column("updated_at")]
        public DateTime? UpdatedAt { get; set; }
        public ICollection<OrderItem> Items { get; set; }
    }
}
