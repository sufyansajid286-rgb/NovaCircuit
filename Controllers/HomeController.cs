using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NovaCircuit.Data;
using NovaCircuit.Models;
using NovaCircuit.ViewModels;

namespace NovaCircuit.Controllers;

public class HomeController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<HomeController> _logger;

    public HomeController(
        ApplicationDbContext context,
        ILogger<HomeController> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<IActionResult> Index()
    {
        var model = new HomeViewModel
        {
            Categories = await _context.Categories
                .AsNoTracking()
                .Where(category => category.IsActive)
                .OrderBy(category => category.DisplayOrder)
                .ToListAsync(),

            FeaturedProducts = await _context.Products
                .AsNoTracking()
                .Include(product => product.Category)
                .Where(product => product.IsActive && product.IsFeatured)
                .OrderByDescending(product => product.CreatedAt)
                .Take(8)
                .ToListAsync(),

            LatestProducts = await _context.Products
                .AsNoTracking()
                .Include(product => product.Category)
                .Where(product => product.IsActive)
                .OrderByDescending(product => product.CreatedAt)
                .Take(8)
                .ToListAsync()
        };

        return View(model);
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel
        {
            RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier
        });
    }
}