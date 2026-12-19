using Microsoft.EntityFrameworkCore;

namespace WebAppECommerce.Models
{
    /// <summary>
    /// Database entity representing a single product row inside an Order.
    /// Stores UnitPrice and SubTotal snapshots so future product price edits do not alter past invoices.
    /// </summary>
    public class OrderLine
    {
        public Guid Id { get; set; }

        // Foreign key to parent Order (cascade delete).
        public Guid OrderId { get; set; }

        // Foreign key to Product (nullable with SetNull to preserve invoice history if product is deleted).
        public int? ItemId { get; set; }

        public int? Quantity { get; set; }

        [Precision(18, 2)]
        public decimal? UnitPrice { get; set; }

        [Precision(18, 2)]
        public decimal? SubTotal { get; set; }

        public Order? Order { get; set; }
        public Product? Product { get; set; }
    }
}
