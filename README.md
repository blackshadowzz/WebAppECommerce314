# WebAppECommerce314

WebAppECommerce314 is an ASP.NET Core MVC e-commerce administration application for managing catalog data, customers, sale orders, inventory, and sample payments.

## Features

- Dashboard with revenue, order, customer, product, category, and low-stock summaries
- Category management with search, create, edit, and delete operations
- Product management with category assignment, inventory quantities, image uploads, and search
- Customer management with validation and duplicate-email protection
- Sale-order workflow with:
  - Session-based shopping cart
  - Customer selection or quick customer creation
  - Server-calculated totals and stock updates
  - Order status changes
  - Sample payment recording and refunds
  - Order search and filtering
- SQL Server persistence with Entity Framework Core migrations
- Development-only sample data seeding

## Technology

- .NET 10 / ASP.NET Core MVC
- Entity Framework Core 10
- SQL Server / SQL Server LocalDB
- Razor views
- Bootstrap and static assets

## Project Structure

- `WebAppECommerce/Controllers` - MVC controllers and request actions
- `WebAppECommerce/Data` - Entity Framework database context and development seeder
- `WebAppECommerce/Migrations` - EF Core database migrations
- `WebAppECommerce/Models` - Domain models and view models
- `WebAppECommerce/Services` - Customer and order application services
- `WebAppECommerce/Views` - Razor pages and shared layouts
- `WebAppECommerce/wwwroot` - CSS, JavaScript, images, and uploaded product files

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- SQL Server or SQL Server LocalDB
- A SQL Server management or migration tool, if you need to inspect or manage the database

## Configuration

The application reads `ConnectionStrings:DefaultConnection` from `appsettings.json` or environment-specific settings.

For local development, the default configuration uses SQL Server LocalDB:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=(localdb)\\mssqllocaldb;Database=WebAppECommerce314Db;Trusted_Connection=True;MultipleActiveResultSets=True;"
  }
}
```

To use another SQL Server instance, update `WebAppECommerce/appsettings.Development.json` or provide an environment variable:

```powershell
$env:ConnectionStrings__DefaultConnection = "Server=localhost;Database=WebAppECommerce314Db;User Id=<username>;Password=<password>;Encrypt=False;MultipleActiveResultSets=True;"
```

Use User Secrets or environment variables for credentials instead of committing passwords to configuration files.

## Run Locally

From the repository root:

```powershell
dotnet restore .\WebAppECommerce.slnx
dotnet run --project .\WebAppECommerce\WebAppECommerce.csproj
```


When running in the `Development` environment, the application:

1. Applies pending EF Core migrations.
2. Seeds sample categories, products, and customers if the corresponding tables are empty.

Open the HTTPS URL printed by `dotnet run` in a browser.

## Database Migrations

Create a migration after changing entities or EF Core configuration:

```powershell
dotnet ef migrations add <MigrationName> --project .\WebAppECommerce\WebAppECommerce.csproj --startup-project .\WebAppECommerce\WebAppECommerce.csproj
```

Apply migrations manually when needed:

```powershell
dotnet ef database update --project .\WebAppECommerce\WebAppECommerce.csproj --startup-project .\WebAppECommerce\WebAppECommerce.csproj
```

The Development pipeline also runs `Database.MigrateAsync()` automatically at startup.

## Main Routes

| Route | Purpose |
| --- | --- |
| `/` | Application dashboard |
| `/Category` | Category list and search |
| `/Product` | Product catalog management |
| `/Customer` | Customer management |
| `/Order` | Sale-order list, creation, details, status, and payment actions |

## Build and Test

Build the solution:

```powershell
dotnet build .\WebAppECommerce.slnx
```

Run the application:

```powershell
dotnet run --project .\WebAppECommerce\WebAppECommerce.csproj
```