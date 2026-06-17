# Forensic Platform - PostgreSQL Schema

## Core Tables

| Table | Description |
|-------|-------------|
| tenants | Multi-tenant organizations with branding |
| users | Application users with MFA support |
| roles | System roles (11 predefined) |
| user_roles | User-role assignments |
| permissions | RBAC permissions |
| role_permissions | Role-permission mappings |
| refresh_tokens | JWT refresh token store |

## Data Warehouse

| Table | Description |
|-------|-------------|
| payments | Payment transactions |
| vendors | Supplier master data |
| purchase_orders | Procurement orders |
| budgets | Budget allocations and spending |
| employees | Employee master |
| payroll_records | Payroll transactions |

## Forensic & Investigation

| Table | Description |
|-------|-------------|
| forensic_alerts | Analytics-generated alerts |
| investigation_cases | Investigation case management |
| case_notes | Case investigation notes |
| case_attachments | Evidence file references |
| analytics_runs | Engine execution history |

## Integration & Audit

| Table | Description |
|-------|-------------|
| erp_connections | ERP connector configurations |
| import_jobs | Data import job history |
| audit_logs | Complete audit trail |

## ERD Relationships

```
tenants 1──* users
tenants 1──* payments
tenants 1──* vendors
tenants 1──* forensic_alerts
tenants 1──* investigation_cases
vendors 1──* payments
vendors 1──* purchase_orders
employees 1──* payroll_records
investigation_cases 1──* case_notes
investigation_cases 1──* case_attachments
investigation_cases 1──* forensic_alerts
erp_connections 1──* import_jobs
users *──* roles (via user_roles)
roles *──* permissions (via role_permissions)
```

Migrations are managed via EF Core in `ForensicPlatform.Infrastructure/Migrations/`.
