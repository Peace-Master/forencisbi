# Test import folder — Zimbabwe local government sample data

**Location:** `C:\Users\Admin\Documents\forencic\data\imports`

Each CSV has **110 rows** of realistic Zimbabwean names, vendors, and municipal-style transactions.

## Regenerate data

```bash
python generate_test_data.py
```

## Connect in the app

1. **ERP → Shared Folder** → path above  
2. **Sync** (admin)  
3. Run **Analytics** engines

## Built-in patterns (for testing)

- SoD violations (same initiator/approver)
- Duplicate payments
- Payments to suspended vendors
- Order-splitting POs (~9,200–9,999)
- Budget overruns
- Duplicate employee bank accounts
