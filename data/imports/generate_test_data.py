"""Generate realistic Zimbabwean test CSV datasets (100+ rows each)."""
import csv
import random
from datetime import date, timedelta
from pathlib import Path

OUT = Path(__file__).parent
random.seed(2026)

FIRST = [
    "Tendai", "Rudo", "Farai", "Chipo", "Brian", "Patience", "Tatenda", "Simbarashe",
    "Kudzai", "Nyasha", "Tinashe", "Blessing", "Panashe", "Tanaka", "Munashe", "Chenai",
    "Tafadzwa", "Rutendo", "Paidamoyo", "Chiedza", "Tapiwa", "Tariro", "Vimbai", "Tsitsi",
    "Netsai", "Rumbidzai", "Makanaka", "Anesu", "Tawananyasha", "Mitchell", "Takudzwa",
    "Nothando", "Sibongile", "Thandeka", "Nomathemba", "Bongani", "Sipho", "Thulani",
    "Mthokozisi", "Sabelo", "Jabulani", "Themba", "Zodwa", "Nokuthula", "Priscilla",
    "Grace", "Elizabeth", "Joseph", "John", "Peter", "Paul", "Samuel", "David", "Michael",
]

LAST = [
    "Moyo", "Ndlovu", "Sibanda", "Dube", "Mutasa", "Chikwanha", "Ncube", "Mpofu",
    "Khumalo", "Zulu", "Marufu", "Gumbo", "Chiwenga", "Mukamuri", "Mazuru", "Chigwida",
    "Mavhima", "Chirwa", "Mushonga", "Mhlanga", "Sithole", "Nyathi", "Mlilo", "Tshuma",
    "Mapfumo", "Charamba", "Mawere", "Chingono", "Mangwende", "Zvobgo", "Mudzviti",
    "Chidzonga", "Mufandaedza", "Gwatidzo", "Chikomba", "Mushayavanhu", "Mazarura",
]

TOWNS = [
    "Harare", "Bulawayo", "Mutare", "Gweru", "Kwekwe", "Masvingo", "Chitungwiza",
    "Ruwa", "Norton", "Marondera", "Bindura", "Kadoma", "Chegutu", "Chinhoyi",
    "Victoria Falls", "Hwange", "Beitbridge", "Gwanda", "Zvishavane", "Redcliff",
]

DEPARTMENTS = [
    "Procurement", "Finance", "Infrastructure", "Health", "Education", "Social Services",
    "Public Works", "Revenue", "Human Resources", "Administration", "Audit", "Legal",
    "Water & Sanitation", "Housing", "Parks & Recreation", "ICT", "Payroll", "Treasury",
]

VENDOR_PREFIX = [
    "Ruwa", "Harare", "Chitungwiza", "Norton", "Marondera", "Goromonzi", "Seke",
    "Epworth", "Mashonaland", "Matabeleland", "Manicaland", "Midlands", "Masvingo",
    "Eastview", "Westgate", "Highfield", "Mbare", "Borrowdale", "Avondale", "Greendale",
]

VENDOR_SUFFIX = [
    "Civil Supplies (Pvt) Ltd", "Trading Company", "Infrastructure Contractors",
    "Bulk Procurement Agency", "Road Maintenance Services", "General Merchants",
    "Office Solutions", "Electrical Contractors", "Plumbing & Hardware", "Fleet Hire",
    "Consulting Group", "Stationery Supplies", "Agricultural Inputs", "Building Materials",
    "Security Services", "Catering Services", "IT Solutions", "Medical Supplies",
]

SUSPENDED = [
    "Suspended Vendor - QuickBuild Ltd", "Suspended Vendor - Apex Consultancy",
    "Suspended Vendor - Delta Stationery", "Suspended Vendor - Prime Logistics",
    "Suspended Vendor - Urban Fleet Hire", "Suspended Vendor - Sunrise Catering",
]


def zim_name():
    return f"{random.choice(FIRST)} {random.choice(LAST)}"


def zim_vendor(i: int, suspended=False, related=False):
    if suspended:
        return random.choice(SUSPENDED)
    prefix = random.choice(VENDOR_PREFIX)
    suffix = random.choice(VENDOR_SUFFIX)
    return f"{prefix} {suffix}"


def write_vendors(n=110):
    rows = []
    used_names = set()
    fixed = [
        "Ruwa Civil Supplies (Pvt) Ltd",
        "Ruwa Road Maintenance Services",
        "Mashonaland Infrastructure Contractors",
        "Eastview Trading Company",
        "Chitungwiza Bulk Procurement Agency",
        "Goromonzi Rural Supplies",
        "Harare General Merchants",
        "Bulawayo Electrical Contractors",
        "Mutare Medical Supplies",
        "Gweru Fleet Hire (Pvt) Ltd",
    ]
    for i, name in enumerate(fixed, start=1):
        used_names.add(name)
        rows.append({
            "VendorCode": f"V-ZW-{i:04d}",
            "Name": name,
            "TaxNumber": f"100{random.randint(1000000, 9999999)}",
            "IsBlacklisted": "False",
            "IsSuspended": "False",
            "IsRelatedParty": "True" if name == "Eastview Trading Company" else "False",
            "TotalSpend": round(random.uniform(150000, 3500000), 2),
        })
    for j, name in enumerate(SUSPENDED):
        code = len(rows) + 1
        rows.append({
            "VendorCode": f"V-ZW-{code:04d}",
            "Name": name,
            "TaxNumber": f"100{random.randint(1000000, 9999999)}",
            "IsBlacklisted": "False",
            "IsSuspended": "True",
            "IsRelatedParty": "False",
            "TotalSpend": round(random.uniform(15000, 85000), 2),
        })
    while len(rows) < n:
        while True:
            name = zim_vendor(len(rows))
            if name not in used_names:
                used_names.add(name)
                break
        code = len(rows) + 1
        rows.append({
            "VendorCode": f"V-ZW-{code:04d}",
            "Name": name,
            "TaxNumber": f"100{random.randint(1000000, 9999999)}",
            "IsBlacklisted": "True" if code == n else "False",
            "IsSuspended": "False",
            "IsRelatedParty": "True" if code in (15, 28, 42, 55) else "False",
            "TotalSpend": round(random.uniform(15000, 2500000), 2),
        })
    _save("vendors.csv", rows, rows[0].keys())


def write_employees(n=110):
    rows = []
    dup_account = "ACC-ZW-7722110099"
    dup_count = 0
    for i in range(1, n + 1):
        fn = random.choice(FIRST)
        ln = random.choice(LAST)
        active = "False" if i in (23, 47, 88) else "True"
        if dup_count < 4 and i <= 10:
            bank = dup_account
            dup_count += 1
        else:
            bank = f"ACC-ZW-{random.randint(1000000000, 9999999999)}"
        rows.append({
            "EmployeeNumber": f"E-ZW-{i:04d}",
            "FirstName": fn,
            "LastName": ln,
            "NationalId": f"{random.randint(50, 99)}-{random.randint(100000, 999999)}{random.choice('ABCDEF')}{random.randint(10, 99)}",
            "BankAccount": bank,
            "Salary": round(random.uniform(2800, 8500), 2),
            "IsActive": active,
            "Department": random.choice(DEPARTMENTS),
        })
    _save("employees.csv", rows, rows[0].keys())


def write_budgets(n=110):
    rows = []
    years = ["2024", "2025", "2026"]
    i = 0
    while len(rows) < n:
        for dept in DEPARTMENTS:
            for yr in years:
                if len(rows) >= n:
                    break
                i += 1
                allocated = round(random.uniform(200000, 8000000), 2)
                spent = round(allocated * random.uniform(0.55, 1.18), 2)
                committed = round(max(0, allocated - spent) * random.uniform(0.05, 0.35), 2)
                rows.append({
                    "BudgetCode": f"BG-ZW-{dept[:4].upper()}-{yr}-{i:03d}",
                    "Department": dept,
                    "FiscalYear": yr,
                    "AllocatedAmount": allocated,
                    "SpentAmount": spent,
                    "CommittedAmount": committed,
                })
    _save("budgets.csv", rows, rows[0].keys())


def load_vendor_names():
    with open(OUT / "vendors.csv", encoding="utf-8") as f:
        return [r["Name"] for r in csv.DictReader(f) if not r["Name"].startswith("Suspended")]


def zim_username():
    return zim_name().replace(" ", "_").lower()


def write_purchase_orders(n=110, vendor_names=None):
    rows = []
    split_vendor = "Ruwa Road Maintenance Services"
    if split_vendor not in vendor_names:
        vendor_names = [split_vendor] + list(vendor_names)

    start = date(2024, 1, 1)
    for i in range(1, n + 1):
        if i <= 18:
            vendor = split_vendor
            amount = round(random.uniform(9200, 9999), 2)
        else:
            vendor = random.choice(vendor_names)
            amount = round(random.uniform(1200, 85000), 2)
        d = start + timedelta(days=random.randint(0, 730))
        req = zim_username()[:24]
        appr = zim_username()[:24]
        rows.append({
            "OrderNumber": f"PO-ZW-{i:05d}",
            "VendorName": vendor,
            "Amount": amount,
            "OrderDate": d.isoformat(),
            "Department": random.choice(DEPARTMENTS),
            "RequestedBy": req,
            "ApprovedBy": appr,
        })
    _save("purchase_orders.csv", rows, rows[0].keys())


def write_payments(n=110, vendor_names=None):
    rows = []
    start = date(2024, 1, 1)
    sod_user = "tendai_moyo_sod"
    dup_inv = "INV-ZW-DUP-2026"

    for i in range(1, n + 1):
        vendor = random.choice(vendor_names)
        if i <= 8:
            suspended = [v for v in vendor_names if "Suspended" in v]
            vendor = random.choice(suspended) if suspended else random.choice(vendor_names)
        d = start + timedelta(days=random.randint(0, 730))
        amount = round(random.uniform(800, 120000), 2)

        if 9 <= i <= 16:
            initiated = sod_user
            approved = sod_user
        elif i in (17, 18):
            initiated = "proc_clerk1"
            approved = "proc_mgr1"
            amount = 12500.00
        else:
            initiated = zim_username()[:22]
            approved = zim_username()[:22]

        inv = dup_inv if i in (17, 18) else f"INV-ZW-{i:05d}"
        rows.append({
            "PaymentNumber": f"PAY-ZW-{i:05d}",
            "InvoiceNumber": inv,
            "Amount": amount,
            "PaymentDate": d.isoformat(),
            "VendorName": vendor,
            "Description": random.choice([
                "Goods and services", "Road maintenance", "Office supplies", "Medical consumables",
                "School furniture", "Water pipe fittings", "ICT equipment", "Consultancy fees",
                "Fuel and lubricants", "Civil works", "Stationery", "Cleaning materials",
                "Agricultural inputs", "Building materials", "Security services",
            ]),
            "Department": random.choice(DEPARTMENTS),
            "InitiatedBy": initiated,
            "ApprovedBy": approved,
            "Currency": random.choice(["USD", "USD", "USD", "ZiG"]),
        })
    _save("payments.csv", rows, rows[0].keys())


def _save(name, rows, fieldnames):
    path = OUT / name
    tmp = OUT / f".{name}.tmp"
    with open(tmp, "w", newline="", encoding="utf-8") as f:
        w = csv.DictWriter(f, fieldnames=fieldnames)
        w.writeheader()
        w.writerows(rows)
    if path.exists():
        path.unlink()
    tmp.replace(path)


def main():
    write_vendors(110)
    write_employees(110)
    write_budgets(110)
    vendor_names = load_vendor_names()
    write_purchase_orders(110, vendor_names)
    write_payments(110, vendor_names)
    print("Generated 110-row CSV files in", OUT)


if __name__ == "__main__":
    main()
