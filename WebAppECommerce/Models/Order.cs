using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace WebAppECommerce.Models
{
    /// <summary>
    /// Database entity representing a customer Sale Order header, including
    /// fulfillment status, shipping address, sample payment metadata, and line items.
    /// </summary>
    public class Order
    {
        public Guid OrderId { get; set; }

        // Sequential human-friendly order number (1001, 1002, ...).
        public int? OrderNumber { get; set; }

        // Legacy string user identifier kept in sync with CustomerId.
        public string? UserId { get; set; }

        // Total quantity of units across all OrderLines.
        public int? TotalItem { get; set; }

        // Authoritative order total computed server-side from product prices.
        [Precision(18, 2)]
        public decimal? TotalAmount { get; set; }

        // Order lifecycle stage (matches OrderStatus enum values).
        [MaxLength(50)]
        public string? Status { get; set; } = OrderStatus.Pending.ToString();

        [MaxLength(255)]
        public string? ShippingAddress { get; set; }

        public DateTime? OrderDate { get; set; } = DateTime.Now;

        // Optional foreign key to Customer (nullable so deleting a customer preserves the order).
        public Guid? CustomerId { get; set; }
        public Customer? Customer { get; set; }

        // Sample payment details
        [MaxLength(50)]
        public string? PaymentMethod { get; set; }

        [MaxLength(50)]
        public string? PaymentStatus { get; set; } = Models.PaymentStatus.Unpaid.ToString();

        [MaxLength(100)]
        public string? PaymentReference { get; set; }

        [Precision(18, 2)]
        public decimal? PaidAmount { get; set; }

        public DateTime? PaidAt { get; set; }

        [MaxLength(500)]
        public string? Notes { get; set; }

        // Child line items belonging to this order.
        public List<OrderLine> OrderLines { get; set; } = new List<OrderLine>();
    }
}
