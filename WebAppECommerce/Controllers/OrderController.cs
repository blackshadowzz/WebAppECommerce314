using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebAppECommerce.Data;
using WebAppECommerce.Models;
using WebAppECommerce.Models.ViewModels;
using WebAppECommerce.Services.CustomerServices;
using WebAppECommerce.Services.OrderServices;

namespace WebAppECommerce.Controllers
{
    /// <summary>
    /// Handles all Sale Order workflows without requiring JavaScript:
    /// listing/filtering orders, managing the Session-based shopping cart (OrderCardDto ItemCards),
    /// selecting/creating customers, choosing sample payment options, creating orders,
    /// viewing printable receipts, updating status, recording payments, and issuing refunds.
    /// </summary>
    public class OrderController(
        IOrderService orderService,
        ICustomerService customerService,
        AppDbContext dbContext) : Controller
    {
        // Session key holding a JSON-serialized List<int> of ProductIds (duplicates represent quantity).
        private const string CartSessionKey = "CartItemIds";

        // Session key holding temporary checkout selections (customer, payment method, cash tendered, etc.)
        // so server-side redirects (AddToCart, SelectPayment, etc.) never lose user choices.
        private const string DraftSessionKey = "SaleOrderDraft";

        /// <summary>
        /// Displays the Sale Orders list with optional search, order status, payment status,
        /// and customer filters, plus summary KPI totals for the filtered results.
        /// </summary>
        public async Task<IActionResult> Index(
            string? search = null,
            string? status = null,
            string? paymentStatus = null,
            Guid? customerId = null)
        {
            var orders = await orderService.ListOrdersFilteredAsync(search, status, paymentStatus, customerId);
            var customers = await dbContext.Customers
                .AsNoTracking()
                .OrderBy(c => c.CustomerName)
                .ToListAsync();

            var vm = new OrderIndexViewModel
            {
                Orders = orders,
                Customers = customers,
                Search = search,
                Status = status,
                PaymentStatus = paymentStatus,
                CustomerId = customerId,
                TotalOrders = orders.Count,
                // Exclude cancelled orders from total sales revenue.
                TotalRevenue = orders
                    .Where(o => !string.Equals(o.Status, OrderStatus.Cancelled.ToString(), StringComparison.OrdinalIgnoreCase))
                    .Sum(o => o.TotalAmount ?? 0m),
                PaidCount = orders.Count(o =>
                    string.Equals(o.PaymentStatus, Models.PaymentStatus.Paid.ToString(), StringComparison.OrdinalIgnoreCase)),
                UnpaidCount = orders.Count(o =>
                    string.Equals(o.PaymentStatus, Models.PaymentStatus.Unpaid.ToString(), StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(o.PaymentStatus, Models.PaymentStatus.Partial.ToString(), StringComparison.OrdinalIgnoreCase))
            };

            return View(vm);
        }

        /// <summary>
        /// Renders the Sale Order builder page with Customer Selection, Product ItemCards,
        /// Session Cart (OrderCardDto list), and Sample Payment panels.
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> Create(
            string? filter = null,
            int? categoryId = null,
            string? customerSearch = null,
            Guid? customerId = null)
        {
            var draft = GetDraft();

            // Allow pre-selecting a customer via query string (e.g., /Order/Create?customerId=...).
            if (customerId.HasValue && customerId.Value != Guid.Empty && draft.CustomerId != customerId.Value)
            {
                var customer = await dbContext.Customers
                    .AsNoTracking()
                    .FirstOrDefaultAsync(c => c.CustomerId == customerId.Value);

                if (customer is not null)
                {
                    draft.CustomerId = customer.CustomerId;
                    draft.ShippingAddress = customer.Address;
                    SaveDraft(draft);
                }
            }

            var vm = await BuildCreateViewModelAsync(draft, filter, categoryId, customerSearch);

            // Also expose via ViewBag for compatibility with lightweight Razor views.
            ViewBag.Filter = vm.Filter;
            ViewBag.Sales = vm.Products;
            ViewBag.Cart = vm.CartItems;

            return View(vm);
        }

        /// <summary>
        /// Adds one unit of a product to the Session cart after verifying stock availability.
        /// Preserves current search/category/customer filters after redirecting back to Create.
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddToCart(
            int itemId,
            string? filter = null,
            int? categoryId = null,
            string? customerSearch = null)
        {
            var product = await dbContext.Products
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.ProductId == itemId && p.IsActive);

            if (product is null)
            {
                TempData["Error"] = "Selected product could not be found.";
                return RedirectToCreate(filter, categoryId, customerSearch);
            }

            var cartItemIds = GetCartItemIds();
            int currentQty = cartItemIds.Count(id => id == itemId);

            // Guard against adding out-of-stock products or exceeding available stock.
            if (product.StockQty <= 0)
            {
                TempData["Error"] = $"\"{product.ProductName}\" is out of stock.";
                return RedirectToCreate(filter, categoryId, customerSearch);
            }

            if (currentQty >= product.StockQty)
            {
                TempData["Error"] = $"Maximum available stock ({product.StockQty}) reached for \"{product.ProductName}\".";
                return RedirectToCreate(filter, categoryId, customerSearch);
            }

            // Append the ProductId once to increment quantity by 1 in Session, then redirect (PRG pattern).
            cartItemIds.Add(itemId);
            SaveCartItemIds(cartItemIds);

            return RedirectToCreate(filter, categoryId, customerSearch);
        }

        /// <summary>
        /// Removes one unit (single occurrence of itemId) from the Session cart.
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult RemoveFromCart(
            int itemId,
            string? filter = null,
            int? categoryId = null,
            string? customerSearch = null)
        {
            var cartItemIds = GetCartItemIds();
            cartItemIds.Remove(itemId); // Removes only the first matching occurrence.
            SaveCartItemIds(cartItemIds);

            return RedirectToCreate(filter, categoryId, customerSearch);
        }

        /// <summary>
        /// Removes all units of a specific product line from the Session cart.
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult RemoveLineFromCart(
            int itemId,
            string? filter = null,
            int? categoryId = null,
            string? customerSearch = null)
        {
            var cartItemIds = GetCartItemIds();
            cartItemIds.RemoveAll(id => id == itemId);
            SaveCartItemIds(cartItemIds);

            return RedirectToCreate(filter, categoryId, customerSearch);
        }

        /// <summary>
        /// Clears the entire Session cart without resetting the selected customer or payment options.
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ClearCart(
            string? filter = null,
            int? categoryId = null,
            string? customerSearch = null)
        {
            HttpContext.Session.Remove(CartSessionKey);
            return RedirectToCreate(filter, categoryId, customerSearch);
        }

        /// <summary>
        /// Saves the selected customer into the Session draft and auto-fills ShippingAddress.
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SelectCustomer(
            Guid? customerId,
            string? filter = null,
            int? categoryId = null,
            string? customerSearch = null)
        {
            var draft = GetDraft();

            if (!customerId.HasValue || customerId.Value == Guid.Empty)
            {
                draft.CustomerId = null;
                draft.ShippingAddress = null;
                SaveDraft(draft);
                return RedirectToCreate(filter, categoryId, customerSearch);
            }

            var customer = await dbContext.Customers
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.CustomerId == customerId.Value);

            if (customer is null)
            {
                TempData["Error"] = "Selected customer could not be found.";
                return RedirectToCreate(filter, categoryId, customerSearch);
            }

            draft.CustomerId = customer.CustomerId;
            draft.ShippingAddress = customer.Address;
            SaveDraft(draft);

            return RedirectToCreate(filter, categoryId, customerSearch);
        }

        /// <summary>
        /// Pure server-side form endpoint to create a new Customer inline from Order/Create
        /// and immediately select them in the Session draft while preserving the cart.
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> QuickCreateCustomer(
            QuickCustomerInput input,
            string? filter = null,
            int? categoryId = null,
            string? customerSearch = null)
        {
            if (!ModelState.IsValid)
            {
                TempData["Error"] = ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage)
                    .FirstOrDefault() ?? "Please provide valid customer details.";
                return RedirectToCreate(filter, categoryId, customerSearch);
            }

            // Ensure email uniqueness before attempting insert (matches unique DB index).
            if (await customerService.EmailExistsAsync(input.Email))
            {
                TempData["Error"] = "A customer with this email address already exists.";
                return RedirectToCreate(filter, categoryId, customerSearch);
            }

            // Generate a random placeholder password (CustomerService hashes it with PBKDF2).
            var customer = new Customer
            {
                CustomerName = input.CustomerName.Trim(),
                Email = input.Email.Trim(),
                Phone = string.IsNullOrWhiteSpace(input.Phone) ? null : input.Phone.Trim(),
                Address = string.IsNullOrWhiteSpace(input.Address) ? null : input.Address.Trim(),
                Password = Convert.ToHexString(RandomNumberGenerator.GetBytes(12)),
                IsActive = true
            };

            var created = await customerService.CreateAsync(customer);

            // Auto-select the newly created customer in the current Session draft.
            var draft = GetDraft();
            draft.CustomerId = created.CustomerId;
            draft.ShippingAddress = created.Address;
            SaveDraft(draft);

            TempData["Success"] = $"Customer \"{created.CustomerName}\" created and selected.";
            return RedirectToCreate(filter, categoryId, customerSearch);
        }

        /// <summary>
        /// Updates the selected sample payment method and/or Pay Now vs. Pay Later flag in Session.
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult SelectPayment(
            string? paymentMethod = null,
            bool? payNow = null,
            string? filter = null,
            int? categoryId = null,
            string? customerSearch = null)
        {
            var draft = GetDraft();

            if (!string.IsNullOrWhiteSpace(paymentMethod) && PaymentMethods.All.Contains(paymentMethod))
            {
                draft.PaymentMethod = paymentMethod;
            }

            if (payNow.HasValue)
            {
                draft.PayNow = payNow.Value;
            }

            SaveDraft(draft);
            return RedirectToCreate(filter, categoryId, customerSearch);
        }

        /// <summary>
        /// Applies server-side sample payment shortcuts (Cash presets, test Credit Card presets,
        /// or generating a sample payment reference number) and stores them in the Session draft.
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ApplyPaymentPreset(
            string presetType,
            string? presetValue = null,
            string? filter = null,
            int? categoryId = null,
            string? customerSearch = null)
        {
            var draft = GetDraft();

            switch (presetType?.ToLowerInvariant())
            {
                case "cash":
                    if (string.Equals(presetValue, "exact", StringComparison.OrdinalIgnoreCase))
                    {
                        draft.CashTendered = GetCartItems().Sum(x => x.SubTotal);
                    }
                    else if (decimal.TryParse(presetValue, out var cashAmount) && cashAmount >= 0)
                    {
                        draft.CashTendered = cashAmount;
                    }
                    break;

                case "card":
                    // Only well-known test card numbers are used for simulation.
                    switch (presetValue?.ToLowerInvariant())
                    {
                        case "mc":
                            draft.SampleCardBrand = "MASTERCARD";
                            draft.SampleCardNumber = "5555 5555 5555 4444";
                            draft.SampleCardExpiry = "08/29";
                            break;
                        case "aba":
                            draft.SampleCardBrand = "ABA VIRTUAL";
                            draft.SampleCardNumber = "4111 1111 1111 8888";
                            draft.SampleCardExpiry = "05/28";
                            break;
                        default:
                            draft.SampleCardBrand = "VISA";
                            draft.SampleCardNumber = "4242 4242 4242 4242";
                            draft.SampleCardExpiry = "12/28";
                            break;
                    }
                    break;

                case "ref":
                    var prefix = draft.PaymentMethod switch
                    {
                        PaymentMethods.Cash => "CASH",
                        PaymentMethods.CreditCard => "CARD",
                        PaymentMethods.QrPay => "KHQR",
                        PaymentMethods.BankTransfer => "BANK",
                        _ => "PAY"
                    };
                    draft.PaymentReference = $"{prefix}-{DateTime.Now:yyyyMMdd}-{Random.Shared.Next(1000, 9999)}";
                    break;
            }

            SaveDraft(draft);
            return RedirectToCreate(filter, categoryId, customerSearch);
        }

        /// <summary>
        /// Submits the final Sale Order. Order lines are built authoritatively from Session CartItemIds,
        /// persisted transactionally via IOrderService, and Session keys are cleared on success.
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CreateSaleOrderViewModel model)
        {
            var draft = GetDraft();

            // Persist user-edited checkout fields in Session so validation errors do not wipe user input.
            if (model.CustomerId.HasValue && model.CustomerId.Value != Guid.Empty)
            {
                draft.CustomerId = model.CustomerId.Value;
            }

            if (!string.IsNullOrWhiteSpace(model.PaymentMethod) && PaymentMethods.All.Contains(model.PaymentMethod))
            {
                draft.PaymentMethod = model.PaymentMethod;
            }

            draft.PayNow = model.PayNow;
            draft.ShippingAddress = model.ShippingAddress;
            draft.CashTendered = model.CashTendered;
            draft.PaymentReference = model.PaymentReference;
            draft.Notes = model.Notes;
            SaveDraft(draft);

            // Convert flat Session CartItemIds list into grouped (ProductId, Quantity) order lines.
            var cartItemIds = GetCartItemIds();
            model.Lines = cartItemIds
                .GroupBy(id => id)
                .Select(g => new SaleOrderLineInput { ProductId = g.Key, Quantity = g.Count() })
                .ToList();

            model.CustomerId ??= draft.CustomerId;
            model.PaymentMethod = draft.PaymentMethod;
            model.PayNow = draft.PayNow;

            // Store only the masked brand + last 4 digits (never persist full card numbers).
            if (model.PaymentMethod == PaymentMethods.CreditCard && string.IsNullOrWhiteSpace(model.SampleCardLast4))
            {
                var digits = new string(draft.SampleCardNumber.Where(char.IsDigit).ToArray());
                var last4 = digits.Length >= 4 ? digits[^4..] : "4242";
                model.SampleCardLast4 = $"{draft.SampleCardBrand} **** {last4}";
            }

            if (model.Lines.Count == 0)
            {
                ModelState.AddModelError(string.Empty, "Please add at least one product to the cart before completing the sale order.");
            }

            if (!ModelState.IsValid)
            {
                var vm = await BuildCreateViewModelAsync(draft, model.Filter, model.CategoryId, model.CustomerSearch);
                ViewBag.Filter = vm.Filter;
                ViewBag.Sales = vm.Products;
                ViewBag.Cart = vm.CartItems;
                return View(vm);
            }

            var (success, error, order) = await orderService.CreateSaleOrderAsync(model);
            if (!success || order is null)
            {
                ModelState.AddModelError(string.Empty, error ?? "Unable to create sale order.");
                var vm = await BuildCreateViewModelAsync(draft, model.Filter, model.CategoryId, model.CustomerSearch);
                ViewBag.Filter = vm.Filter;
                ViewBag.Sales = vm.Products;
                ViewBag.Cart = vm.CartItems;
                return View(vm);
            }

            // Clear Session cart and draft once the order is safely committed to SQL Server.
            HttpContext.Session.Remove(CartSessionKey);
            HttpContext.Session.Remove(DraftSessionKey);

            TempData["Success"] = model.PayNow
                ? $"Sale Order #{order.OrderNumber} completed and paid ({order.TotalAmount:C}) via {order.PaymentMethod}."
                : $"Sale Order #{order.OrderNumber} created as Unpaid ({order.TotalAmount:C}).";

            return RedirectToAction(nameof(Details), new { id = order.OrderId });
        }

        /// <summary>
        /// Displays the printable receipt / invoice view for a single Sale Order.
        /// </summary>
        public async Task<IActionResult> Details(Guid id)
        {
            if (id == Guid.Empty)
            {
                return BadRequest();
            }

            var order = await orderService.GetOrderByIdAsync(id);
            if (order is null)
            {
                return NotFound();
            }

            return View(order);
        }

        /// <summary>
        /// Updates an order's fulfillment status (automatically restores/re-deducts stock when cancelling or reopening).
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus(Guid orderId, OrderStatus status)
        {
            if (orderId == Guid.Empty)
            {
                return BadRequest();
            }

            var (success, error) = await orderService.UpdateOrderStatusAsync(orderId, status);
            if (success)
            {
                TempData["Success"] = $"Order status updated to {status}.";
            }
            else
            {
                TempData["Error"] = error ?? "Failed to update order status.";
            }

            return RedirectToAction(nameof(Details), new { id = orderId });
        }

        /// <summary>
        /// Records a full or partial sample payment against an unpaid/partially paid order.
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RecordPayment(
            Guid orderId,
            string paymentMethod,
            decimal paidAmount,
            string? paymentReference)
        {
            if (orderId == Guid.Empty)
            {
                return BadRequest();
            }

            var (success, error) = await orderService.RecordSamplePaymentAsync(
                orderId,
                paymentMethod,
                paidAmount,
                paymentReference);

            if (success)
            {
                TempData["Success"] = $"Sample payment of {paidAmount:C} recorded via {paymentMethod}.";
            }
            else
            {
                TempData["Error"] = error ?? "Failed to record sample payment.";
            }

            return RedirectToAction(nameof(Details), new { id = orderId });
        }

        /// <summary>
        /// Simulates a full refund for a paid or partially paid order.
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RefundPayment(Guid orderId)
        {
            if (orderId == Guid.Empty)
            {
                return BadRequest();
            }

            var (success, error) = await orderService.RefundOrderPaymentAsync(orderId);
            if (success)
            {
                TempData["Success"] = "Sample refund completed successfully.";
            }
            else
            {
                TempData["Error"] = error ?? "Failed to process sample refund.";
            }

            return RedirectToAction(nameof(Details), new { id = orderId });
        }

        /// <summary>
        /// Deletes a Sale Order and restores reserved product stock (if not already cancelled).
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(Guid id)
        {
            if (id == Guid.Empty)
            {
                return BadRequest();
            }

            try
            {
                await orderService.DeleteOrderAsync(id);
                TempData["Success"] = "Sale order deleted and reserved stock restored.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Error deleting order: " + ex.Message;
            }

            return RedirectToAction(nameof(Index));
        }

        // ====================================================================
        // Private Session & ViewModel Helpers
        // ====================================================================

        /// <summary>
        /// Loads ProductIds from Session and maps them into OrderCardDto objects
        /// with computed Quantity and SubTotal values from current database prices.
        /// </summary>
        private List<OrderCardDto> GetCartItems()
        {
            var cartItemIds = GetCartItemIds();
            if (cartItemIds.Count == 0)
            {
                return [];
            }

            var cartItems = dbContext.Products
                .AsNoTracking()
                .Include(p => p.Category)
                .Where(item => cartItemIds.Contains(item.ProductId))
                .ToList();

            return cartItems
                .Select(item =>
                {
                    int qty = cartItemIds.Count(id => id == item.ProductId);
                    return new OrderCardDto
                    {
                        Product = item,
                        Quantity = qty,
                        SubTotal = (item.Price ?? 0m) * qty
                    };
                })
                .OrderBy(line => line.Product.ProductName)
                .ToList();
        }

        /// <summary>
        /// Reads and deserializes the List&lt;int&gt; of cart ProductIds from Session.
        /// </summary>
        private List<int> GetCartItemIds()
        {
            var cartJson = HttpContext.Session.GetString(CartSessionKey);
            if (string.IsNullOrWhiteSpace(cartJson))
            {
                return [];
            }

            return JsonSerializer.Deserialize<List<int>>(cartJson) ?? [];
        }

        /// <summary>
        /// Serializes and saves the List&lt;int&gt; of cart ProductIds back to Session.
        /// </summary>
        private void SaveCartItemIds(List<int> cartItemIds)
        {
            var cartJson = JsonSerializer.Serialize(cartItemIds);
            HttpContext.Session.SetString(CartSessionKey, cartJson);
        }

        /// <summary>
        /// Retrieves the temporary checkout draft (customer, payment method, etc.) from Session.
        /// </summary>
        private SaleOrderSessionDraft GetDraft()
        {
            var json = HttpContext.Session.GetString(DraftSessionKey);
            if (string.IsNullOrWhiteSpace(json))
            {
                return new SaleOrderSessionDraft();
            }

            return JsonSerializer.Deserialize<SaleOrderSessionDraft>(json) ?? new SaleOrderSessionDraft();
        }

        /// <summary>
        /// Persists the temporary checkout draft back to Session.
        /// </summary>
        private void SaveDraft(SaleOrderSessionDraft draft)
        {
            HttpContext.Session.SetString(DraftSessionKey, JsonSerializer.Serialize(draft));
        }

        /// <summary>
        /// Redirects back to GET /Order/Create while preserving active search/filter query parameters.
        /// </summary>
        private IActionResult RedirectToCreate(string? filter, int? categoryId, string? customerSearch)
        {
            return RedirectToAction(nameof(Create), new
            {
                filter = string.IsNullOrWhiteSpace(filter) ? null : filter.Trim(),
                categoryId,
                customerSearch = string.IsNullOrWhiteSpace(customerSearch) ? null : customerSearch.Trim()
            });
        }

        /// <summary>
        /// Assembles the full CreateSaleOrderViewModel from Session state and filtered DB queries.
        /// </summary>
        private async Task<CreateSaleOrderViewModel> BuildCreateViewModelAsync(
            SaleOrderSessionDraft draft,
            string? filter,
            int? categoryId,
            string? customerSearch)
        {
            var keyword = filter?.Trim() ?? string.Empty;
            var custKeyword = customerSearch?.Trim() ?? string.Empty;

            // Filter active products by category and search keyword.
            var productsQuery = dbContext.Products
                .AsNoTracking()
                .Include(p => p.Category)
                .Where(p => p.IsActive);

            if (categoryId.HasValue && categoryId.Value > 0)
            {
                productsQuery = productsQuery.Where(p => p.CategoryId == categoryId.Value);
            }

            if (!string.IsNullOrWhiteSpace(keyword))
            {
                var lower = keyword.ToLower();
                productsQuery = productsQuery.Where(p => p.ProductName.ToLower().Contains(lower));
            }

            // Filter active customers by name, email, or phone.
            var customersQuery = dbContext.Customers
                .AsNoTracking()
                .Where(c => c.IsActive);

            if (!string.IsNullOrWhiteSpace(custKeyword))
            {
                var lowerCust = custKeyword.ToLower();
                customersQuery = customersQuery.Where(c =>
                    c.CustomerName.ToLower().Contains(lowerCust) ||
                    c.Email.ToLower().Contains(lowerCust) ||
                    (c.Phone != null && c.Phone.ToLower().Contains(lowerCust)));
            }

            var customers = await customersQuery
                .OrderBy(c => c.CustomerName)
                .ToListAsync();

            // Always keep the selected customer visible in the dropdown even if a customer search excludes them.
            Customer? selectedCustomer = null;
            if (draft.CustomerId.HasValue && draft.CustomerId.Value != Guid.Empty)
            {
                selectedCustomer = await dbContext.Customers
                    .AsNoTracking()
                    .FirstOrDefaultAsync(c => c.CustomerId == draft.CustomerId.Value);

                if (selectedCustomer is not null && customers.All(c => c.CustomerId != selectedCustomer.CustomerId))
                {
                    customers.Insert(0, selectedCustomer);
                }
            }

            var cardDigits = new string(draft.SampleCardNumber.Where(char.IsDigit).ToArray());
            var last4 = cardDigits.Length >= 4 ? cardDigits[^4..] : "4242";

            return new CreateSaleOrderViewModel
            {
                CustomerId = selectedCustomer?.CustomerId,
                SelectedCustomer = selectedCustomer,
                ShippingAddress = draft.ShippingAddress ?? selectedCustomer?.Address,
                Notes = draft.Notes,
                PaymentMethod = PaymentMethods.All.Contains(draft.PaymentMethod)
                    ? draft.PaymentMethod
                    : PaymentMethods.Cash,
                PayNow = draft.PayNow,
                CashTendered = draft.CashTendered,
                PaymentReference = draft.PaymentReference,
                SampleCardBrand = draft.SampleCardBrand,
                SampleCardNumber = draft.SampleCardNumber,
                SampleCardExpiry = draft.SampleCardExpiry,
                SampleCardLast4 = $"{draft.SampleCardBrand} **** {last4}",
                Filter = keyword,
                CategoryId = categoryId,
                CustomerSearch = custKeyword,
                CartItems = GetCartItems(),
                Customers = customers,
                Products = await productsQuery.OrderBy(p => p.ProductName).ToListAsync(),
                Categories = await dbContext.Categories
                    .AsNoTracking()
                    .Where(c => c.IsActive)
                    .OrderBy(c => c.CategoryName)
                    .ToListAsync()
            };
        }
    }
}
