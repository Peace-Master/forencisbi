using System.Globalization;
using ForensicPlatform.Application.Common.Interfaces;
using ForensicPlatform.Domain.Entities;
using ForensicPlatform.Domain.Enums;
using ForensicPlatform.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ForensicPlatform.Infrastructure.Persistence.Seed;

public class ThesisDataImporter(
    ApplicationDbContext db,
    IAutoAnalyticsService autoAnalytics,
    ITransactionFlagService transactionFlags,
    IAuditLogService auditLog,
    ILogger<ThesisDataImporter> logger) : IThesisDataImporter
{
    public async Task<ThesisImportResult> ImportAsync(Guid tenantId, string dataDirectory, bool clearExisting = true, CancellationToken cancellationToken = default)
    {
        if (!Directory.Exists(dataDirectory))
            throw new DirectoryNotFoundException($"Thesis data directory not found: {dataDirectory}");

        if (clearExisting)
            await ClearTenantDataAsync(tenantId, cancellationToken);

        var vendors = await ImportVendorsAsync(tenantId, Path.Combine(dataDirectory, "vendors.csv"), cancellationToken);
        var payments = await ImportPaymentsAsync(tenantId, Path.Combine(dataDirectory, "payments.csv"), cancellationToken);
        var orders = await ImportPurchaseOrdersAsync(tenantId, Path.Combine(dataDirectory, "purchase_orders.csv"), vendors, cancellationToken);
        var budgets = await ImportBudgetsAsync(tenantId, Path.Combine(dataDirectory, "budgets.csv"), cancellationToken);
        var employees = await ImportEmployeesAsync(tenantId, Path.Combine(dataDirectory, "employees.csv"), cancellationToken);

        await db.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Thesis data imported for tenant {TenantId}: {Payments} payments, {Vendors} vendors, {Orders} POs, {Budgets} budgets, {Employees} employees",
            tenantId, payments, vendors.Count, orders, budgets, employees);

        var analytics = await autoAnalytics.RunAllEnginesAsync(tenantId, cancellationToken);
        var flagged = await transactionFlags.ScanImportedPaymentsAsync(
            tenantId, TransactionFlagSource.ImportScan, notifyLive: true, cancellationToken: cancellationToken);
        await transactionFlags.SyncFlagsFromAlertsAsync(tenantId, cancellationToken);

        await auditLog.LogAsync(
            tenantId,
            null,
            "ThesisDataImported",
            "PaymentBatch",
            null,
            newValues: System.Text.Json.JsonSerializer.Serialize(new { payments, flagged, analytics.TotalFindings }),
            cancellationToken: cancellationToken);

        return new ThesisImportResult(payments, vendors.Count, orders, budgets, employees, analytics);
    }

    private async Task ClearTenantDataAsync(Guid tenantId, CancellationToken cancellationToken)
    {
        await db.Payments.Where(p => p.TenantId == tenantId).ExecuteDeleteAsync(cancellationToken);
        await db.PurchaseOrders.Where(p => p.TenantId == tenantId).ExecuteDeleteAsync(cancellationToken);
        await db.Budgets.Where(b => b.TenantId == tenantId).ExecuteDeleteAsync(cancellationToken);
        await db.Employees.Where(e => e.TenantId == tenantId).ExecuteDeleteAsync(cancellationToken);
        await db.Vendors.Where(v => v.TenantId == tenantId).ExecuteDeleteAsync(cancellationToken);
    }

    private async Task<Dictionary<string, Vendor>> ImportVendorsAsync(Guid tenantId, string path, CancellationToken cancellationToken)
    {
        var map = new Dictionary<string, Vendor>(StringComparer.OrdinalIgnoreCase);
        if (!File.Exists(path)) return map;

        foreach (var row in ReadCsv(path).Skip(1))
        {
            if (row.Length < 2) continue;
            var vendor = new Vendor
            {
                TenantId = tenantId,
                VendorCode = row[0].Trim(),
                Name = row[1].Trim(),
                TaxNumber = row.Length > 2 ? NullIfEmpty(row[2]) : null,
                IsBlacklisted = ParseBool(row, 3),
                IsSuspended = ParseBool(row, 4),
                IsRelatedParty = ParseBool(row, 5)
            };
            db.Vendors.Add(vendor);
            map[vendor.VendorCode] = vendor;
        }

        await db.SaveChangesAsync(cancellationToken);
        return map;
    }

    private async Task<int> ImportPaymentsAsync(Guid tenantId, string path, CancellationToken cancellationToken)
    {
        if (!File.Exists(path)) return 0;
        var count = 0;

        foreach (var row in ReadCsv(path).Skip(1))
        {
            if (row.Length < 5) continue;
            db.Payments.Add(new Payment
            {
                TenantId = tenantId,
                PaymentNumber = row[0].Trim(),
                InvoiceNumber = row[1].Trim(),
                Amount = ParseDecimal(row[2]),
                PaymentDate = ParseDate(row[3]),
                VendorName = row[4].Trim(),
                Department = row.Length > 6 ? NullIfEmpty(row[6]) : null,
                InitiatedBy = row.Length > 7 ? NullIfEmpty(row[7]) : null,
                ApprovedBy = row.Length > 8 ? NullIfEmpty(row[8]) : null,
                Currency = row.Length > 9 ? NullIfEmpty(row[9]) ?? "USD" : "USD",
                Description = row.Length > 5 ? NullIfEmpty(row[5]) : null,
                SourceSystem = "ThesisCSV"
            });
            count++;
        }

        return count;
    }

    private async Task<int> ImportPurchaseOrdersAsync(
        Guid tenantId, string path, Dictionary<string, Vendor> vendors, CancellationToken cancellationToken)
    {
        if (!File.Exists(path)) return 0;
        var count = 0;

        foreach (var row in ReadCsv(path).Skip(1))
        {
            if (row.Length < 4) continue;
            var vendorName = row[1].Trim();
            var vendor = vendors.Values.FirstOrDefault(v => v.Name.Equals(vendorName, StringComparison.OrdinalIgnoreCase));
            db.PurchaseOrders.Add(new PurchaseOrder
            {
                TenantId = tenantId,
                OrderNumber = row[0].Trim(),
                VendorId = vendor?.Id,
                Amount = ParseDecimal(row[2]),
                OrderDate = ParseDate(row[3]),
                Department = row.Length > 4 ? NullIfEmpty(row[4]) : null,
                RequestedBy = row.Length > 5 ? NullIfEmpty(row[5]) : null,
                ApprovedBy = row.Length > 6 ? NullIfEmpty(row[6]) : null,
                ApprovalThreshold = 10000,
                Status = "Approved"
            });
            count++;
        }

        return count;
    }

    private async Task<int> ImportBudgetsAsync(Guid tenantId, string path, CancellationToken cancellationToken)
    {
        if (!File.Exists(path)) return 0;
        var count = 0;

        foreach (var row in ReadCsv(path).Skip(1))
        {
            if (row.Length < 6) continue;
            db.Budgets.Add(new Budget
            {
                TenantId = tenantId,
                BudgetCode = row[0].Trim(),
                Department = row[1].Trim(),
                FiscalYear = row[2].Trim(),
                AllocatedAmount = ParseDecimal(row[3]),
                SpentAmount = ParseDecimal(row[4]),
                CommittedAmount = ParseDecimal(row[5])
            });
            count++;
        }

        return count;
    }

    private async Task<int> ImportEmployeesAsync(Guid tenantId, string path, CancellationToken cancellationToken)
    {
        if (!File.Exists(path)) return 0;
        var count = 0;

        foreach (var row in ReadCsv(path).Skip(1))
        {
            if (row.Length < 7) continue;
            db.Employees.Add(new Employee
            {
                TenantId = tenantId,
                EmployeeNumber = row[0].Trim(),
                FirstName = row[1].Trim(),
                LastName = row[2].Trim(),
                NationalId = NullIfEmpty(row[3]),
                BankAccount = NullIfEmpty(row[4]),
                Salary = ParseDecimal(row[5]),
                IsActive = ParseBool(row, 6),
                Department = row.Length > 7 ? NullIfEmpty(row[7]) : null
            });
            count++;
        }

        return count;
    }

    private static IEnumerable<string[]> ReadCsv(string path) =>
        File.ReadAllLines(path).Select(line => line.Split(','));

    private static decimal ParseDecimal(string value) =>
        decimal.Parse(value.Trim(), CultureInfo.InvariantCulture);

    private static DateTime ParseDate(string value) =>
        DateTime.Parse(value.Trim(), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);

    private static bool ParseBool(string[] row, int index) =>
        row.Length > index && bool.TryParse(row[index].Trim(), out var result) && result;

    private static string? NullIfEmpty(string value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
