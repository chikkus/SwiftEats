using System.Threading.Tasks;
using OrderService.Models;

namespace OrderService.Repositories
{
    public interface IOrderRepository
    {
        Task<Order> GetOrderByIdAsync(long id);
        Task<Order> GetOrderByIdempotencyKeyAsync(string idempotencyKey);
        Task AddOrderAsync(Order order, string idempotencyKey);
    }
}
