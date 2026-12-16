using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Suppermaket.Data;
using Suppermaket.Models;

public class AuditService : IAuditService
{
    private readonly ApplicationDbContext _context;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public AuditService(
        ApplicationDbContext context,
        IHttpContextAccessor httpContextAccessor)
    {
        _context = context;
        _httpContextAccessor = httpContextAccessor;
    }

    public async Task LogAsync(
        string actionType,
        string? description = null,
        string? entityName = null,
        string? entityId = null,
        string? extraData = null)
    {
        var http =
            _httpContextAccessor.HttpContext;

        var userId =
            http?.User?.FindFirstValue(
                ClaimTypes.NameIdentifier);

        var userName =
            http?.User?.Identity?.Name;

        var controller =
            http?.Request.RouteValues["controller"]?
                .ToString();

        var action =
            http?.Request.RouteValues["action"]?
                .ToString();

        var log = new AuditLog
        {
            Date = DateTime.Now,

            ActionType = actionType,

            Description =
                description ??
                actionType,

            EntityName = entityName,

            EntityId = entityId,

            UserId = userId,

            UserName = userName,

            ControllerName = controller,

            ActionName = action,

            HttpMethod =
                http?.Request.Method,

            RequestPath =
                http?.Request.Path.Value,

            IpAddress =
                http?.Connection.RemoteIpAddress?
                    .ToString(),

            UserAgent =
                http?.Request.Headers["User-Agent"]
                    .ToString(),

            ExtraData = extraData
        };

        _context.AuditLogs.Add(log);

        await _context.SaveChangesAsync();
    }
}