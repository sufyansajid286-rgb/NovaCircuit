using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using NovaCircuit.Models;

namespace NovaCircuit.Data;

public static class SeedData
{
    private static readonly Dictionary<string, string> ProductImages = new()
    {
        ["NC-MOB-001"] = "https://images.unsplash.com/photo-1511707171634-5f897ff02aa9?auto=format&fit=crop&w=800&h=600&q=80",
        ["NC-MOB-002"] = "https://images.unsplash.com/photo-1610945415295-d9bbf067e59c?auto=format&fit=crop&w=800&h=600&q=80",
        ["NC-LAP-001"] = "https://images.unsplash.com/photo-1496181133206-80ce9b88a853?auto=format&fit=crop&w=800&h=600&q=80",
        ["NC-LAP-002"] = "https://images.unsplash.com/photo-1603302576837-37561b2e2302?auto=format&fit=crop&w=800&h=600&q=80",
        ["NC-TV-001"] = "https://images.unsplash.com/photo-1593359677879-a4bb92f829d1?auto=format&fit=crop&w=800&h=600&q=80",
        ["NC-TV-002"] = "https://images.unsplash.com/photo-1593784991095-a205069470b6?auto=format&fit=crop&w=800&h=600&q=80",
        ["NC-AUD-001"] = "https://images.unsplash.com/photo-1590658268037-6bf12165a8df?auto=format&fit=crop&w=800&h=600&q=80",
        ["NC-AUD-002"] = "https://images.unsplash.com/photo-1608043152269-423dbba4e7e1?auto=format&fit=crop&w=800&h=600&q=80",
        ["NC-GAM-001"] = "https://images.unsplash.com/photo-1606144042614-b2417e99c4e3?auto=format&fit=crop&w=800&h=600&q=80",
        ["NC-GAM-002"] = "https://images.unsplash.com/photo-1599669454699-248893623440?auto=format&fit=crop&w=800&h=600&q=80",
        ["NC-HOM-001"] = "https://images.unsplash.com/photo-1626074353765-517a681e40be?auto=format&fit=crop&w=800&h=600&q=80",
        ["NC-HOM-002"] = "https://images.unsplash.com/photo-1574269909862-7e1d70bb8078?auto=format&fit=crop&w=800&h=600&q=80",
        ["NC-SMT-001"] = "https://images.unsplash.com/photo-1579586337278-3befd40fd17a?auto=format&fit=crop&w=800&h=600&q=80",
        ["NC-SMT-002"] = "https://images.unsplash.com/photo-1557597774-9d273605dfa9?auto=format&fit=crop&w=800&h=600&q=80",
        ["NC-ACC-001"] = "https://images.unsplash.com/photo-1601524909162-ae8725290836?auto=format&fit=crop&w=800&h=600&q=80",
        ["NC-ACC-002"] = "https://images.unsplash.com/photo-1583863788434-e58a36330cf0?auto=format&fit=crop&w=800&h=600&q=80"
    };

    public static async Task InitializeAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();

        var context = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        var roleManager = scope.ServiceProvider
            .GetRequiredService<RoleManager<IdentityRole>>();

        var userManager = scope.ServiceProvider
            .GetRequiredService<UserManager<ApplicationUser>>();

        var configuration = scope.ServiceProvider
            .GetRequiredService<IConfiguration>();

        await context.Database.MigrateAsync();

        await CreateRoleAsync(roleManager, "Admin");
        await CreateRoleAsync(roleManager, "Customer");

        await CreateAdminAsync(userManager, configuration);
        await CreateCatalogAsync(context);
    }

    private static async Task CreateRoleAsync(
        RoleManager<IdentityRole> roleManager,
        string roleName)
    {
        if (!await roleManager.RoleExistsAsync(roleName))
        {
            await roleManager.CreateAsync(new IdentityRole(roleName));
        }
    }

    private static async Task CreateAdminAsync(
        UserManager<ApplicationUser> userManager,
        IConfiguration configuration)
    {
        var email = configuration["SeedAdmin:Email"];
        var password = configuration["SeedAdmin:Password"];
        var fullName = configuration["SeedAdmin:FullName"] ?? "NovaCircuit Admin";

        // Admin credentials come from User Secrets or environment variables.
        // They are never written directly in source code.
        if (string.IsNullOrWhiteSpace(email) ||
            string.IsNullOrWhiteSpace(password))
        {
            return;
        }

        var admin = await userManager.FindByEmailAsync(email);

        if (admin is null)
        {
            admin = new ApplicationUser
            {
                UserName = email,
                Email = email,
                FullName = fullName,
                EmailConfirmed = true,
                CreatedAt = DateTime.UtcNow
            };

            var result = await userManager.CreateAsync(admin, password);

            if (!result.Succeeded)
            {
                var errors = string.Join(
                    ", ",
                    result.Errors.Select(error => error.Description));

                throw new InvalidOperationException(
                    $"Could not create the seed admin user: {errors}");
            }
        }

        if (!await userManager.IsInRoleAsync(admin, "Admin"))
        {
            await userManager.AddToRoleAsync(admin, "Admin");
        }
    }

    private static async Task CreateCatalogAsync(
        ApplicationDbContext context)
    {
        if (await context.Categories.AnyAsync())
        {
            await UpdateProductImagesAsync(context);
            return;
        }

        var categories = new List<Category>
        {
            new() { Name = "Mobiles", Slug = "mobiles", Description = "Smartphones and mobile phones", DisplayOrder = 1 },
            new() { Name = "Laptops", Slug = "laptops", Description = "Laptops for study, work and gaming", DisplayOrder = 2 },
            new() { Name = "TVs", Slug = "tvs", Description = "LED, QLED and smart televisions", DisplayOrder = 3 },
            new() { Name = "Audio", Slug = "audio", Description = "Headphones, earbuds and speakers", DisplayOrder = 4 },
            new() { Name = "Gaming", Slug = "gaming", Description = "Consoles, controllers and gaming accessories", DisplayOrder = 5 },
            new() { Name = "Home Appliances", Slug = "home-appliances", Description = "Kitchen and home electronics", DisplayOrder = 6 },
            new() { Name = "Smart Devices", Slug = "smart-devices", Description = "Smart watches and connected devices", DisplayOrder = 7 },
            new() { Name = "Accessories", Slug = "accessories", Description = "Chargers, cables and everyday accessories", DisplayOrder = 8 }
        };

        context.Categories.AddRange(categories);
        await context.SaveChangesAsync();

        var category = categories.ToDictionary(item => item.Slug);

        var products = new List<Product>
        {
            Product(category["mobiles"], "NC-MOB-001", "Nova X15 Smartphone", "nova-x15-smartphone", "Nova", 84999, 74999, 25, true),
            Product(category["mobiles"], "NC-MOB-002", "Galaxy Style A55 Phone", "galaxy-style-a55-phone", "Galaxy", 119999, null, 18, true),
            Product(category["laptops"], "NC-LAP-001", "StudyBook 14 Laptop", "studybook-14-laptop", "StudyBook", 154999, 139999, 12, true),
            Product(category["laptops"], "NC-LAP-002", "ProGaming 16 Laptop", "progaming-16-laptop", "ProGaming", 289999, null, 7, true),
            Product(category["tvs"], "NC-TV-001", "VisionMax 55 Inch 4K TV", "visionmax-55-inch-4k-tv", "VisionMax", 179999, 159999, 10, true),
            Product(category["tvs"], "NC-TV-002", "VisionMax 43 Inch Smart TV", "visionmax-43-inch-smart-tv", "VisionMax", 104999, null, 14, false),
            Product(category["audio"], "NC-AUD-001", "SoundPods Pro Earbuds", "soundpods-pro-earbuds", "SoundPods", 12999, 9999, 60, true),
            Product(category["audio"], "NC-AUD-002", "BassBoom Bluetooth Speaker", "bassboom-bluetooth-speaker", "BassBoom", 18999, null, 35, false),
            Product(category["gaming"], "NC-GAM-001", "PlayZone Wireless Controller", "playzone-wireless-controller", "PlayZone", 16999, 14999, 40, true),
            Product(category["gaming"], "NC-GAM-002", "RGB Gaming Headset", "rgb-gaming-headset", "PlayZone", 11999, null, 28, false),
            Product(category["home-appliances"], "NC-HOM-001", "AirFryer Digital XL", "airfryer-digital-xl", "HomeChef", 24999, 21999, 22, true),
            Product(category["home-appliances"], "NC-HOM-002", "Smart Microwave Oven", "smart-microwave-oven", "HomeChef", 42999, null, 9, false),
            Product(category["smart-devices"], "NC-SMT-001", "PulseFit Smart Watch", "pulsefit-smart-watch", "PulseFit", 14999, 11999, 45, true),
            Product(category["smart-devices"], "NC-SMT-002", "HomeGuard Smart Camera", "homeguard-smart-camera", "HomeGuard", 9999, null, 30, false),
            Product(category["accessories"], "NC-ACC-001", "65W Fast Charger", "65w-fast-charger", "Nova", 3999, 2999, 100, false),
            Product(category["accessories"], "NC-ACC-002", "USB-C Braided Cable", "usb-c-braided-cable", "Nova", 1499, null, 150, false)
        };

        context.Products.AddRange(products);
        await context.SaveChangesAsync();
    }

    private static async Task UpdateProductImagesAsync(
        ApplicationDbContext context)
    {
        var products = await context.Products
            .Where(product => ProductImages.Keys.Contains(product.Sku))
            .ToListAsync();

        var changed = false;

        foreach (var product in products)
        {
            var imageUrl = ProductImages[product.Sku];

            if (product.ImageUrl != imageUrl)
            {
                product.ImageUrl = imageUrl;
                product.UpdatedAt = DateTime.UtcNow;
                changed = true;
            }
        }

        if (changed)
        {
            await context.SaveChangesAsync();
        }
    }

    private static Product Product(
        Category category,
        string sku,
        string name,
        string slug,
        string brand,
        decimal price,
        decimal? discountPrice,
        int stock,
        bool featured)
    {
        return new Product
        {
            CategoryId = category.Id,
            Sku = sku,
            Name = name,
            Slug = slug,
            Brand = brand,
            ShortDescription = $"{name} available at NovaCircuit.",
            Description = $"{name} is part of the NovaCircuit electronics collection. " +
                          "It includes official product support and easy Cash on Delivery ordering.",
            Price = price,
            DiscountPrice = discountPrice,
            StockQuantity = stock,
            ImageUrl = ProductImages[sku],
            IsActive = true,
            IsFeatured = featured,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
    }
}