namespace WebAppECommerce.Models.ViewModels
{
    /// <summary>
    /// ViewModel for Views/Order/Index.cshtml containing filtered orders,
    /// active filter state, customer dropdown options, and summary KPI counters.
    /// </summary>
    public class OrderIndexViewModel
    {
        public List<Order> Orders { get; set; } = new();
        public List<Customer> Customers { get; set; } = new();

        public string? Search { get; set; }
        public string? Status { get; set; }
        public string? PaymentStatus { get; set; }
        public Guid? CustomerId { get; set; }

        public int TotalOrders { get; set; }
        public decimal TotalRevenue { get; set; }
        public int PaidCount { get; set; }
        public int UnpaidCount { get; set; }
    }
}
