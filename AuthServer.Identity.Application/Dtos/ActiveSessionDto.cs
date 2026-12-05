namespace AuthServer.Identity.Application.Dtos;

public class ActiveSessionDto
{
    public Guid TokenId { get; set; }
    public string UserEmail { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string IpAddress { get; set; } = string.Empty;
    public DateTime CreatedDate { get; set; }
    public DateTime ExpirationDate { get; set; }
    public bool IsCurrentSession { get; set; }
}
