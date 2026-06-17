namespace ForensicPlatform.Infrastructure.DataSources;

public record ImportTemplateInfo(
    string FileName,
    string Entity,
    string Description,
    IReadOnlyList<string> RequiredColumns);

public static class ImportTemplateCatalog
{
    public static readonly IReadOnlyList<ImportTemplateInfo> Templates =
    [
        new("payments.csv", "Payments", "Expenditure transactions for forensic analysis.",
            ["PaymentNumber", "InvoiceNumber", "Amount", "PaymentDate"]),
        new("vendors.csv", "Vendors", "Supplier master data for vendor risk analysis.",
            ["VendorCode", "Name"]),
        new("purchase_orders.csv", "PurchaseOrders", "Procurement orders for compliance and order-splitting checks.",
            ["OrderNumber", "VendorCode", "Amount", "OrderDate"]),
        new("budgets.csv", "Budgets", "Budget allocations and utilisation.",
            ["BudgetCode", "Department", "FiscalYear", "AllocatedAmount", "SpentAmount"]),
        new("employees.csv", "Employees", "Payroll master data for payroll fraud detection.",
            ["EmployeeNumber", "FirstName", "LastName", "Department"]),
    ];

    public static readonly HashSet<string> FileNames = Templates.Select(t => t.FileName).ToHashSet(StringComparer.OrdinalIgnoreCase);
}
