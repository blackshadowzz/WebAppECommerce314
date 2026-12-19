using Microsoft.EntityFrameworkCore;
using WebAppECommerce.Data;
using WebAppECommerce.Models;
using WebAppECommerce.Models.ViewModels;

namespace WebAppECommerce.Services.OrderServices
{
    /// <summary>
    /// Concrete implementation of IOrderService backed by EF Core (AppDbContext).
    /// Centralizes pricing authority, inventory adjustments, transactions, and sample payment rules.
    /// </summary>
    public class OrderService(AppDbContext dbContext) : IOrderService
    {
        /// <inheritdoc />
        public async Task CreateOrderAsync(Order order)
        {
            if (order.OrderId == Guid.Empty)
            {
                order.OrderId = Guid.NewGuid();
            }

            if (!order.OrderNumber.HasValue)
            {
                order.OrderNumber = await GetNextOrderNumberAsync();
            }

            order.OrderDate ??= DateTime.Now;
            dbContext.Orders.Add(order);
            await dbContext.SaveChangesAsync();
        }

        /// <inheritdoc />
        public async Task DeleteOrderAsync(Guid id)
        {
            // Load child OrderLines so we can restore product stock before deleting.
            var order = await dbContext.Orders
                .Include(o => o.OrderLines)
                .FirstOrDefaultAsync(o => o.OrderId == id);

            if (order is null)
            {
                return; // Idempotent no-op if already deleted.
            }

            // Only restore stock if the order was not already cancelled (cancelled orders already restored stock).
            if (!string.Equals(order.Status, OrderStatus.Cancelled.ToString(), StringComparison.OrdinalIgnoreCase))
            {
                await RestoreStockAsync(order.OrderLines);
            }

            dbContext.Orders.Remove(order);
            await dbContext.SaveChangesAsync();
        }

        /// <inheritdoc />
        public async Task<Order?> GetOrderByIdAsync(Guid id)
        {
            // Eager-load Customer, OrderLines, and each line's Product for the receipt view.
            return await dbContext.Orders
                .Include(o => o.Customer)
                .Include(o => o.OrderLines)
                    .ThenInclude(ol => ol.Product)
                .FirstOrDefaultAsync(o => o.OrderId == id);
        }

        /// <inheritdoc />
        public async Task<IEnumerable<Order>> ListOrdersAsync(string? userId = null, string? filter = null)
        {
            var query = dbContext.Orders
                .AsNoTracking()
                .Include(o => o.Customer)
                .Include(o => o.OrderLines)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(userId))
            {
                query = query.Where(o => o.UserId == userId);
            }

            if (!string.IsNullOrWhiteSpace(filter))
            {
                var term = filter.Trim();
                query = query.Where(o =>
                    (o.OrderNumber != null && o.OrderNumber.ToString()!.Contains(term)) ||
                    (o.Customer != null && o.Customer.CustomerName.Contains(term)) ||
                    (o.PaymentReference != null && o.PaymentReference.Contains(term)));
            }

            return await query
                .OrderByDescending(o => o.OrderDate)
                .ThenByDescending(o => o.OrderNumber)
                .ToListAsync();
        }

        /// <inheritdoc />
        public async Task<List<Order>> ListOrdersFilteredAsync(
            string? search = null,
            string? status = null,
            string? paymentStatus = null,
            Guid? customerId = null)
        {
            var query = dbContext.Orders
                .AsNoTracking()
                .Include(o => o.Customer)
                .Include(o => o.OrderLines)
                .AsQueryable();

            // Keyword matches OrderNumber, Customer name/email, "General Customer" (for null CustomerId),
            // payment reference, or payment method.
            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                bool matchGeneral = "General Customer".Contains(term, StringComparison.OrdinalIgnoreCase);
                query = query.Where(o =>
                    (matchGeneral && o.CustomerId == null) ||
                    (o.OrderNumber != null && o.OrderNumber.ToString()!.Contains(term)) ||
                    (o.Customer != null && (
                        o.Customer.CustomerName.Contains(term) ||
                        o.Customer.Email.Contains(term))) ||
                    (o.PaymentReference != null && o.PaymentReference.Contains(term)) ||
                    (o.PaymentMethod != null && o.PaymentMethod.Contains(term)));
            }

            if (!string.IsNullOrWhiteSpace(status))
            {
                query = query.Where(o => o.Status == status);
            }

            if (!string.IsNullOrWhiteSpace(paymentStatus))
            {
                query = query.Where(o => o.PaymentStatus == paymentStatus);
            }

            if (customerId.HasValue && customerId.Value != Guid.Empty)
            {
                query = query.Where(o => o.CustomerId == customerId.Value);
            }

            return await query
                .OrderByDescending(o => o.OrderDate)
                .ThenByDescending(o => o.OrderNumber)
                .ToListAsync();
        }

        /// <inheritdoc />
        public async Task UpdateOrderAsync(Order order)
        {
            // Fetch the tracked entity first to avoid EF Core duplicate-key tracking exceptions.
            var existingOrder = await dbContext.Orders
                .FirstOrDefaultAsync(o => o.OrderId == order.OrderId);

            if (existingOrder is null)
            {
                throw new InvalidOperationException($"Order with ID {order.OrderId} not found.");
            }

            existingOrder.CustomerId = order.CustomerId;
            existingOrder.UserId = order.UserId;
            existingOrder.Status = order.Status;
            existingOrder.ShippingAddress = order.ShippingAddress;
            existingOrder.PaymentMethod = order.PaymentMethod;
            existingOrder.PaymentStatus = order.PaymentStatus;
            existingOrder.PaymentReference = order.PaymentReference;
            existingOrder.PaidAmount = order.PaidAmount;
            existingOrder.PaidAt = order.PaidAt;
            existingOrder.Notes = order.Notes;
            existingOrder.TotalItem = order.TotalItem;
            existingOrder.TotalAmount = order.TotalAmount;

            await dbContext.SaveChangesAsync();
        }

        /// <inheritdoc />
        public async Task<(bool Success, string? Error, Order? Order)> CreateSaleOrderAsync(CreateSaleOrderViewModel model)
        {
            // 1. Group duplicate product entries into a single line per ProductId.
            var groupedLines = model.Lines
                .Where(l => l.ProductId > 0 && l.Quantity > 0)
                .GroupBy(l => l.ProductId)
                .Select(g => new { ProductId = g.Key, Quantity = g.Sum(x => x.Quantity) })
                .ToList();

            if (groupedLines.Count == 0)
            {
                return (false, "Please add at least one product to the order.", null);
            }

            // Use a database transaction so stock deduction and order creation succeed or roll back together.
            await using var tx = await dbContext.Database.BeginTransactionAsync();

            // 2. Customer is optional: if none selected, default to "General Customer" (CustomerId = null).
            Customer? customer = null;
            if (model.CustomerId.HasValue && model.CustomerId.Value != Guid.Empty)
            {
                customer = await dbContext.Customers
                    .AsNoTracking()
                    .FirstOrDefaultAsync(c => c.CustomerId == model.CustomerId.Value);

                if (customer is null)
                {
                    return (false, "Selected customer could not be found.", null);
                }
            }

            // 3. Load all requested products from DB (tracked so StockQty decrements are saved).
            var productIds = groupedLines.Select(g => g.ProductId).ToList();
            var products = await dbContext.Products
                .Where(p => productIds.Contains(p.ProductId))
                .ToDictionaryAsync(p => p.ProductId);

            var orderId = Guid.NewGuid();
            var orderLines = new List<OrderLine>();
            int totalItem = 0;
            decimal totalAmount = 0m;

            // 4. Validate stock and calculate prices authoritatively on the server (never trust client totals).
            foreach (var line in groupedLines)
            {
                if (!products.TryGetValue(line.ProductId, out var product))
                {
                    return (false, $"Product #{line.ProductId} could not be found.", null);
                }

                if (product.StockQty < line.Quantity)
                {
                    return (false, $"Insufficient stock for \"{product.ProductName}\". Available: {product.StockQty}, requested: {line.Quantity}.", null);
                }

                decimal unitPrice = product.Price ?? 0m;
                decimal subTotal = unitPrice * line.Quantity;

                product.StockQty -= line.Quantity;
                totalItem += line.Quantity;
                totalAmount += subTotal;

                orderLines.Add(new OrderLine
                {
                    Id = Guid.NewGuid(),
                    OrderId = orderId,
                    ItemId = product.ProductId,
                    Quantity = line.Quantity,
                    UnitPrice = unitPrice,
                    SubTotal = subTotal
                });
            }

            // 5. Normalize payment method and compute Pay Now vs. Pay Later payment state.
            string paymentMethod = PaymentMethods.All.Contains(model.PaymentMethod)
                ? model.PaymentMethod
                : PaymentMethods.Cash;

            string paymentStatus;
            string orderStatus;
            decimal paidAmount;
            DateTime? paidAt;
            string? paymentRef;

            if (model.PayNow)
            {
                if (paymentMethod == PaymentMethods.Cash && model.CashTendered.HasValue && model.CashTendered.Value < totalAmount)
                {
                    return (false, $"Cash tendered ({model.CashTendered.Value:C}) must be at least the order total ({totalAmount:C}).", null);
                }

                paymentStatus = PaymentStatus.Paid.ToString();
                orderStatus = OrderStatus.Processing.ToString(); // Paid orders advance straight to Processing.
                paidAmount = totalAmount;
                paidAt = DateTime.Now;
                paymentRef = BuildSampleReference(paymentMethod, model.PaymentReference, model.SampleCardLast4);
            }
            else
            {
                paymentStatus = PaymentStatus.Unpaid.ToString();
                orderStatus = OrderStatus.Pending.ToString();
                paidAmount = 0m;
                paidAt = null;
                paymentRef = null;
            }

            // 6. Generate sequential human-friendly OrderNumber (1001, 1002, ...).
            int nextOrderNumber = await GetNextOrderNumberAsync();

            var order = new Order
            {
                OrderId = orderId,
                OrderNumber = nextOrderNumber,
                CustomerId = customer?.CustomerId,
                UserId = customer?.CustomerId.ToString() ?? "General Customer",
                TotalItem = totalItem,
                TotalAmount = totalAmount,
                Status = orderStatus,
                ShippingAddress = !string.IsNullOrWhiteSpace(model.ShippingAddress)
                    ? model.ShippingAddress.Trim()
                    : customer?.Address,
                OrderDate = DateTime.Now,
                PaymentMethod = paymentMethod,
                PaymentStatus = paymentStatus,
                PaymentReference = paymentRef,
                PaidAmount = paidAmount,
                PaidAt = paidAt,
                Notes = string.IsNullOrWhiteSpace(model.Notes) ? null : model.Notes.Trim(),
                OrderLines = orderLines
            };

            dbContext.Orders.Add(order);
            await dbContext.SaveChangesAsync();
            await tx.CommitAsync();

            return (true, null, order);
        }

        /// <inheritdoc />
        public async Task<(bool Success, string? Error)> UpdateOrderStatusAsync(Guid orderId, OrderStatus newStatus)
        {
            var order = await dbContext.Orders
                .Include(o => o.OrderLines)
                .FirstOrDefaultAsync(o => o.OrderId == orderId);

            if (order is null)
            {
                return (false, "Order not found.");
            }

            bool wasCancelled = string.Equals(order.Status, OrderStatus.Cancelled.ToString(), StringComparison.OrdinalIgnoreCase);
            bool willCancel = newStatus == OrderStatus.Cancelled;

            // Transitioning INTO Cancelled restores product stock.
            if (!wasCancelled && willCancel)
            {
                await RestoreStockAsync(order.OrderLines);
            }
            // Transitioning OUT OF Cancelled re-checks and re-deducts product stock.
            else if (wasCancelled && !willCancel)
            {
                var productIds = order.OrderLines
                    .Where(l => l.ItemId.HasValue)
                    .Select(l => l.ItemId!.Value)
                    .Distinct()
                    .ToList();

                var products = await dbContext.Products
                    .Where(p => productIds.Contains(p.ProductId))
                    .ToDictionaryAsync(p => p.ProductId);

                foreach (var line in order.OrderLines)
                {
                    if (!line.ItemId.HasValue || !products.TryGetValue(line.ItemId.Value, out var product))
                    {
                        continue;
                    }

                    int qty = line.Quantity ?? 0;
                    if (product.StockQty < qty)
                    {
                        return (false, $"Cannot reopen order: insufficient stock for \"{product.ProductName}\" (available: {product.StockQty}, needed: {qty}).");
                    }

                    product.StockQty -= qty;
                }
            }

            order.Status = newStatus.ToString();
            await dbContext.SaveChangesAsync();
            return (true, null);
        }

        /// <inheritdoc />
        public async Task<(bool Success, string? Error)> RecordSamplePaymentAsync(
            Guid orderId,
            string paymentMethod,
            decimal amount,
            string? reference)
        {
            var order = await dbContext.Orders.FirstOrDefaultAsync(o => o.OrderId == orderId);
            if (order is null)
            {
                return (false, "Order not found.");
            }

            if (string.Equals(order.Status, OrderStatus.Cancelled.ToString(), StringComparison.OrdinalIgnoreCase))
            {
                return (false, "Cannot record payment on a cancelled order.");
            }

            if (amount <= 0)
            {
                return (false, "Payment amount must be greater than zero.");
            }

            string normalizedMethod = PaymentMethods.All.Contains(paymentMethod)
                ? paymentMethod
                : PaymentMethods.Cash;

            decimal total = order.TotalAmount ?? 0m;
            decimal currentPaid = order.PaidAmount ?? 0m;
            decimal newPaid = currentPaid + amount;
            // Cap PaidAmount at the order total so balance due never becomes negative.
            if (total > 0 && newPaid > total)
            {
                newPaid = total;
            }

            order.PaymentMethod = normalizedMethod;
            order.PaidAmount = newPaid;
            order.PaidAt = DateTime.Now;
            order.PaymentReference = BuildSampleReference(normalizedMethod, reference, null);

            if (newPaid >= total)
            {
                order.PaymentStatus = PaymentStatus.Paid.ToString();
                if (string.Equals(order.Status, OrderStatus.Pending.ToString(), StringComparison.OrdinalIgnoreCase))
                {
                    order.Status = OrderStatus.Processing.ToString();
                }
            }
            else
            {
                order.PaymentStatus = PaymentStatus.Partial.ToString();
            }

            await dbContext.SaveChangesAsync();
            return (true, null);
        }

        /// <inheritdoc />
        public async Task<(bool Success, string? Error)> RefundOrderPaymentAsync(Guid orderId)
        {
            var order = await dbContext.Orders.FirstOrDefaultAsync(o => o.OrderId == orderId);
            if (order is null)
            {
                return (false, "Order not found.");
            }

            bool isRefundable =
                string.Equals(order.PaymentStatus, PaymentStatus.Paid.ToString(), StringComparison.OrdinalIgnoreCase) ||
                string.Equals(order.PaymentStatus, PaymentStatus.Partial.ToString(), StringComparison.OrdinalIgnoreCase);

            if (!isRefundable)
            {
                return (false, "Only paid or partially paid orders can be refunded.");
            }

            order.PaymentStatus = PaymentStatus.Refunded.ToString();
            order.PaidAmount = 0m;
            order.PaymentReference = $"RFND-{DateTime.Now:yyyyMMdd}-{Random.Shared.Next(1000, 9999)}";
            await dbContext.SaveChangesAsync();
            return (true, null);
        }

        /// <summary>
        /// Returns the next sequential OrderNumber, starting at 1001 when the Orders table is empty.
        /// </summary>
        private async Task<int> GetNextOrderNumberAsync()
        {
            int maxNumber = await dbContext.Orders.MaxAsync(o => (int?)o.OrderNumber) ?? 1000;
            return maxNumber + 1;
        }

        /// <summary>
        /// Adds ordered quantities back to each referenced Product's StockQty.
        /// </summary>
        private async Task RestoreStockAsync(IEnumerable<OrderLine> lines)
        {
            var lineList = lines.Where(l => l.ItemId.HasValue && (l.Quantity ?? 0) > 0).ToList();
            if (lineList.Count == 0)
            {
                return;
            }

            var productIds = lineList.Select(l => l.ItemId!.Value).Distinct().ToList();
            var products = await dbContext.Products
                .Where(p => productIds.Contains(p.ProductId))
                .ToDictionaryAsync(p => p.ProductId);

            foreach (var line in lineList)
            {
                if (products.TryGetValue(line.ItemId!.Value, out var product))
                {
                    product.StockQty += line.Quantity ?? 0;
                }
            }
        }

        /// <summary>
        /// Uses the provided reference if present; otherwise generates a readable sample reference
        /// prefixed by payment method (CASH, CARD, KHQR, BANK).
        /// </summary>
        private static string BuildSampleReference(string paymentMethod, string? providedRef, string? cardHint)
        {
            if (!string.IsNullOrWhiteSpace(providedRef))
            {
                return providedRef.Trim();
            }

            string stamp = $"{DateTime.Now:yyyyMMdd}-{Random.Shared.Next(1000, 9999)}";

            return paymentMethod switch
            {
                PaymentMethods.Cash => $"CASH-{stamp}",
                PaymentMethods.CreditCard => !string.IsNullOrWhiteSpace(cardHint)
                    ? $"{cardHint.Trim()} • {stamp}"
                    : $"CARD-{stamp}",
                PaymentMethods.QrPay => $"KHQR-{stamp}",
                PaymentMethods.BankTransfer => $"BANK-{stamp}",
                _ => $"PAY-{stamp}"
            };
        }
    }
}
