using System;
using System.Linq;
using System.Threading.Tasks;
using OrderService.Models;
using OrderService.Repositories;

namespace OrderService.Services
{
    public class OrderService : IOrderService
    {
        private readonly IOrderRepository _orderRepository;

        public OrderService(IOrderRepository orderRepository)
        {
            _orderRepository = orderRepository;
        }

        public async Task<Order> CreateOrderAsync(OrderRequestDto request)
        {
            var existingOrder = await _orderRepository.GetOrderByIdempotencyKeyAsync(request.IdempotencyKey);
            if (existingOrder != null)
                return existingOrder;

            var order = new Order
            {
                CustomerId = request.CustomerId,
                Status = "PENDING",
                TotalAmount = request.Items.Sum(i => i.Quantity * i.ItemId), // Replace with actual price lookup
                CreatedAt = DateTime.UtcNow,
                Items = request.Items.Select(i => new OrderItem
                {
                    ItemId=i.ItemId,
                    Quantity = i.Quantity,
                    Price = 0 // Replace with actual price lookup
                }).ToList()
            };

            await _orderRepository.AddOrderAsync(order, request.IdempotencyKey);
            return order;
        }

        public async Task<Order> GetOrderByIdempotencyKeyAsync(string idempotencyKey)
        {
            return await _orderRepository.GetOrderByIdempotencyKeyAsync(idempotencyKey);
        }
    }
}
