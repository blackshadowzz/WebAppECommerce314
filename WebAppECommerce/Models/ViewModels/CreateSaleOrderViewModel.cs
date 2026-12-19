using System.ComponentModel.DataAnnotations;

namespace WebAppECommerce.Models.ViewModels
{
    /// <summary>
    /// Lightweight (ProductId, Quantity) pair passed from OrderController to OrderService.
    /// Built server-side from Session CartItemIds on final POST.
    /// </summary>
    public class SaleOrderLineInput
    {
        public int ProductId { get; set; }
        public int Quantity { get; set; }
    }

    /// <summary>
    /// Combined form input and server-rendered display model for Views/Order/Create.cshtml.
    /// Works completely server-side with Session state (zero JavaScript required).
    /// </summary>
    public class CreateSaleOrderViewModel
    {
        // Optional: when null or empty, the order defaults to "General Customer".
        public Guid? CustomerId { get; set; }

        [MaxLength(255)]
        public string? ShippingAddress { get; set; }

        [MaxLength(500)]
        public string? Notes { get; set; }

        [Required]
        public string PaymentMethod { get; set; } = PaymentMethods.Cash;

        // true = process sample payment immediately (Paid); false = create Unpaid order.
        public bool PayNow { get; set; } = true;

        public decimal? CashTendered { get; set; }

        [MaxLength(100)]
        public string? PaymentReference { get; set; }

        // Safe masked card display hint only (e.g., "VISA **** 4242").
        [MaxLength(50)]
        public string? SampleCardLast4 { get; set; }

        public List<SaleOrderLineInput> Lines { get; set; } = new();

        // Session cart & server-side UI filter/preview state
        public List<OrderCardDto> CartItems { get; set; } = new();
        public Customer? SelectedCustomer { get; set; }
        public string? Filter { get; set; }
        public int? CategoryId { get; set; }
        public string? CustomerSearch { get; set; }
        public string SampleCardBrand { get; set; } = "VISA";
        public string SampleCardNumber { get; set; } = "4242 4242 4242 4242";
        public string SampleCardExpiry { get; set; } = "12/28";

        // Computed summary values rendered directly in Razor
        public int CartItemCount => CartItems.Sum(x => x.Quantity);
        public decimal CartTotal => CartItems.Sum(x => x.SubTotal);
        public decimal? CashChange => CashTendered.HasValue ? CashTendered.Value - CartTotal : null;

        // Lookup lists for dropdowns, category filters, and Product ItemCards
        public List<Customer> Customers { get; set; } = new();
        public List<Product> Products { get; set; } = new();
        public List<Category> Categories { get; set; } = new();
    }
}
