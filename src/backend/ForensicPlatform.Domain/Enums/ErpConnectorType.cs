namespace ForensicPlatform.Domain.Enums;

public enum ErpConnectorType
{
    SageEvolution = 1,
    Sage300 = 2,
    SAP = 3,
    OracleErp = 4,
    MicrosoftDynamics = 5,
    Pastel = 6,
    QuickBooks = 7,
    Promun = 8,
    Custom = 99
}

public enum IntegrationMethod
{
    DirectDatabase = 1,
    RestApi = 2,
    GraphQl = 3,
    Soap = 4,
    FileImport = 5,
    OpenEdgeOdbc = 6
}

public enum ImportSchedule
{
    RealTime = 0,
    Every5Minutes = 1,
    Hourly = 2,
    Daily = 3,
    Weekly = 4,
    Manual = 5
}

public enum OdbcDriverType
{
    OpenEdge = 1,
    ProgressDataDirect = 2,
    JdbcOdbcBridge = 3
}

public enum PromunDataModule
{
    GeneralLedger = 1,
    Cashbook = 2,
    Journals = 3,
    Payments = 4,
    Receipts = 5,
    Budgets = 6,
    VoteBooks = 7,
    BankReconciliations = 8,
    Suppliers = 9,
    PurchaseRequisitions = 10,
    Quotations = 11,
    PurchaseOrders = 12,
    GoodsReceivedNotes = 13,
    Contracts = 14,
    Employees = 15,
    PayrollTransactions = 16,
    Earnings = 17,
    Deductions = 18,
    BankAccounts = 19,
    AssetRegister = 20,
    AssetMovements = 21,
    DepreciationRecords = 22,
    Users = 23,
    Roles = 24,
    Permissions = 25,
    AuditLogs = 26
}

public enum SyncJobStatus
{
    Pending = 1,
    Running = 2,
    Completed = 3,
    CompletedWithErrors = 4,
    Failed = 5,
    Cancelled = 6
}
