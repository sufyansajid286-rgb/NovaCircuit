using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NovaCircuit.Data;
using NovaCircuit.Models;
using NovaCircuit.ViewModels;

namespace NovaCircuit.Controllers;

[Authorize]
public class AccountController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly IWebHostEnvironment _environment;

    public AccountController(
    ApplicationDbContext context,
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    IWebHostEnvironment environment)
    {
        _context = context;
        _userManager = userManager;
        _signInManager = signInManager;
        _environment = environment;
    }

    private string UserId =>
        User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new InvalidOperationException("User is not logged in.");

    public async Task<IActionResult> Profile()
    {
        var user = await _userManager.GetUserAsync(User);

        if (user is null)
        {
            return NotFound();
        }

        var profile = await _context.CustomerProfiles
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.UserId == UserId);

        var model = new ProfileViewModel
        {
            FullName = user.FullName,
            Email = user.Email ?? string.Empty,
            PhoneNumber = user.PhoneNumber,
            AlternatePhone = profile?.AlternatePhone,
            DateOfBirth = profile?.DateOfBirth,
            Gender = profile?.Gender,
            ProfileImageUrl = profile?.ProfileImageUrl,
            CreatedAt = user.CreatedAt,
            OrderCount = await _context.Orders
                .CountAsync(order => order.UserId == UserId),
            WishlistCount = await _context.WishlistItems
                .CountAsync(item => item.UserId == UserId),
            Addresses = await _context.Addresses
                .AsNoTracking()
                .Where(address => address.UserId == UserId)
                .OrderByDescending(address => address.IsDefault)
                .ThenByDescending(address => address.CreatedAt)
                .ToListAsync()
        };

        return View(model);
    }

    public async Task<IActionResult> EditProfile()
    {
        var user = await _userManager.GetUserAsync(User);

        if (user is null)
        {
            return NotFound();
        }

        var profile = await _context.CustomerProfiles
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.UserId == UserId);

        var model = new EditProfileViewModel
        {
            FullName = user.FullName,
            PhoneNumber = user.PhoneNumber,
            AlternatePhone = profile?.AlternatePhone,
            DateOfBirth = profile?.DateOfBirth,
            Gender = profile?.Gender,
            ProfileImageUrl = profile?.ProfileImageUrl
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditProfile(EditProfileViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var user = await _userManager.GetUserAsync(User);

        if (user is null)
        {
            return NotFound();
        }

        user.FullName = model.FullName.Trim();
        user.PhoneNumber = model.PhoneNumber;

        var updateResult = await _userManager.UpdateAsync(user);

        if (!updateResult.Succeeded)
        {
            foreach (var error in updateResult.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            return View(model);
        }

        var profile = await _context.CustomerProfiles
            .FirstOrDefaultAsync(item => item.UserId == UserId);

        if (profile is null)
        {
            profile = new CustomerProfile
            {
                UserId = UserId,
                CreatedAt = DateTime.UtcNow
            };

            _context.CustomerProfiles.Add(profile);
        }

        profile.AlternatePhone = model.AlternatePhone;
        profile.DateOfBirth = model.DateOfBirth;
        profile.Gender = model.Gender;
        var uploadedImageUrl = await SaveProfileImageAsync(model);

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        if (!string.IsNullOrWhiteSpace(uploadedImageUrl))
        {
            profile.ProfileImageUrl = uploadedImageUrl;
        }
        profile.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        await _signInManager.RefreshSignInAsync(user);

        TempData["Success"] = "Profile updated successfully.";
        return RedirectToAction(nameof(Profile));
    }

    public IActionResult CreateAddress()
    {
        return View("AddressForm", new AddressViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateAddress(AddressViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View("AddressForm", model);
        }

        var hasAddress = await _context.Addresses
            .AnyAsync(address => address.UserId == UserId);

        if (model.IsDefault || !hasAddress)
        {
            await ClearDefaultAddressAsync();
        }

        var address = new Address
        {
            UserId = UserId,
            FullName = model.FullName.Trim(),
            Phone = model.Phone.Trim(),
            AddressLine1 = model.AddressLine1.Trim(),
            AddressLine2 = model.AddressLine2,
            City = model.City.Trim(),
            Province = model.Province.Trim(),
            PostalCode = model.PostalCode,
            Country = "Pakistan",
            IsDefault = model.IsDefault || !hasAddress,
            CreatedAt = DateTime.UtcNow
        };

        _context.Addresses.Add(address);
        await _context.SaveChangesAsync();

        TempData["Success"] = "Address added successfully.";
        return RedirectToAction(nameof(Profile));
    }

    public async Task<IActionResult> EditAddress(int id)
    {
        var address = await _context.Addresses
            .AsNoTracking()
            .FirstOrDefaultAsync(item =>
                item.Id == id &&
                item.UserId == UserId);

        if (address is null)
        {
            return NotFound();
        }

        var model = new AddressViewModel
        {
            Id = address.Id,
            FullName = address.FullName,
            Phone = address.Phone,
            AddressLine1 = address.AddressLine1,
            AddressLine2 = address.AddressLine2,
            City = address.City,
            Province = address.Province,
            PostalCode = address.PostalCode,
            IsDefault = address.IsDefault
        };

        return View("AddressForm", model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditAddress(AddressViewModel model)
    {
        var address = await _context.Addresses
            .FirstOrDefaultAsync(item =>
                item.Id == model.Id &&
                item.UserId == UserId);

        if (address is null)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            return View("AddressForm", model);
        }

        if (model.IsDefault)
        {
            await ClearDefaultAddressAsync(address.Id);
        }

        address.FullName = model.FullName.Trim();
        address.Phone = model.Phone.Trim();
        address.AddressLine1 = model.AddressLine1.Trim();
        address.AddressLine2 = model.AddressLine2;
        address.City = model.City.Trim();
        address.Province = model.Province.Trim();
        address.PostalCode = model.PostalCode;
        address.IsDefault = model.IsDefault;

        await _context.SaveChangesAsync();

        TempData["Success"] = "Address updated successfully.";
        return RedirectToAction(nameof(Profile));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteAddress(int id)
    {
        var address = await _context.Addresses
            .FirstOrDefaultAsync(item =>
                item.Id == id &&
                item.UserId == UserId);

        if (address is null)
        {
            return NotFound();
        }

        var wasDefault = address.IsDefault;

        _context.Addresses.Remove(address);
        await _context.SaveChangesAsync();

        if (wasDefault)
        {
            var nextAddress = await _context.Addresses
                .Where(item => item.UserId == UserId)
                .OrderByDescending(item => item.CreatedAt)
                .FirstOrDefaultAsync();

            if (nextAddress is not null)
            {
                nextAddress.IsDefault = true;
                await _context.SaveChangesAsync();
            }
        }

        TempData["Success"] = "Address deleted successfully.";
        return RedirectToAction(nameof(Profile));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetDefaultAddress(int id)
    {
        var address = await _context.Addresses
            .FirstOrDefaultAsync(item =>
                item.Id == id &&
                item.UserId == UserId);

        if (address is null)
        {
            return NotFound();
        }

        await ClearDefaultAddressAsync(address.Id);
        address.IsDefault = true;

        await _context.SaveChangesAsync();

        TempData["Success"] = "Default address updated successfully.";
        return RedirectToAction(nameof(Profile));
    }

    public IActionResult ChangePassword()
    {
        return View(new ChangePasswordViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var user = await _userManager.GetUserAsync(User);

        if (user is null)
        {
            return NotFound();
        }

        var result = await _userManager.ChangePasswordAsync(
            user,
            model.CurrentPassword,
            model.NewPassword);

        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            return View(model);
        }

        await _signInManager.RefreshSignInAsync(user);

        TempData["Success"] = "Password changed successfully.";
        return RedirectToAction(nameof(Profile));
    }

    private async Task<string?> SaveProfileImageAsync(EditProfileViewModel model)
    {
        if (model.ProfileImageFile is null ||
            model.ProfileImageFile.Length == 0)
        {
            return null;
        }

        var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".webp" };
        var extension = Path.GetExtension(
            model.ProfileImageFile.FileName).ToLowerInvariant();

        if (!allowedExtensions.Contains(extension))
        {
            ModelState.AddModelError(
                nameof(model.ProfileImageFile),
                "Only JPG, PNG, and WEBP images are allowed.");

            return null;
        }

        if (model.ProfileImageFile.Length > 5 * 1024 * 1024)
        {
            ModelState.AddModelError(
                nameof(model.ProfileImageFile),
                "Profile image must be 5 MB or smaller.");

            return null;
        }

        var folder = Path.Combine(
            _environment.WebRootPath,
            "images",
            "profiles");

        Directory.CreateDirectory(folder);

        var fileName = $"{Guid.NewGuid():N}{extension}";
        var filePath = Path.Combine(folder, fileName);

        await using var stream = new FileStream(filePath, FileMode.Create);
        await model.ProfileImageFile.CopyToAsync(stream);

        return $"/images/profiles/{fileName}";
    }
    private async Task ClearDefaultAddressAsync(int? exceptAddressId = null)
    {
        var addresses = await _context.Addresses
            .Where(address =>
                address.UserId == UserId &&
                address.IsDefault &&
                (!exceptAddressId.HasValue || address.Id != exceptAddressId.Value))
            .ToListAsync();

        foreach (var address in addresses)
        {
            address.IsDefault = false;
        }
    }
}