"""Generate CSV datasets aligned with Chikoo H240776N thesis pilot results (Ruwa Local Board 2020-2025)."""

from __future__ import annotations

import csv
import random
from datetime import date, timedelta
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1] / "data" / "thesis"
random.seed(240776)

COUNCILS = ["Ruwa Local Board", "Chitungwiza Municipality", "Norton Town Council", "Goromonzi RDC"]
THRESHOLD_LOW = 10_000
THRESHOLD_HIGH = 50_000


def write_csv(name: str, headers: list[str], rows: list[list]) -> None:
    path = ROOT / name
    path.parent.mkdir(parents=True, exist_ok=True)
    with path.open("w", newline="", encoding="utf-8") as f:
        writer = csv.writer(f)
        writer.writerow(headers)
        writer.writerows(rows)
    print(f"Wrote {path} ({len(rows)} rows)")


def natural_amount() -> float:
    """Benford-friendly amounts for baseline transactions."""
    first = random.choices([1, 2, 3, 4, 5, 6, 7, 8, 9], weights=[30, 18, 12, 9, 8, 7, 6, 5, 5])[0]
    rest = random.randint(0, 9999)
    return round(first * 10_000 + rest + random.random(), 2)


def threshold_amount(high: bool = False) -> float:
    base = THRESHOLD_HIGH if high else THRESHOLD_LOW
    return round(base - random.randint(1, 250), 2)


def main() -> None:
    vendors = [
        ["V-RUW-001", "Ruwa Civil Supplies (Pvt) Ltd", "1000123456", "False", "False", "False", 4_850_000],
        ["V-RUW-002", "Mashonaland Infrastructure Contractors", "1000234567", "False", "False", "False", 3_920_000],
        ["V-RUW-003", "Eastview Trading Company", "1000345678", "False", "False", "True", 2_410_000],
        ["V-CTG-004", "Chitungwiza Bulk Procurement Agency", "1000456789", "False", "False", "False", 1_780_000],
        ["V-NRT-005", "Norton Road Maintenance Services", "1000567890", "False", "False", "False", 980_000],
        ["V-GRZ-006", "Goromonzi Rural Supplies", "1000678901", "False", "False", "False", 620_000],
        ["V-SUS-101", "Suspended Vendor - QuickBuild Ltd", "1000789012", "False", "True", "False", 145_000],
        ["V-SUS-102", "Suspended Vendor - Apex Consultancy", "1000890123", "False", "True", "False", 118_000],
        ["V-SUS-103", "Suspended Vendor - Delta Stationery", "1000901234", "False", "True", "False", 96_000],
        ["V-SUS-104", "Suspended Vendor - Prime Logistics", "1001012345", "False", "True", "False", 88_000],
        ["V-SUS-105", "Suspended Vendor - Urban Fleet Hire", "1001123456", "False", "True", "False", 74_000],
        ["V-SUS-106", "Suspended Vendor - Sunrise Catering", "1001234567", "False", "True", "False", 52_000],
        ["V-SUS-107", "Suspended Vendor - Metro Electricals", "1001345678", "False", "True", "False", 41_000],
        ["V-REG-201", "Harare General Merchants", "1001456789", "False", "False", "False", 310_000],
        ["V-REG-202", "Seke Water Services Cooperative", "1001567890", "False", "False", "False", 275_000],
    ]
    write_csv(
        "vendors.csv",
        ["VendorCode", "Name", "TaxNumber", "IsBlacklisted", "IsSuspended", "IsRelatedParty", "TotalSpend"],
        vendors,
    )

    vendor_names = {v[0]: v[1] for v in vendors}
    suspended = [v[1] for v in vendors if v[4] == "True"]

    payments: list[list] = []
    start = date(2020, 1, 1)
    pay_counter = 1

    def add_payment(
        invoice: str,
        amount: float,
        vendor_code: str,
        council: str,
        initiated: str,
        approved: str,
        dept: str = "Procurement",
        days_offset: int | None = None,
    ) -> None:
        nonlocal pay_counter
        d = start + timedelta(days=days_offset if days_offset is not None else random.randint(0, 1825))
        payments.append([
            f"PAY-{pay_counter:05d}",
            invoice,
            f"{amount:.2f}",
            d.isoformat(),
            vendor_names[vendor_code],
            council,
            dept,
            initiated,
            approved,
            "ZiG" if d.year >= 2024 else "USD",
        ])
        pay_counter += 1

    # Baseline natural transactions (~120) for Benford analysis
    for i in range(120):
        add_payment(
            f"INV-BASE-{1000 + i}",
            natural_amount(),
            random.choice(list(vendor_names.keys())[:6]),
            random.choice(COUNCILS),
            f"clerk{random.randint(1, 5)}",
            f"manager{random.randint(1, 4)}",
        )

    # Order-splitting cluster below ZWL/USD 10,000 threshold (thesis: 9,000-9,999)
    split_vendor = "V-RUW-001"
    for i in range(24):
        add_payment(
            f"INV-SPLIT10-{200 + i}",
            threshold_amount(False),
            split_vendor,
            "Ruwa Local Board",
            "proc_clerk1",
            "fin_director",
            "Procurement",
            400 + i * 7,
        )

    # Order-splitting cluster below 50,000 threshold (thesis: 49,000-49,999)
    for i in range(18):
        add_payment(
            f"INV-SPLIT50-{300 + i}",
            threshold_amount(True),
            "V-RUW-002",
            "Ruwa Local Board",
            "proc_clerk2",
            "fin_director",
            "Infrastructure",
            600 + i * 9,
        )

    # 31 duplicate / near-duplicate payment pairs (thesis Table 4.4)
    for i in range(31):
        inv = f"INV-DUP-{400 + i}"
        amt = round(12500 + i * 137.5, 2)
        vendor = random.choice(["V-CTG-004", "V-NRT-005", "V-RUW-003"])
        council = "Chitungwiza Municipality" if vendor.startswith("V-CTG") else "Norton Town Council"
        add_payment(inv, amt, vendor, council, "pay_clerk3", "audit_mgr1", "Finance", 900 + i)
        add_payment(inv, amt, vendor, council, "pay_clerk3", "audit_mgr1", "Finance", 905 + i)

    # 58 SoD failures - same user initiated and approved (thesis Table 4.4)
    for i in range(58):
        user = f"override_user{(i % 6) + 1}"
        add_payment(
            f"INV-SOD-{500 + i}",
            round(8200 + i * 95.3, 2),
            random.choice(["V-RUW-001", "V-RUW-002", "V-GRZ-006"]),
            "Ruwa Local Board",
            user,
            user,
            "Expenditure",
            1100 + i * 3,
        )

    # 7 suspended vendors with active payments (thesis Table 4.4)
    for i, name in enumerate(suspended):
        add_payment(
            f"INV-SUSP-{600 + i}",
            round(41000 + i * 2500, 2),
            [v[0] for v in vendors if v[1] == name][0],
            "Ruwa Local Board",
            "proc_clerk4",
            "fin_director",
            "Procurement",
            1300 + i * 2,
        )

    # 12 additional suspicious quarter-end transactions (thesis: ZiG 340,000 combined)
    suspicious_amounts = [28500, 31200, 29800, 27600, 30100, 28900, 31500, 29200, 30800, 28100, 29900, 29400]
    for i, amt in enumerate(suspicious_amounts):
        add_payment(
            f"INV-QEND-{700 + i}",
            float(amt),
            "V-RUW-003",
            "Ruwa Local Board",
            "quarter_clerk",
            "fin_director",
            "Capital Projects",
            1500 + i * 30,
        )

    write_csv(
        "payments.csv",
        ["PaymentNumber", "InvoiceNumber", "Amount", "PaymentDate", "VendorName", "Council", "Department", "InitiatedBy", "ApprovedBy", "Currency"],
        payments,
    )

    purchase_orders: list[list] = []
    po_num = 1
    for i in range(4):
        for j in range(4):
            purchase_orders.append([
                f"PO-{po_num:04d}",
                vendor_names["V-NRT-005"],
                f"{9800 + j * 35:.2f}",
                (date(2023, 3, 1) + timedelta(days=i * 12 + j)).isoformat(),
                "Procurement",
                "norton_req1",
                "norton_appr1",
            ])
            po_num += 1

    write_csv(
        "purchase_orders.csv",
        ["OrderNumber", "VendorName", "Amount", "OrderDate", "Department", "RequestedBy", "ApprovedBy"],
        purchase_orders,
    )

    budgets = [
        ["BG-RUW-PROC", "Procurement", "2025", "2500000", "2680000", "420000"],
        ["BG-RUW-INFRA", "Infrastructure", "2025", "4200000", "3950000", "350000"],
        ["BG-RUW-FIN", "Finance", "2025", "1800000", "1620000", "90000"],
        ["BG-CTG-PROC", "Procurement", "2025", "5100000", "4980000", "280000"],
        ["BG-NRT-OPS", "Operations", "2025", "1200000", "1180000", "45000"],
        ["BG-GRZ-PAY", "Payroll", "2025", "980000", "1120000", "60000"],
    ]
    write_csv(
        "budgets.csv",
        ["BudgetCode", "Department", "FiscalYear", "AllocatedAmount", "SpentAmount", "CommittedAmount"],
        budgets,
    )

    employees = [
        ["E-GRZ-001", "Tendai", "Moyo", "63-123456A12", "ACC-8834521901", "4200", "True", "Finance"],
        ["E-GRZ-002", "Rudo", "Chikwanha", "63-234567B23", "ACC-8834521901", "4150", "True", "Finance"],
        ["E-GRZ-003", "Ghost", "Worker", "63-999999Z99", "ACC-7744112200", "3800", "False", "Public Works"],
        ["E-GRZ-004", "Farai", "Ndlovu", "63-345678C34", "ACC-5522119988", "5100", "True", "Administration"],
        ["E-RUW-005", "Chipo", "Sibanda", "63-456789D45", "ACC-6611334455", "4800", "True", "Procurement"],
        ["E-RUW-006", "Brian", "Mutasa", "63-567890E56", "ACC-7722445566", "4950", "True", "Infrastructure"],
        ["E-CTG-007", "Patience", "Dube", "63-678901F67", "ACC-8833556677", "5025", "True", "Revenue"],
        ["E-NRT-008", "Tinashe", "Makoni", "63-789012G78", "ACC-9944667788", "4600", "True", "Operations"],
    ]
    write_csv(
        "employees.csv",
        ["EmployeeNumber", "FirstName", "LastName", "NationalId", "BankAccount", "Salary", "IsActive", "Department"],
        employees,
    )

    user_roles = [
        ["override_user1", "PaymentInitiator", "PaymentApprover"],
        ["override_user2", "PaymentInitiator", "PaymentApprover"],
        ["mjones", "PurchaseRequester", "PurchaseApprover"],
        ["fin_director", "PayrollProcessor", "PayrollApprover"],
    ]
    write_csv("user_roles.csv", ["UserName", "RoleA", "RoleB"], user_roles)

    print(f"\nTotal payments generated: {len(payments)}")
    print("Import with: POST /api/v1/data/import/thesis or scripts/import_thesis_data.ps1")


if __name__ == "__main__":
    main()
