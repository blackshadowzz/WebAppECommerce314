using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebAppECommerce.Data;
using WebAppECommerce.Models;
using WebAppECommerce.Models.ViewModels;

namespace WebAppECommerce.Controllers
{
    /// <summary>
    /// Serves the main admin dashboard overview, privacy page, and global error page.
    /// </summary>
    public class HomeController(AppDbContext dbContext) : Controller
    {
        /// <summary>
        /// Loads read-only (AsNoTracking) aggregates for the dashboard KPI cards,
        /// recent sale orders table, sample payment method breakdown, low-stock watchlist, and categories list.
        /// </summary>
        public async Task<IActionResult> Index()
        {
            // Fetch all entities with AsNoTracking() for better read-only query performance.
            var orders = await dbContext.Orders
                .AsNoTracking()
                .Include(o => o.Customer)
                .Include(o => o.OrderLines)
                .OrderByDescending(o => o.OrderDate)
                .ThenByDescending(o => o.OrderNumber)
                .ToListAsync();

            var products = await dbContext.Products
                .AsNoTracking()
                .Include(p => p.Category)
                .ToListAsync();

            var categories = await dbContext.Categories
                .AsNoTracking()
                .OrderBy(c => c.CategoryName)
                .ToListAsync();

            var customers = await dbContext.Customers
                .AsNoTracking()
                .ToListAsync();

            // Exclude cancelled orders when calculating total revenue and payment method share.
            var nonCancelledOrders = orders
                .Where(o => !string.Equals(o.Status, OrderStatus.Cancelled.ToString(), StringComparison.OrdinalIgnoreCase))
                .ToList();

            decimal totalRevenue = nonCancelledOrders.Sum(o => o.TotalAmount ?? 0m);
            decimal paidRevenue = nonCancelledOrders
                .Where(o => string.Equals(o.PaymentStatus, PaymentStatus.Paid.ToString(), StringComparison.OrdinalIgnoreCase))
                .Sum(o => o.PaidAmount ?? o.TotalAmount ?? 0m);

            // Compute order count, revenue amount, and percentage share per payment method.
            var paymentBreakdown = PaymentMethods.All.Select(method =>
            {
                var matching = nonCancelledOrders
                    .Where(o => string.Equals(o.PaymentMethod, method, StringComparison.OrdinalIgnoreCase))
                    .ToList();
                decimal amount = matching.Sum(o => o.TotalAmount ?? 0m);
                decimal pct = totalRevenue > 0 ? Math.Round((amount / totalRevenue) * 100m, 1) : 0m;
                return new PaymentBreakdownItem
                {
                    Method = method,
                    Count = matching.Count,
                    Amount = amount,
                    Percentage = pct
                };
            }).ToList();

            var vm = new DashboardViewModel
            {
                TotalRevenue = totalRevenue,
                PaidRevenue = paidRevenue,
                TotalOrders = orders.Count,
                PendingOrders = orders.Count(o =>
                    string.Equals(o.Status, OrderStatus.Pending.ToString(), StringComparison.OrdinalIgnoreCase)),
                PaidOrders = orders.Count(o =>
                    string.Equals(o.PaymentStatus, PaymentStatus.Paid.ToString(), StringComparison.OrdinalIgnoreCase)),
                TotalCustomers = customers.Count,
                ActiveCustomers = customers.Count(c => c.IsActive),
                TotalProducts = products.Count,
                // Low-stock threshold is 5 or fewer units for active products.
                LowStockCount = products.Count(p => p.IsActive && p.StockQty <= 5),
                TotalCategories = categories.Count,
                RecentOrders = orders.Take(6).ToList(),
                LowStockProducts = products
                    .Where(p => p.IsActive && p.StockQty <= 5)
                    .OrderBy(p => p.StockQty)
                    .Take(5)
                    .ToList(),
                Categories = categories,
                PaymentBreakdown = paymentBreakdown
            };

            return View(vm);
        }

        /// <summary>
        /// Displays the privacy policy page.
        /// </summary>
        public IActionResult Privacy()
        {
            return View();
        }

        /// <summary>
        /// Displays the standard error page without response caching.
        /// </summary>
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
