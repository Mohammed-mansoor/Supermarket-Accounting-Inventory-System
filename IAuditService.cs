public interface IAuditService
{
    Task LogAsync(
        string actionType,
        string? description = null,
        string? entityName = null,
        string? entityId = null,
        string? extraData = null);
}
