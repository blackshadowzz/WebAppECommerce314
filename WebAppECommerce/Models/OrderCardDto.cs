namespace WebAppECommerce.Models
{
    /// <summary>
    /// DTO representing one product line inside the Session-backed shopping cart (ItemCard).
    /// Computed dynamically from the list of ProductIds stored in HttpContext.Session.
    /// </summary>
    public class OrderCardDto
    {
        /// <summary>Product details loaded from the database.</summary>
        public required Product Product { get; set; }

        /// <summary>Number of times this ProductId appears in the Session cart.</summary>
        public int Quantity { get; set; } = 0;

        /// <summary>Line subtotal: (Product.Price ?? 0m) * Quantity.</summary>
        public decimal SubTotal { get; set; } = 0m;
    }
}
