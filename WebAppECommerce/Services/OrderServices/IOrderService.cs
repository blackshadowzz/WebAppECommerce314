using WebAppECommerce.Models;
using WebAppECommerce.Models.ViewModels;

namespace WebAppECommerce.Services.OrderServices
{
    /// <summary>
    /// Business logic contract for managing Sale Orders, stock adjustments, and sample payments.
    /// Registered as a Scoped service in Program.cs.
    /// </summary>
    public interface IOrderService
    {
        /// <summary>Gets a single order with Customer, OrderLines, and Product details loaded.</summary>
        Task<Order?> GetOrderByIdAsync(Guid id);

        /// <summary>Lists orders with optional userId and keyword filter.</summary>
        Task<IEnumerable<Order>> ListOrdersAsync(string? userId = null, string? filter = null);

        /// <summary>Lists orders filtered by search text, order status, payment status, and customer.</summary>
        Task<List<Order>> ListOrdersFilteredAsync(string? search = null, string? status = null, string? paymentStatus = null, Guid? customerId = null);

        /// <summary>Creates a raw Order record (assigns OrderId, OrderNumber, and OrderDate if missing).</summary>
        Task CreateOrderAsync(Order order);

        /// <summary>Updates scalar properties of an existing Order record.</summary>
        Task UpdateOrderAsync(Order order);

        /// <summary>Deletes an Order and restores reserved product stock if it was not cancelled.</summary>
        Task DeleteOrderAsync(Guid id);

        /// <summary>
        /// Creates a complete Sale Order inside a database transaction:
        /// validates customer and stock, computes prices server-side, deducts stock, and records sample payment.
        /// </summary>
        Task<(bool Success, string? Error, Order? Order)> CreateSaleOrderAsync(CreateSaleOrderViewModel model);

        /// <summary>
        /// Changes an order's fulfillment status. Restores stock when moving to Cancelled,
        /// and validates/re-deducts stock when reopening a Cancelled order.
        /// </summary>
        Task<(bool Success, string? Error)> UpdateOrderStatusAsync(Guid orderId, OrderStatus newStatus);

        /// <summary>
        /// Records a full or partial sample payment against a non-cancelled order.
        /// Automatically moves status from Pending to Processing when paid in full.
        /// </summary>
        Task<(bool Success, string? Error)> RecordSamplePaymentAsync(Guid orderId, string paymentMethod, decimal amount, string? reference);

        /// <summary>Simulates a full refund for a Paid or Partial order.</summary>
        Task<(bool Success, string? Error)> RefundOrderPaymentAsync(Guid orderId);
    }
}
