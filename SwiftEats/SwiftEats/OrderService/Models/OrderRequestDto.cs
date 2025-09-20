using System.Collections.Generic;

namespace OrderService.Models
{
    public class OrderRequestDto
    {
        public string IdempotencyKey { get; set; }
        public long CustomerId { get; set; }
        public List<OrderItemDto> Items { get; set; }
        public string DeliveryAddress { get; set; }
        public string ContactPhone { get; set; }
        public string PaymentMethod { get; set; }
        public string SpecialInstructions { get; set; }
    }

    public class OrderItemDto
    {
        public long ItemId { get; set; }
        public int Quantity { get; set; }
    }
}
