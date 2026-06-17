# System Architecture

## Overview

The Forensic Data Analytics Platform follows a microservices-oriented architecture with a modular monolith API and dedicated analytics microservice.

## Layers

### Presentation Layer (Flutter)
- Feature-first architecture
- Riverpod state management
- GoRouter navigation
- Responsive Material 3 UI
- Targets: Web, Windows, macOS, Linux, Android, iOS

### Application Layer (ASP.NET Core)
- Clean Architecture with CQRS
- MediatR command/query handlers
- FluentValidation
- AutoMapper DTOs

### Domain Layer
- Entities, enums, interfaces
- Business rules and domain events
- Tenant-scoped multi-tenancy

### Infrastructure Layer
- EF Core + PostgreSQL persistence
- JWT authentication
- Redis caching
- RabbitMQ messaging
- MinIO file storage
- ERP connector engine

### Analytics Layer (Python)
- FastAPI REST service
- 8 forensic analysis engines
- Pandas/NumPy data processing
- Scikit-Learn ML models

## Data Flow

1. ERP connectors import financial data into PostgreSQL warehouse
2. Analytics engines analyze data and return findings
3. API persists alerts and triggers notifications
4. Investigators manage cases through Flutter UI
5. Reports generated via Jasper/PDF/Excel export pipeline

## Deployment Topology

```
                    ┌─────────────┐
                    │   Nginx     │
                    │  (Reverse   │
                    │   Proxy)    │
                    └──────┬──────┘
                           │
              ┌────────────┼────────────┐
              ▼            ▼            ▼
        ┌──────────┐ ┌──────────┐ ┌──────────┐
        │ Flutter  │ │ .NET API │ │Analytics │
        │   Web    │ │  x3 pods │ │  x2 pods │
        └──────────┘ └────┬─────┘ └──────────┘
                            │
              ┌─────────────┼─────────────┐
              ▼             ▼             ▼
        ┌──────────┐ ┌──────────┐ ┌──────────┐
        │PostgreSQL│ │  Redis   │ │  MinIO   │
        └──────────┘ └──────────┘ └──────────┘
```

See DATABASE_ERD.md and SECURITY_ARCHITECTURE.md for detailed specifications.
