using System.Threading.Tasks;
using OrderService.Models;

namespace OrderService.Services
{
    public interface IOrderService
    {
        Task<Order> CreateOrderAsync(OrderRequestDto request);
        Task<Order> GetOrderByIdempotencyKeyAsync(string idempotencyKey);
    }
}
