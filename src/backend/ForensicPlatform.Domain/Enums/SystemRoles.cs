namespace ForensicPlatform.Domain.Enums;

public static class SystemRoles
{
    public const string SuperAdministrator = "SuperAdministrator";
    public const string MinistryAdministrator = "MinistryAdministrator";
    public const string AuditorGeneral = "AuditorGeneral";
    public const string MunicipalityAdministrator = "MunicipalityAdministrator";
    public const string FinanceDirector = "FinanceDirector";
    public const string InternalAuditor = "InternalAuditor";
    public const string ProcurementOfficer = "ProcurementOfficer";
    public const string PayrollOfficer = "PayrollOfficer";
    public const string AuditCommitteeMember = "AuditCommitteeMember";
    public const string DepartmentManager = "DepartmentManager";
    public const string ReadOnlyUser = "ReadOnlyUser";

    public static readonly string[] All =
    [
        SuperAdministrator, MinistryAdministrator, AuditorGeneral,
        MunicipalityAdministrator, FinanceDirector, InternalAuditor,
        ProcurementOfficer, PayrollOfficer, AuditCommitteeMember,
        DepartmentManager, ReadOnlyUser
    ];
}
