namespace RainShineStore.Admin.Domain;

/// <summary>
/// A named permission group assigned to admin users (e.g. "Super Admin", "Support").
/// One role can be assigned to many <see cref="AdminUser"/> records (one-to-many).
/// </summary>
public class AdminRole
{
    public int Id { get; set; }

    public required string Name { get; set; }

    /// <summary>URL-friendly unique identifier, e.g. "super-admin".</summary>
    public required string Slug { get; set; }

    public string? Description { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<AdminUser> Users { get; set; } = new List<AdminUser>();
}
