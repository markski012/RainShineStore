using RainShineStore.IdentityService.Api.Data;
using RainShineStore.IdentityService.Api.Models;

namespace RainShineStore.IdentityService.Api.Services
{
    public class AuditLogger(
    ApplicationDbContext db,
    ILogger<AuditLogger> logger) : IAuditLogger
    {
        public async Task LogAsync(
            AuditEvent auditEvent,
            string? userId = null,
            string? userName = null,
            string? detail = null,
            string? ipAddress = null,
            string? userAgent = null)
        {
            try
            {
                db.AuditLogs.Add(new AuditLog
                {
                    Event = auditEvent,
                    UserId = userId,
                    UserName = userName,
                    Detail = detail,
                    IpAddress = ipAddress,
                    UserAgent = userAgent?.Length > 512 ? userAgent[..512] : userAgent,
                    CreatedUtc = DateTime.UtcNow,
                });
                await db.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                // Audit log failures must never disrupt the primary auth flow
                logger.LogError(ex, "Failed to write audit log for event {Event} / user {UserId}", auditEvent, userId);
            }
        }
    }
}
