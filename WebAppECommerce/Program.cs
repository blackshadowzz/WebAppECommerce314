using Microsoft.EntityFrameworkCore;
using WebAppECommerce.Data;
using WebAppECommerce.Services.CustomerServices;
using WebAppECommerce.Services.OrderServices;

var builder = WebApplication.CreateBuilder(args);

// ============================================================================
// 1. Register Application Services (Dependency Injection)
// ============================================================================

// Enables MVC controllers and Razor views (.cshtml).
builder.Services.AddControllersWithViews();

// In-memory backing store required by ASP.NET Core Session.
// Note: Use Redis or SQL Server distributed cache in multi-server production deployments.
builder.Services.AddDistributedMemoryCache();

// Configures server-side Session cookies used to store the Sale Order cart (CartItemIds)
// and temporary checkout draft (SaleOrderDraft) without requiring client-side JavaScript.
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30); // Clear idle carts after 30 minutes.
    options.Cookie.HttpOnly = true;                 // Prevent JavaScript access to the session cookie.
    options.Cookie.IsEssential = true;              // Allow cookie even under strict cookie-consent policies.
});

// Scoped lifetime creates one service instance per HTTP request, matching AppDbContext's lifetime.
builder.Services.AddScoped<IOrderService, OrderService>();
builder.Services.AddScoped<ICustomerService, CustomerService>();

// Register legacy BookDbContext (if still used by BookController).
builder.Services.AddDbContext<BookDbContext>();

// Resolve connection string from appsettings.*.json.
// Checks "DefaultConnection" first, then falls back to legacy "ServerConnection" if present.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? builder.Configuration.GetConnectionString("ServerConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

builder.Services.AddDbContext<AppDbContext>(op =>
    op.UseSqlServer(connectionString));

var app = builder.Build();

// ============================================================================
// 2. Configure the HTTP Request Pipeline (Middleware Order Matters!)
// ============================================================================
if (app.Environment.IsDevelopment())
{
    // In Development, automatically apply pending EF Core migrations and seed sample data
    // if the database tables are empty (safe and idempotent).
    using var scope = app.Services.CreateScope();
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    try
    {
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.MigrateAsync();
        await DbSeeder.SeedDevelopmentDataAsync(db);
    }
    catch (Exception ex)
    {
        // Log the failure clearly without hiding startup diagnostics.
        logger.LogError(ex, "An error occurred while migrating or seeding the development database.");
    }
}
else
{
    // Production error handling and HTTP Strict Transport Security (HSTS).
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();

// Uploaded files are created after deployment and are not included in the
// static asset manifest used by MapStaticAssets().
app.UseStaticFiles();

app.UseRouting();

// Session middleware MUST run after UseRouting() and before UseAuthorization() / endpoints
// so controllers can read and write HttpContext.Session.
app.UseSession();

app.UseAuthorization();

// Serve static assets (CSS, JS, images, Bootstrap) using ASP.NET Core 10 static asset mapping.
app.MapStaticAssets();

// Default conventional route: /{controller}/{action}/{id?} -> Home/Index
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
