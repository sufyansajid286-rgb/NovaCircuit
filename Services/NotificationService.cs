using Microsoft.AspNetCore.Identity;
using NovaCircuit.Data;
using NovaCircuit.Models;

namespace NovaCircuit.Services;

public class NotificationService
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public NotificationService(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public async Task NotifyUserAsync(
        string userId,
        NotificationType type,
        string title,
        string message,
        string? linkUrl = null)
    {
        var notification = new Notification
        {
            UserId = userId,
            Type = type,
            Title = title,
            Message = message,
            LinkUrl = linkUrl,
            IsRead = false,
            CreatedAt = DateTime.UtcNow
        };

        _context.Notifications.Add(notification);
        await _context.SaveChangesAsync();
    }

    public async Task NotifyAdminsAsync(
        NotificationType type,
        string title,
        string message,
        string? linkUrl = null)
    {
        var admins = await _userManager.GetUsersInRoleAsync("Admin");

        foreach (var admin in admins)
        {
            _context.Notifications.Add(new Notification
            {
                UserId = admin.Id,
                Type = type,
                Title = title,
                Message = message,
                LinkUrl = linkUrl,
                IsRead = false,
                CreatedAt = DateTime.UtcNow
            });
        }

        if (admins.Count > 0)
        {
            await _context.SaveChangesAsync();
        }
    }
}