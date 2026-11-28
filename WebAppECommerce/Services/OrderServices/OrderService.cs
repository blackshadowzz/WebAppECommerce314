using Microsoft.EntityFrameworkCore;
using WebAppECommerce.Data;
using WebAppECommerce.Models;

namespace WebAppECommerce.Services.OrderServices
{
    public class OrderService(AppDbContext dbContext) : IOrderService
    {
        public async Task CreateOrderAsync(Order order)
        {
            dbContext.Orders.Add(order);
            await dbContext.SaveChangesAsync();
        }

        public async Task DeleteOrderAsync(Guid id)
        {

            var order = dbContext.Orders.Find(id);

            dbContext.Orders.Remove(order);
            await dbContext.SaveChangesAsync();
        }

        public async Task<Order?> GetOrderByIdAsync(Guid id)
        {
            return await dbContext.Orders
                .FirstOrDefaultAsync(o => o.OrderId == id);
        }

        public async Task<IEnumerable<Order>> ListOrdersAsync(string? userId = null, string? filter = null)
        {
            var query = dbContext.Orders.AsQueryable();
            if (!string.IsNullOrEmpty(userId))
            {
                query = query.Where(o => o.UserId == userId);
            }
            if (!string.IsNullOrEmpty(filter))
            {
                query = query.Where(o => o.OrderNumber.ToString()!.Contains(filter));
            }
            return await query.ToListAsync();

        }

        public async Task UpdateOrderAsync(Order order)
        {
            var existingOrder = dbContext.Orders.Find(order.OrderId);
            if (existingOrder == null)
            {
                throw new Exception($"Order with ID {order.OrderId} not found.");
            }
            dbContext.Orders.Update(order);
            await dbContext.SaveChangesAsync();
        }
    }
}
