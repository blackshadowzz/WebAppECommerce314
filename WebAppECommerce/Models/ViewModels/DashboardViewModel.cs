namespace WebAppECommerce.Models.ViewModels
{
    /// <summary>
    /// Represents one payment method's share of non-cancelled revenue on the Dashboard.
    /// </summary>
    public class PaymentBreakdownItem
    {
        public string Method { get; set; } = string.Empty;
        public int Count { get; set; }
        public decimal Amount { get; set; }
        public decimal Percentage { get; set; }
    }

    /// <summary>
    /// ViewModel passed from HomeController.Index to the main Dashboard view.
    /// </summary>
    public class DashboardViewModel
    {
        public decimal TotalRevenue { get; set; }
        public decimal PaidRevenue { get; set; }
        public int TotalOrders { get; set; }
        public int PendingOrders { get; set; }
        public int PaidOrders { get; set; }
        public int TotalCustomers { get; set; }
        public int ActiveCustomers { get; set; }
        public int TotalProducts { get; set; }
        public int LowStockCount { get; set; }
        public int TotalCategories { get; set; }

        public List<Order> RecentOrders { get; set; } = new();
        public List<Product> LowStockProducts { get; set; } = new();
        public List<Category> Categories { get; set; } = new();
        public List<PaymentBreakdownItem> PaymentBreakdown { get; set; } = new();
    }
}
