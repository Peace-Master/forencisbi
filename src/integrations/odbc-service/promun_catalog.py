"""Promun ERP default table catalog and warehouse mapping presets."""

PROMUN_MODULES = [
    {"id": "GeneralLedger", "category": "Finance", "label": "General Ledger", "default_table": "GL-Account"},
    {"id": "Cashbook", "category": "Finance", "label": "Cashbook", "default_table": "CB-Cashbook"},
    {"id": "Journals", "category": "Finance", "label": "Journals", "default_table": "GL-Journal"},
    {"id": "Payments", "category": "Finance", "label": "Payments", "default_table": "CB-Payment"},
    {"id": "Receipts", "category": "Finance", "label": "Receipts", "default_table": "CB-Receipt"},
    {"id": "Budgets", "category": "Finance", "label": "Budgets", "default_table": "BG-Budget"},
    {"id": "VoteBooks", "category": "Finance", "label": "Vote Books", "default_table": "BG-Vote"},
    {"id": "BankReconciliations", "category": "Finance", "label": "Bank Reconciliations", "default_table": "CB-Recon"},
    {"id": "Suppliers", "category": "Procurement", "label": "Suppliers", "default_table": "AP-Supplier"},
    {"id": "PurchaseRequisitions", "category": "Procurement", "label": "Purchase Requisitions", "default_table": "PO-Requisition"},
    {"id": "Quotations", "category": "Procurement", "label": "Quotations", "default_table": "PO-Quotation"},
    {"id": "PurchaseOrders", "category": "Procurement", "label": "Purchase Orders", "default_table": "PO-Order"},
    {"id": "GoodsReceivedNotes", "category": "Procurement", "label": "Goods Received Notes", "default_table": "PO-GRN"},
    {"id": "Contracts", "category": "Procurement", "label": "Contracts", "default_table": "PO-Contract"},
    {"id": "Employees", "category": "Payroll", "label": "Employees", "default_table": "PR-Employee"},
    {"id": "PayrollTransactions", "category": "Payroll", "label": "Payroll Transactions", "default_table": "PR-Payroll"},
    {"id": "Earnings", "category": "Payroll", "label": "Earnings", "default_table": "PR-Earning"},
    {"id": "Deductions", "category": "Payroll", "label": "Deductions", "default_table": "PR-Deduction"},
    {"id": "BankAccounts", "category": "Payroll", "label": "Bank Accounts", "default_table": "PR-BankAccount"},
    {"id": "AssetRegister", "category": "Assets", "label": "Asset Register", "default_table": "FA-Asset"},
    {"id": "AssetMovements", "category": "Assets", "label": "Asset Movements", "default_table": "FA-Movement"},
    {"id": "DepreciationRecords", "category": "Assets", "label": "Depreciation Records", "default_table": "FA-Depreciation"},
    {"id": "Users", "category": "Security", "label": "Users", "default_table": "SY-User"},
    {"id": "Roles", "category": "Security", "label": "Roles", "default_table": "SY-Role"},
    {"id": "Permissions", "category": "Security", "label": "Permissions", "default_table": "SY-Permission"},
    {"id": "AuditLogs", "category": "Security", "label": "Audit Logs", "default_table": "SY-AuditLog"},
]

PROMUN_DEFAULT_MAPPINGS = {
    "Payments": {
        "source_table": "CB-Payment",
        "target_entity": "Payment",
        "fields": [
            {"source": "PaymentNo", "target": "PaymentNumber"},
            {"source": "InvoiceNo", "target": "InvoiceNumber"},
            {"source": "Amount", "target": "Amount"},
            {"source": "PayDate", "target": "PaymentDate"},
            {"source": "SupplierName", "target": "VendorName"},
        ],
        "incremental_column": "LastModified",
    },
    "Suppliers": {
        "source_table": "AP-Supplier",
        "target_entity": "Vendor",
        "fields": [
            {"source": "SupplierCode", "target": "VendorCode"},
            {"source": "SupplierName", "target": "Name"},
            {"source": "TaxNo", "target": "TaxNumber"},
        ],
        "incremental_column": "LastModified",
    },
    "Budgets": {
        "source_table": "BG-Budget",
        "target_entity": "Budget",
        "fields": [
            {"source": "BudgetCode", "target": "BudgetCode"},
            {"source": "Department", "target": "Department"},
            {"source": "Allocated", "target": "AllocatedAmount"},
            {"source": "Spent", "target": "SpentAmount"},
        ],
        "incremental_column": "LastModified",
    },
    "Employees": {
        "source_table": "PR-Employee",
        "target_entity": "Employee",
        "fields": [
            {"source": "EmpNo", "target": "EmployeeNumber"},
            {"source": "FirstName", "target": "FirstName"},
            {"source": "LastName", "target": "LastName"},
            {"source": "BankAccount", "target": "BankAccount"},
        ],
        "incremental_column": "LastModified",
    },
    "PurchaseOrders": {
        "source_table": "PO-Order",
        "target_entity": "PurchaseOrder",
        "fields": [
            {"source": "OrderNo", "target": "OrderNumber"},
            {"source": "Amount", "target": "Amount"},
            {"source": "OrderDate", "target": "OrderDate"},
        ],
        "incremental_column": "LastModified",
    },
}
