using Suppermaket.Models;

public class AuditLogIndexVM
{
    public List<AuditLog> Logs { get; set; }
        = new();

    public string? Search { get; set; }

    public string? ActionType { get; set; }

    public DateTime? FromDate { get; set; }

    public DateTime? ToDate { get; set; }

    public int Page { get; set; }

    public int PageSize { get; set; }

    public int TotalCount { get; set; }

    public int TotalPages { get; set; }

    public List<string> ActionTypes { get; set; }
        = new();
}