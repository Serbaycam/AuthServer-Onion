namespace AuthServer.Identity.Application.Dtos;

public class DashboardStatsDto
{
    public int TotalUsers { get; set; }
    public int ActiveUsers { get; set; }
    public int PassiveUsers { get; set; }
    public int TotalRoles { get; set; }
    public int TotalActiveSessions { get; set; }
    public List<AuditLogDto> LatestActivities { get; set; } = [];
}

public class AuditLogDto
{
    public string UserEmail { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public DateTime Date { get; set; }
    public string IpAddress { get; set; } = string.Empty;
}
