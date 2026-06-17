# Forensic Data Analytics & Expenditure Oversight Platform

Enterprise-grade multi-tenant platform for local authorities, municipalities, government agencies, and public sector institutions.

## Architecture

```
┌─────────────────┐     ┌──────────────────┐     ┌─────────────────┐
│  Flutter Client │────▶│  ASP.NET Core 9  │────▶│   PostgreSQL    │
│ Web/Desktop/Mobile    │  API (CQRS)      │     │   Data Warehouse│
└─────────────────┘     └────────┬─────────┘     └─────────────────┘
                                 │
                    ┌────────────┼────────────┐
                    ▼            ▼            ▼
              ┌─────────┐  ┌─────────┐  ┌──────────┐
              │  Redis  │  │RabbitMQ │  │  MinIO   │
              └─────────┘  └─────────┘  └──────────┘
                                 │
                    ┌────────────▼────────────┐
                    │ Python Analytics Service│
                    │ (8 Forensic Engines)    │
                    └─────────────────────────┘
```

## Tech Stack

| Layer | Technology |
|-------|------------|
| Frontend | Flutter (Web, Desktop, Android, iOS), Riverpod, GoRouter, Material 3 |
| Backend | ASP.NET Core 9, Clean Architecture, CQRS/MediatR |
| Database | PostgreSQL 16 |
| Cache | Redis 7 |
| Queue | RabbitMQ |
| Storage | MinIO (S3-compatible) |
| Analytics | Python, FastAPI, Pandas, NumPy, Scikit-Learn |
| Monitoring | Prometheus, Grafana |
| CI/CD | GitHub Actions |

## Quick Start

### Prerequisites
- .NET 9 SDK
- Flutter 3.x
- Python 3.12+
- Docker & Docker Compose (recommended)

### 1. Start Infrastructure

```bash
cd deploy/docker
docker compose up -d postgres redis analytics
```

### 2. Run Backend API

```bash
cd src/backend
dotnet run --project ForensicPlatform.API
```

API: http://localhost:5000 | Swagger: http://localhost:5000/swagger

### 3. Run Analytics Service

```bash
cd src/analytics
pip install -r requirements.txt
python main.py
```

### 4. Run Flutter App

```bash
cd src/frontend/forensic_platform
flutter pub get
flutter run -d chrome --dart-define=API_BASE_URL=http://localhost:5000
```

### Default Credentials
- **Email:** admin@forensic.local
- **Password:** Admin@123456

## Project Structure

```
forencic/
├── src/
│   ├── backend/          # ASP.NET Core 9 API
│   ├── frontend/         # Flutter multi-platform app
│   ├── analytics/        # Python forensic engines
│   ├── integrations/     # ODBC connector (Promun/OpenEdge)
│   └── reports/          # Jasper Reports service
├── deploy/
│   ├── docker/           # Docker Compose
│   └── kubernetes/       # K8s manifests
├── docs/
│   ├── architecture/     # System design
│   ├── deployment/       # Deployment guides
│   └── user-manuals/     # User & admin manuals
└── .github/workflows/    # CI/CD pipelines
```

## Forensic Analytics Engines

1. **Benford's Law** - Number manipulation detection
2. **Duplicate Payment** - Exact and near duplicate detection
3. **Order Splitting** - Threshold avoidance patterns
4. **Vendor Risk** - Concentration, blacklist, related party
5. **Segregation of Duties** - Workflow violations
6. **Payroll Fraud** - Ghost workers, duplicate accounts
7. **Budget Monitoring** - Overruns and unauthorized spending
8. **AI Risk Scoring** - ML-based anomaly detection

## Multi-Tenancy Roles

Super Administrator, Ministry Administrator, Auditor General, Municipality Administrator, Finance Director, Internal Auditor, Procurement Officer, Payroll Officer, Audit Committee Member, Department Manager, Read Only User

## API Endpoints

| Endpoint | Description |
|----------|-------------|
| POST /api/v1/auth/login | Authenticate |
| POST /api/v1/auth/refresh | Refresh token |
| GET /api/v1/dashboard | Role-based dashboard |
| POST /api/v1/analytics/run/{engine} | Run forensic engine |
| GET /api/v1/alerts | List alerts |
| GET/POST /api/v1/investigations | Case management |
| GET /api/v1/payments | Transaction monitoring |
| GET/POST /api/v1/erpconnections | ERP integration |
| POST /api/v1/promun/connections | Configure Promun ODBC connection |
| GET /api/v1/promun/connections/{id}/dashboard | ODBC monitoring dashboard |

## Promun ERP & OpenEdge ODBC Integration

Direct connectivity to live Promun ERP OpenEdge Progress databases via ODBC (no Promun modifications required).

| Service | Port | Description |
|---------|------|-------------|
| ODBC Connector | 9003 | Python FastAPI — OpenEdge/DataDirect ODBC |
| Promun API | 5280 | `/api/v1/promun/*` orchestration, ETL, scheduling |

See [docs/deployment/PROMUN_INTEGRATION.md](docs/deployment/PROMUN_INTEGRATION.md) for setup, security, and all 26 data modules.

**Flutter:** ERP → **Promun Wizard** (configure/test/discover) → **Monitoring Dashboard**

**Dev simulation:** Use `serverName=localhost` to test without an OpenEdge driver installed.


- JWT + Refresh Tokens
- RBAC with 11 system roles
- MFA support (TOTP-ready)
- Audit logging
- Encryption at rest and in transit
- ISO 27001 / GDPR aligned design

## License

Proprietary - Government/Public Sector Use
