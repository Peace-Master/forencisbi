# Security Architecture

## Authentication
- JWT access tokens (60 min default)
- Refresh tokens (7 days, rotation on use)
- OAuth2/OIDC ready (Azure AD integration point)
- Active Directory LDAP connector (Infrastructure layer)

## Authorization
- Role-Based Access Control (RBAC)
- 11 predefined system roles
- Permission-based module access
- Tenant-scoped data isolation

## Data Protection
- TLS 1.3 in transit (Nginx/API gateway)
- AES-256 encryption at rest (PostgreSQL TDE / disk encryption)
- Password hashing: BCrypt
- Sensitive config via environment variables/secrets

## Audit & Compliance
- Complete audit trail (audit_logs table)
- ISO 27001 control mapping
- GDPR data minimization and right-to-erasure support
- Public Finance Management Act alignment

## Network Security
- IP restriction middleware (configurable)
- CORS policy for approved origins
- Rate limiting (recommended at gateway)
- Device/session management via refresh token tracking

## Monitoring
- Prometheus metrics collection
- Grafana dashboards
- Serilog structured logging
- Health check endpoints
