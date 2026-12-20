using System.ComponentModel.DataAnnotations;

namespace NovaCircuit.Models;

public enum NotificationType
{
    OrderPlaced,
    OrderStatusChanged,
    OrderCancelled,
    ReviewApproved,
    LowStock,
    General
}

public class Notification
{
    public int Id { get; set; }

    [Required]
    public string UserId { get; set; } = string.Empty;

    public ApplicationUser User { get; set; } = null!;

    public NotificationType Type { get; set; } = NotificationType.General;

    [Required]
    [StringLength(150)]
    public string Title { get; set; } = string.Empty;

    [Required]
    [StringLength(500)]
    public string Message { get; set; } = string.Empty;

    [StringLength(500)]
    public string? LinkUrl { get; set; }

    public bool IsRead { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? ReadAt { get; set; }
}