namespace RainShineStore.Admin.Domain;

/// <summary>
/// A back-office/admin operator account. Many users belong to one <see cref="AdminRole"/>
/// (many-to-one), and one user can have many <see cref="AdminAuditLog"/> entries (one-to-many).
/// </summary>
public class AdminUser
{
    public int Id { get; set; }

    public required string Username { get; set; }

    /// <summary>URL-friendly unique identifier, e.g. "jane-doe".</summary>
    public required string Slug { get; set; }

    public required string Email { get; set; }

    public required string PasswordHash { get; set; }

    public string? FullName { get; set; }

    public int RoleId { get; set; }

    public AdminRole? Role { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAt { get; set; }

    public DateTime? LastLoginAt { get; set; }

    public ICollection<AdminAuditLog> AuditLogs { get; set; } = new List<AdminAuditLog>();
}
