namespace RainShineStore.IdentityService.Api.Models
{
    /// <summary>
    /// Represents a security-relevant audit event recorded against an Identity.Api operation.
    /// </summary>
    public class AuditLog
    {
        public long Id { get; set; }

        /// <summary>Identity of the user who triggered the event (null for anonymous actions).</summary>
        public string? UserId { get; set; }

        public string? UserName { get; set; }

        public AuditEvent Event { get; set; }

        /// <summary>Optional extra context (e.g. error message, changed fields).</summary>
        public string? Detail { get; set; }

        public string? IpAddress { get; set; }

        public string? UserAgent { get; set; }

        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    }

    public enum AuditEvent
    {
        LoginSuccess,
        LoginFailed,
        LoginLockedOut,
        Logout,
        Registered,
        EmailConfirmed,
        PasswordChanged,
        PasswordResetRequested,
        PasswordReset,
        TwoFactorEnabled,
        TwoFactorDisabled,
        ProfileUpdated,
        UsernameChanged,
        AccountDeleted,
        AdminDeletedUser,
        AdminRoleChanged,
        TokenRevoked,
        ExternalLoginLinked,
        ExternalLoginRemoved,
    }
}
