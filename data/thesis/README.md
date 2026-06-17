# Thesis Demo Data (Chikoo H240776N)

CSV datasets aligned with the Ruwa Local Board FDA pilot described in the thesis (2020–2025).

## Files

| File | Records | Purpose |
|------|---------|---------|
| `payments.csv` | 301 | Benford analysis, duplicate payments, SoD failures, suspended vendor payments |
| `vendors.csv` | 15 | Vendor concentration, suspended/related-party suppliers |
| `purchase_orders.csv` | 16 | Norton-style order-splitting below approval thresholds |
| `budgets.csv` | 6 | Budget overrun monitoring (Procurement, Payroll) |
| `employees.csv` | 8 | Goromonzi-style payroll fraud (ghost worker, duplicate bank account) |
| `user_roles.csv` | 4 | Reference for conflicting role assignments |

## Download CSV Files

While logged in, use the API:

| Endpoint | Description |
|----------|-------------|
| `GET /api/v1/data/thesis/csv` | List available CSV files |
| `GET /api/v1/data/thesis/csv/{filename}` | Download one file (e.g. `payments.csv`) |
| `GET /api/v1/data/thesis/csv/download-zip` | Download all files as `thesis-demo-data.zip` |

Files on disk: `C:\Users\Admin\Documents\forencic\data\thesis\`

## Expected Analytics Results (Thesis Table 4.4)

After import, **all forensic engines run automatically**. You can also re-run them from **Analytics** in the app:

| Engine | Expected Finding |
|--------|------------------|
| Benford's Law | Digit deviation in procurement amounts near 9,999 / 49,999 thresholds |
| Duplicate Payment | ~31 duplicate/near-duplicate instances |
| Order Splitting | Sub-threshold orders clustered per vendor |
| Vendor Risk | Top 3 vendors ~38% spend; suspended vendors with payments |
| Segregation of Duties | ~58 payments where initiator = approver |
| Payroll Fraud | Duplicate bank account; inactive employee with salary |
| Budget Monitoring | Procurement & Payroll department overruns |

## Import Steps

### Option 1 — API (recommended)

1. Ensure the API is running (`http://localhost:5280`)
2. Log in as `admin@forensic.local` / `Admin@123456`
3. Run:

```powershell
.\scripts\import_thesis_data.ps1
```

Or manually:

```powershell
$login = Invoke-RestMethod -Uri "http://localhost:5280/api/v1/auth/login" -Method POST -ContentType "application/json" -Body '{"email":"admin@forensic.local","password":"Admin@123456"}'
$token = $login.data.accessToken
Invoke-RestMethod -Uri "http://localhost:5280/api/v1/data/import/thesis" -Method POST -Headers @{ Authorization = "Bearer $token" }
```

4. Open **Dashboard** and **Analytics** — findings appear automatically after import.

### Option 2 — Regenerate CSVs

```powershell
python scripts/generate_thesis_csv.py
```

## Councils Represented

- Ruwa Local Board (primary pilot)
- Chitungwiza Municipality
- Norton Town Council
- Goromonzi RDC

## Note on Transaction Volume

The thesis analysed 14,827 Ruwa transactions. This demo set uses **301 representative transactions** with the same fraud patterns embedded. To scale up, re-run `generate_thesis_csv.py` and increase the baseline loop count.
