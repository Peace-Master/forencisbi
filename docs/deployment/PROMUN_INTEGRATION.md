# Promun ERP & OpenEdge Progress ODBC Integration

## Architecture

```
Promun ERP (OpenEdge Progress Database)
        |
OpenEdge / DataDirect ODBC Driver
        |
FDA ODBC Connector Service (Python, port 9003)
        |
ASP.NET Promun Integration Service
        |
Data Mapping Engine + ETL Pipeline
        |
Central Audit Data Warehouse (PostgreSQL)
        |
Forensic Analytics Engine
```

## Components

| Component | Location | Purpose |
|-----------|----------|---------|
| ODBC Connector Service | `src/integrations/odbc-service` | Native ODBC connectivity, schema discovery, extraction |
| Promun Integration Service | `ForensicPlatform.Infrastructure/Integrations/Promun` | Orchestration, ETL, scheduling, credential vault |
| API | `/api/v1/promun/*` | REST endpoints for wizard and monitoring |
| Flutter UI | `features/erp/` | Configuration wizard and monitoring dashboard |

## ODBC Connection Parameters

- Server Name, Database Name, Port (default 9998)
- Username / Password (encrypted at rest via AES vault)
- Driver: OpenEdge, Progress DataDirect, JDBC-ODBC Bridge
- DSN / DSN-less connections
- SSL/TLS, Read-Only mode, Connection pooling

## Promun Data Modules (26)

Finance: General Ledger, Cashbook, Journals, Payments, Receipts, Budgets, Vote Books, Bank Reconciliations

Procurement: Suppliers, Requisitions, Quotations, POs, GRNs, Contracts

Payroll: Employees, Payroll Transactions, Earnings, Deductions, Bank Accounts

Assets: Asset Register, Movements, Depreciation

Security: Users, Roles, Permissions, Audit Logs

## API Endpoints

| Method | Endpoint | Description |
|--------|----------|-------------|
| POST | `/api/v1/promun/connections` | Create Promun connection |
| POST | `/api/v1/promun/connections/{id}/test` | Test connectivity |
| GET | `/api/v1/promun/connections/{id}/discover` | Schema discovery |
| GET | `/api/v1/promun/connections/{id}/tables/{schema}/{table}/preview` | Data preview |
| GET/POST | `/api/v1/promun/connections/{id}/mappings` | Table mapping wizard |
| POST | `/api/v1/promun/connections/{id}/sync` | Run synchronization |
| GET | `/api/v1/promun/connections/{id}/dashboard` | Monitoring dashboard |

## Synchronization Schedules

Real-Time, Every 5 Minutes, Hourly, Daily, Weekly, Manual

Background scheduler runs every minute checking `SyncScheduleConfig.NextRunAt`.

## Local Development

```powershell
# Start ODBC service
cd src/integrations/odbc-service
pip install -r requirements.txt
python main.py

# Use server_name=localhost for simulated Promun tables (no driver required)
```

## Production Deployment

1. Install Progress OpenEdge ODBC driver on ODBC connector host
2. Create read-only database user in Promun
3. Configure `OdbcConnectorService:BaseUrl` in API settings
4. Use Flutter **Promun Wizard** to configure and test connection
5. Monitor via **ODBC Integration Monitor** dashboard

## Security

- Credentials encrypted with AES-256 (Credential Vault)
- Read-only ODBC access enforced by default
- Full audit trail via `AuditLog` entity
- TLS supported via ODBC SSL parameter
- IP restrictions configurable via `AllowedIpRanges`
