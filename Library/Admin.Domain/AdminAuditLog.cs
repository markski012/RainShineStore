namespace RainShineStore.Admin.Domain;

/// <summary>
/// An immutable record of an action taken by an <see cref="AdminUser"/>.
/// Many audit logs belong to one admin user (many-to-one).
/// </summary>
public class AdminAuditLog
{
    public long Id { get; set; }

    public int AdminUserId { get; set; }

    public AdminUser? AdminUser { get; set; }

    public required string Action { get; set; }

    public string? Details { get; set; }

    public string? IpAddress { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
