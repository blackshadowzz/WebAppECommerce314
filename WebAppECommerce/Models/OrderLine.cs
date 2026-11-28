namespace WebAppECommerce.Models
{
    public class OrderLine
    {
        public Guid Id { get; set; }
        // Foreign key to Order
        public Guid OrderId { get; set; }
        public int? ItemId { get; set; }
        public int? Quantity { get; set; }
        public decimal? UnitPrice { get; set; }
        public decimal? SubTotal { get; set; }
        public Order? Order { get; set; }

    }
}
