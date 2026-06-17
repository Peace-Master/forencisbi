using ForensicPlatform.Domain.Common;
using ForensicPlatform.Domain.Enums;

namespace ForensicPlatform.Domain.Entities;

public class PosTransaction : BaseEntity, ITenantEntity
{
    public Guid TenantId { get; set; }
    public string TransactionNumber { get; set; } = string.Empty;
    public Guid CashierId { get; set; }
    public string CashierName { get; set; } = string.Empty;
    public Guid? CustomerId { get; set; }
    public string? CustomerName { get; set; }
    public PosTransactionKind Kind { get; set; } = PosTransactionKind.Sale;
    public decimal Amount { get; set; }
    public decimal SubTotal { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal DiscountPercent { get; set; }
    public bool IsManualDiscount { get; set; }
    public int ManualPriceOverrideCount { get; set; }
    public PosPaymentMethod PaymentMethod { get; set; } = PosPaymentMethod.Cash;
    public decimal CashAmount { get; set; }
    public int PaymentFailureCount { get; set; }
    public int ProcessingDurationSeconds { get; set; }
    public string? DeviceId { get; set; }
    public string? LoginLocation { get; set; }
    public string ItemsJson { get; set; } = "[]";
    public string? ItemFingerprint { get; set; }
    public DateTime ProcessedAt { get; set; } = DateTime.UtcNow;
    public int FraudScore { get; set; }
    public PosRiskLevel RiskLevel { get; set; } = PosRiskLevel.Normal;
}

public class PosFraudAlert : BaseEntity, ITenantEntity
{
    public Guid TenantId { get; set; }
    public Guid PosTransactionId { get; set; }
    public int FraudScore { get; set; }
    public PosRiskLevel RiskLevel { get; set; }
    public string ReasonsJson { get; set; } = "[]";
    public string Recommendation { get; set; } = string.Empty;
    public bool IsReviewed { get; set; }
    public Guid? ReviewedByUserId { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public bool IsResolved { get; set; }
    public Guid? ResolvedByUserId { get; set; }
    public DateTime? ResolvedAt { get; set; }
    public PosTransaction? Transaction { get; set; }
}

public class PosStoreSettings : BaseEntity, ITenantEntity
{
    public Guid TenantId { get; set; }
    public decimal MaxDiscountPercent { get; set; } = 15m;
    public TimeOnly BusinessOpenTime { get; set; } = new(8, 0);
    public TimeOnly BusinessCloseTime { get; set; } = new(18, 0);
    public decimal LargeCashThreshold { get; set; } = 5000m;
    public decimal HighValueThreshold { get; set; } = 10000m;
    public decimal UnusualAmountMultiplier { get; set; } = 3m;
    public int RefundWindowMinutes { get; set; } = 60;
    public int MaxRefundsInWindow { get; set; } = 3;
    public int VoidWindowHours { get; set; } = 4;
    public int MaxVoidsInWindow { get; set; } = 5;
    public int PriceOverrideWindowHours { get; set; } = 24;
    public int MaxPriceOverridesInWindow { get; set; } = 5;
    public int DuplicateWindowMinutes { get; set; } = 5;
    public int FailedPaymentThreshold { get; set; } = 3;
    public int RapidWindowMinutes { get; set; } = 10;
    public int RapidTransactionCount { get; set; } = 15;
    public int RapidMaxAvgSeconds { get; set; } = 30;
    public int RepeatedCustomerWindowHours { get; set; } = 24;
    public int RepeatedCustomerCount { get; set; } = 3;
    public int NoSaleDrawerWindowHours { get; set; } = 4;
    public int MaxNoSaleDrawerOpens { get; set; } = 3;
    public int MaxSimultaneousLoginDevices { get; set; } = 1;
}

public class PosCashierLogin : BaseEntity, ITenantEntity
{
    public Guid TenantId { get; set; }
    public Guid CashierId { get; set; }
    public string CashierName { get; set; } = string.Empty;
    public string DeviceId { get; set; } = string.Empty;
    public string? Location { get; set; }
    public DateTime LoggedInAt { get; set; } = DateTime.UtcNow;
    public DateTime? LoggedOutAt { get; set; }
    public bool IsActive { get; set; } = true;
}
