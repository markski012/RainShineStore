using RainShineStore.IdentityService.Api.Models;

namespace RainShineStore.IdentityService.Api.Services
{
    public interface IAuditLogger
    {
        Task LogAsync(
            AuditEvent auditEvent,
            string? userId = null,
            string? userName = null,
            string? detail = null,
            string? ipAddress = null,
            string? userAgent = null);
    }
}
