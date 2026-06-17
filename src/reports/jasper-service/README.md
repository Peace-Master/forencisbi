# Jasper Reports Service

Spring Boot microservice using **JasperReports 6.21** for PDF, Excel (XLSX), and CSV export.

## Endpoints

| Method | Path | Description |
|--------|------|-------------|
| GET | `/api/v1/reports/health` | Service health |
| GET | `/api/v1/reports/templates` | List JRXML templates |
| POST | `/api/v1/reports/generate` | Generate report binary |

## Run locally

Requires Java 17+ and Maven:

```bash
cd src/reports/jasper-service
mvn spring-boot:run
```

Service listens on **http://localhost:9002**

## Templates

JRXML templates in `src/main/resources/reports/`:

- `fraud_report.jrxml`
- `audit_report.jrxml`
- `vendor_risk_report.jrxml`
- `budget_report.jrxml`
- `procurement_compliance_report.jrxml`
- `sod_compliance_report.jrxml`
- `payroll_fraud_report.jrxml`
- `executive_dashboard.jrxml`

All templates use a shared tabular layout with tenant branding, column headers, and paginated output.

## Integration

The ASP.NET API (`JasperReportService`) loads tenant data from PostgreSQL/SQLite, sends JSON to this service, and returns the generated file to Flutter clients.

Configure in `appsettings.json`:

```json
"JasperReportService": {
  "BaseUrl": "http://localhost:9002"
}
```

If the Jasper service is unavailable, the API falls back to CSV/text export.
