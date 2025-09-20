using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace OrderService.Models
{
    public class OrderItem
    {
        [Column("id")]
        public long Id { get; set; }
        [Column("order_id")]
        public long OrderId { get; set; }
        [Column("item_id")]
        public long ItemId { get; set; }
        [Column("quantity")]
        public int Quantity { get; set; }
        [Column("price")]
        public decimal Price { get; set; }
        [JsonIgnore]
        public Order Order { get; set; }
    }
}
