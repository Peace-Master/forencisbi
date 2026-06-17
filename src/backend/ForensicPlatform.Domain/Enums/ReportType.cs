namespace ForensicPlatform.Domain.Enums;

public enum ReportType
{
    FraudReport = 1,
    AuditReport = 2,
    VendorRiskReport = 3,
    BudgetReport = 4,
    ProcurementComplianceReport = 5,
    SodComplianceReport = 6,
    PayrollFraudReport = 7,
    ExecutiveDashboard = 8
}

public enum ReportFormat
{
    Pdf = 1,
    Excel = 2,
    Csv = 3
}
