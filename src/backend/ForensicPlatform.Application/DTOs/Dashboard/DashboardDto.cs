namespace ForensicPlatform.Application.DTOs.Dashboard;

public class DashboardDto
{
    public bool HasDataSource { get; set; }
    public int TotalTransactions { get; set; }
    public int ActiveAlerts { get; set; }
    public int OpenCases { get; set; }
    public int CriticalAlerts { get; set; }
    public int DuplicatePayments { get; set; }
    public int SodViolations { get; set; }
    public decimal TotalExpenditure { get; set; }
    public decimal BudgetAllocated { get; set; }
    public decimal BudgetSpent { get; set; }
    public decimal ComplianceScore { get; set; }
    public IReadOnlyList<AlertSummaryDto> RecentAlerts { get; set; } = [];
}

public record AlertSummaryDto(Guid Id, string Title, string Severity, string EngineType, DateTime CreatedAt);
