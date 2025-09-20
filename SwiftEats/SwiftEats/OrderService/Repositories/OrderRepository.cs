using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OrderService.Data;
using OrderService.Models;

namespace OrderService.Repositories
{
    public class OrderRepository : IOrderRepository
    {
        private readonly OrderDbContext _context;

        public OrderRepository(OrderDbContext context)
        {
            _context = context;
        }

        public async Task<Order> GetOrderByIdAsync(long id)
        {
            return await _context.Orders.Include(o => o.Items).FirstOrDefaultAsync(o => o.Id == id);
        }

        public async Task<Order> GetOrderByIdempotencyKeyAsync(string idempotencyKey)
        {
            // Assuming Outbox.Payload contains idempotencyKey for lookup
            var outbox = await _context.Outbox.FirstOrDefaultAsync(o => o.Payload.Contains(idempotencyKey));
            if (outbox != null)
            {
                return await _context.Orders.Include(o => o.Items).FirstOrDefaultAsync(o => o.Id == outbox.OrderId);
            }
            return null;
        }

        public async Task AddOrderAsync(Order order, string idempotencyKey)
        {
            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                await _context.Orders.AddAsync(order);
                await _context.SaveChangesAsync();

                var outbox = new Outbox
                {
                    OrderId = order.Id,
                    EventType = "OrderCreated",
                    Payload = $"{{\"idempotency_key\":\"{idempotencyKey}\",\"order_id\":{order.Id}}}",
                    Published = false,
                    CreatedAt = order.CreatedAt
                };
                await _context.Outbox.AddAsync(outbox);
                await _context.SaveChangesAsync();

                await transaction.CommitAsync();
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }
    }
}
