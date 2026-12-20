# NovaCircuit

NovaCircuit is an electronics e-commerce web application built with
ASP.NET Core MVC (.NET 10), Entity Framework Core (Code-First), and
Microsoft SQL Server.

## Features

- Guest browsing of the home page, shop, categories, and product details
- Customer registration and login with ASP.NET Core Identity
- Role-based authorization (Admin and Customer)
- Product search, category and price filters, sorting, and pagination
- Product details with a 3D-style product viewer and customer reviews
- Cart, wishlist, and Buy Now
- Checkout with Cash on Delivery and saved delivery addresses
- Order placement, order history, tracking, and cancellation
- In-app notifications for order placement and order-status changes
- Customer profile, profile-picture upload, addresses, and change password
- Admin dashboard for products, categories, orders, customers,
  reviews, inventory, and sales reports
- Product image upload in the admin panel

## Tech Stack

- ASP.NET Core MVC 10 (C#)
- Entity Framework Core — Code-First with migrations
- Microsoft SQL Server
- ASP.NET Core Identity
- Bootstrap and Bootstrap Icons
- xUnit automated tests
- Docker and Docker Compose
- GitHub Actions CI/CD

## Run Locally

1. Set the `DefaultConnection` connection string in `appsettings.json`.
2. Set the seeded admin credentials in User Secrets
   (`SeedAdmin:Email` and `SeedAdmin:Password`). Never commit secrets.
3. Run `Update-Database` in the Package Manager Console.
4. Press F5 in Visual Studio.

## Run with Docker

1. Copy `.env.example` to `.env`.
2. Set strong values for `SQL_SA_PASSWORD` and
   `SEED_ADMIN_PASSWORD` in `.env`. Never commit `.env`.
3. Run:

    docker compose up --build

4. Open http://localhost:8080

## Tests

    dotnet test NovaCircuit.Tests/NovaCircuit.Tests.csproj

The test project covers selling-price logic, stock status, cart totals,
delivery-fee rules, checkout totals, and order-item line totals.

## CI/CD

GitHub Actions runs on every push to the `master` branch. It restores
dependencies, builds the solution, runs the automated tests, and
publishes the Docker image to GitHub Container Registry.
