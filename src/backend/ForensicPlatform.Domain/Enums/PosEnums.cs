namespace ForensicPlatform.Domain.Enums;

public enum PosTransactionKind
{
    Sale = 0,
    Refund = 1,
    Void = 2,
    Cancel = 3,
    NoSaleDrawerOpen = 4
}

public enum PosPaymentMethod
{
    Cash = 0,
    Card = 1,
    Mobile = 2,
    Mixed = 3,
    Other = 4
}

public enum PosRiskLevel
{
    Normal = 0,
    LowRisk = 1,
    MediumRisk = 2,
    HighRisk = 3
}
