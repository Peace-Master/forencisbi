using ForensicPlatform.Domain.Common;

namespace ForensicPlatform.Domain.Entities;

public class PurchaseOrder : BaseEntity, ITenantEntity
{
    public Guid TenantId { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public Guid? VendorId { get; set; }
    public decimal Amount { get; set; }
    public DateTime OrderDate { get; set; }
    public string? Department { get; set; }
    public string? RequestedBy { get; set; }
    public string? ApprovedBy { get; set; }
    public decimal? ApprovalThreshold { get; set; }
    public string Status { get; set; } = "Pending";
    public string? ExternalId { get; set; }
    public Vendor? Vendor { get; set; }
}

public class Budget : BaseEntity, ITenantEntity
{
    public Guid TenantId { get; set; }
    public string BudgetCode { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
    public string FiscalYear { get; set; } = string.Empty;
    public decimal AllocatedAmount { get; set; }
    public decimal SpentAmount { get; set; }
    public decimal CommittedAmount { get; set; }
    public string? CostCenter { get; set; }
}

public class Employee : BaseEntity, ITenantEntity
{
    public Guid TenantId { get; set; }
    public string EmployeeNumber { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string? NationalId { get; set; }
    public string? Department { get; set; }
    public string? BankAccount { get; set; }
    public decimal? Salary { get; set; }
    public bool IsActive { get; set; } = true;
    public string? ExternalId { get; set; }
    public ICollection<PayrollRecord> PayrollRecords { get; set; } = [];
}

public class PayrollRecord : BaseEntity, ITenantEntity
{
    public Guid TenantId { get; set; }
    public Guid EmployeeId { get; set; }
    public string PayPeriod { get; set; } = string.Empty;
    public decimal GrossPay { get; set; }
    public decimal NetPay { get; set; }
    public decimal? AdjustmentAmount { get; set; }
    public string? BankAccount { get; set; }
    public Employee Employee { get; set; } = null!;
}
