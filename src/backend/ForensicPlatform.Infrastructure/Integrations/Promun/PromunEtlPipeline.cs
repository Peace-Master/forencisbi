using System.Globalization;
using System.Text.Json;
using ForensicPlatform.Application.Common.Interfaces;
using ForensicPlatform.Domain.Entities;
using ForensicPlatform.Domain.Entities.Integration;
using ForensicPlatform.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ForensicPlatform.Infrastructure.Integrations.Promun;

public class PromunEtlPipeline(ApplicationDbContext db, ILogger<PromunEtlPipeline> logger)
{
    public async Task<(int Imported, int Failed, string? MaxWatermark)> LoadAsync(
        Guid tenantId,
        TableMapping mapping,
        IReadOnlyList<Dictionary<string, object?>> rows,
        CancellationToken cancellationToken = default)
    {
        var fieldMappings = JsonSerializer.Deserialize<List<FieldMappingDto>>(mapping.FieldMappingsJson) ?? [];
        var imported = 0;
        var failed = 0;
        string? maxWatermark = mapping.LastWatermark;

        foreach (var row in rows)
        {
            try
            {
                var mapped = MapRow(row, fieldMappings);
                await UpsertAsync(tenantId, mapping.TargetEntity, mapped, cancellationToken);
                imported++;

                if (mapping.IncrementalColumn != null && row.TryGetValue(mapping.IncrementalColumn, out var wm) && wm != null)
                {
                    var wmStr = wm.ToString();
                    if (string.Compare(wmStr, maxWatermark, StringComparison.Ordinal) > 0)
                        maxWatermark = wmStr;
                }
            }
            catch (Exception ex)
            {
                failed++;
                logger.LogWarning(ex, "ETL failed for row in {Table}", mapping.SourceTable);
            }
        }

        await db.SaveChangesAsync(cancellationToken);
        return (imported, failed, maxWatermark);
    }

    private static Dictionary<string, object?> MapRow(Dictionary<string, object?> source, List<FieldMappingDto> mappings)
    {
        var result = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
        foreach (var map in mappings)
        {
            if (source.TryGetValue(map.SourceField, out var val) || source.TryGetValue(map.SourceField.ToLowerInvariant(), out val))
                result[map.TargetField] = val;
        }
        return result;
    }

    private async Task UpsertAsync(Guid tenantId, string targetEntity, Dictionary<string, object?> data, CancellationToken cancellationToken)
    {
        switch (targetEntity)
        {
            case "Payment":
                db.Payments.Add(new Payment
                {
                    TenantId = tenantId,
                    PaymentNumber = S(data, "PaymentNumber", $"PROMUN-{Guid.NewGuid():N}"[..12]),
                    InvoiceNumber = S(data, "InvoiceNumber"),
                    Amount = D(data, "Amount"),
                    PaymentDate = Dt(data, "PaymentDate"),
                    VendorName = S(data, "VendorName"),
                    SourceSystem = "Promun",
                    ExternalId = S(data, "RecordID", S(data, "PaymentNumber"))
                });
                break;
            case "Vendor":
                db.Vendors.Add(new Vendor
                {
                    TenantId = tenantId,
                    VendorCode = S(data, "VendorCode", $"V-{Guid.NewGuid():N}"[..8]),
                    Name = S(data, "Name", "Unknown Vendor"),
                    TaxNumber = S(data, "TaxNumber"),
                    ExternalId = S(data, "RecordID", S(data, "VendorCode"))
                });
                break;
            case "Budget":
                db.Budgets.Add(new Budget
                {
                    TenantId = tenantId,
                    BudgetCode = S(data, "BudgetCode", "BG-UNK"),
                    Department = S(data, "Department", "General"),
                    FiscalYear = DateTime.UtcNow.Year.ToString(),
                    AllocatedAmount = D(data, "AllocatedAmount"),
                    SpentAmount = D(data, "SpentAmount")
                });
                break;
            case "Employee":
                db.Employees.Add(new Employee
                {
                    TenantId = tenantId,
                    EmployeeNumber = S(data, "EmployeeNumber", $"E-{Guid.NewGuid():N}"[..8]),
                    FirstName = S(data, "FirstName", ""),
                    LastName = S(data, "LastName", ""),
                    BankAccount = S(data, "BankAccount"),
                    ExternalId = S(data, "RecordID", S(data, "EmployeeNumber"))
                });
                break;
            case "PurchaseOrder":
                db.PurchaseOrders.Add(new PurchaseOrder
                {
                    TenantId = tenantId,
                    OrderNumber = S(data, "OrderNumber", $"PO-{Guid.NewGuid():N}"[..10]),
                    Amount = D(data, "Amount"),
                    OrderDate = Dt(data, "OrderDate"),
                    ExternalId = S(data, "RecordID", S(data, "OrderNumber"))
                });
                break;
            default:
                logger.LogDebug("No ETL handler for target entity {Entity}", targetEntity);
                break;
        }
        await Task.CompletedTask;
    }

    private static string S(Dictionary<string, object?> d, string key, string? fallback = null) =>
        d.TryGetValue(key, out var v) && v != null ? v.ToString()! : (fallback ?? "");

    private static decimal D(Dictionary<string, object?> d, string key) =>
        d.TryGetValue(key, out var v) && v != null && decimal.TryParse(v.ToString(), out var r) ? r : 0m;

    private static DateTime Dt(Dictionary<string, object?> d, string key) =>
        d.TryGetValue(key, out var v) && v != null && DateTime.TryParse(v.ToString(), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var r)
            ? r : DateTime.UtcNow;
}

public static class PromunDefaultMappings
{
    private static readonly Dictionary<Domain.Enums.PromunDataModule, (string Table, string Target, FieldMappingDto[] Fields, bool Cdc)> Catalog = new()
    {
        [Domain.Enums.PromunDataModule.GeneralLedger] = ("GL-Account", "GeneralLedger", [new("AccountCode", "AccountCode", null), new("AccountName", "AccountName", null)], false),
        [Domain.Enums.PromunDataModule.Cashbook] = ("CB-Cashbook", "Cashbook", [new("CashbookCode", "CashbookCode", null), new("Balance", "Balance", null)], false),
        [Domain.Enums.PromunDataModule.Journals] = ("GL-Journal", "Journal", [new("JournalNo", "JournalNumber", null), new("Amount", "Amount", null)], true),
        [Domain.Enums.PromunDataModule.Payments] = ("CB-Payment", "Payment", [new("PaymentNo", "PaymentNumber", null), new("InvoiceNo", "InvoiceNumber", null), new("Amount", "Amount", null), new("PayDate", "PaymentDate", null), new("SupplierName", "VendorName", null)], true),
        [Domain.Enums.PromunDataModule.Receipts] = ("CB-Receipt", "Receipt", [new("ReceiptNo", "ReceiptNumber", null), new("Amount", "Amount", null)], true),
        [Domain.Enums.PromunDataModule.Budgets] = ("BG-Budget", "Budget", [new("BudgetCode", "BudgetCode", null), new("Department", "Department", null), new("Allocated", "AllocatedAmount", null), new("Spent", "SpentAmount", null)], false),
        [Domain.Enums.PromunDataModule.VoteBooks] = ("BG-Vote", "VoteBook", [new("VoteCode", "VoteCode", null), new("Description", "Description", null)], false),
        [Domain.Enums.PromunDataModule.BankReconciliations] = ("CB-Recon", "BankReconciliation", [new("ReconNo", "ReconciliationNumber", null), new("Balance", "Balance", null)], false),
        [Domain.Enums.PromunDataModule.Suppliers] = ("AP-Supplier", "Vendor", [new("SupplierCode", "VendorCode", null), new("SupplierName", "Name", null), new("TaxNo", "TaxNumber", null)], true),
        [Domain.Enums.PromunDataModule.PurchaseRequisitions] = ("PO-Requisition", "PurchaseRequisition", [new("ReqNo", "RequisitionNumber", null), new("Amount", "Amount", null)], false),
        [Domain.Enums.PromunDataModule.Quotations] = ("PO-Quotation", "Quotation", [new("QuoteNo", "QuotationNumber", null), new("Amount", "Amount", null)], false),
        [Domain.Enums.PromunDataModule.PurchaseOrders] = ("PO-Order", "PurchaseOrder", [new("OrderNo", "OrderNumber", null), new("Amount", "Amount", null), new("OrderDate", "OrderDate", null)], false),
        [Domain.Enums.PromunDataModule.GoodsReceivedNotes] = ("PO-GRN", "GoodsReceivedNote", [new("GrnNo", "GrnNumber", null), new("OrderNo", "OrderNumber", null)], false),
        [Domain.Enums.PromunDataModule.Contracts] = ("PO-Contract", "Contract", [new("ContractNo", "ContractNumber", null), new("Amount", "Amount", null)], false),
        [Domain.Enums.PromunDataModule.Employees] = ("PR-Employee", "Employee", [new("EmpNo", "EmployeeNumber", null), new("FirstName", "FirstName", null), new("LastName", "LastName", null), new("BankAccount", "BankAccount", null)], true),
        [Domain.Enums.PromunDataModule.PayrollTransactions] = ("PR-Payroll", "PayrollTransaction", [new("PayrollNo", "PayrollNumber", null), new("Amount", "Amount", null)], true),
        [Domain.Enums.PromunDataModule.Earnings] = ("PR-Earning", "Earning", [new("EarningCode", "EarningCode", null), new("Amount", "Amount", null)], true),
        [Domain.Enums.PromunDataModule.Deductions] = ("PR-Deduction", "Deduction", [new("DeductionCode", "DeductionCode", null), new("Amount", "Amount", null)], true),
        [Domain.Enums.PromunDataModule.BankAccounts] = ("PR-BankAccount", "BankAccount", [new("AccountNo", "AccountNumber", null), new("BankName", "BankName", null)], false),
        [Domain.Enums.PromunDataModule.AssetRegister] = ("FA-Asset", "Asset", [new("AssetCode", "AssetCode", null), new("Description", "Description", null)], false),
        [Domain.Enums.PromunDataModule.AssetMovements] = ("FA-Movement", "AssetMovement", [new("MovementNo", "MovementNumber", null), new("AssetCode", "AssetCode", null)], true),
        [Domain.Enums.PromunDataModule.DepreciationRecords] = ("FA-Depreciation", "Depreciation", [new("AssetCode", "AssetCode", null), new("Amount", "Amount", null)], false),
        [Domain.Enums.PromunDataModule.Users] = ("SY-User", "User", [new("UserId", "UserId", null), new("UserName", "UserName", null)], false),
        [Domain.Enums.PromunDataModule.Roles] = ("SY-Role", "Role", [new("RoleId", "RoleId", null), new("RoleName", "RoleName", null)], false),
        [Domain.Enums.PromunDataModule.Permissions] = ("SY-Permission", "Permission", [new("PermissionId", "PermissionId", null), new("PermissionName", "PermissionName", null)], false),
        [Domain.Enums.PromunDataModule.AuditLogs] = ("SY-AuditLog", "AuditLog", [new("LogId", "LogId", null), new("Action", "Action", null), new("Timestamp", "Timestamp", null)], true),
    };

    public static IReadOnlyList<TableMappingDto> GetDefaults() =>
        Catalog.Select(kv => new TableMappingDto(
            null,
            kv.Key,
            "PUB",
            kv.Value.Table,
            kv.Value.Target,
            kv.Value.Fields,
            "LastModified",
            kv.Value.Cdc,
            true)).ToList();
}
