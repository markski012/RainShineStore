using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using RainShineStore.IdentityService.Api.Data;
using RainShineStore.IdentityService.Api.Models;

namespace RainShineStore.IdentityService.Api.Pages.Admin
{
    [Authorize(Roles = "Admin,SuperAdmin")]
    public class AuditLogModel(ApplicationDbContext db) : PageModel
    {
        public List<AuditLog> Logs { get; private set; } = [];
        public int TotalPages { get; private set; }

        [BindProperty(SupportsGet = true)]
        public AuditFilter Filter { get; set; } = new();

        public class AuditFilter
        {
            public string? UserName { get; set; }
            public AuditEvent? Event { get; set; }
            public DateTime? From { get; set; }
            public DateTime? To { get; set; }
            public int Page { get; set; } = 1;
            public int PageSize { get; set; } = 50;
        }

        public async Task OnGetAsync()
        {
            var query = db.AuditLogs.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(Filter.UserName))
                query = query.Where(l => l.UserName != null && l.UserName.Contains(Filter.UserName));

            if (Filter.Event.HasValue)
                query = query.Where(l => l.Event == Filter.Event.Value);

            if (Filter.From.HasValue)
                query = query.Where(l => l.CreatedUtc >= Filter.From.Value);

            if (Filter.To.HasValue)
                query = query.Where(l => l.CreatedUtc <= Filter.To.Value.AddDays(1));

            var total = await query.CountAsync();
            TotalPages = (int)Math.Ceiling(total / (double)Filter.PageSize);

            Logs = await query
                .OrderByDescending(l => l.CreatedUtc)
                .Skip((Filter.Page - 1) * Filter.PageSize)
                .Take(Filter.PageSize)
                .ToListAsync();
        }
    }
}
