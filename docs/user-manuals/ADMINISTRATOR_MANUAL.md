# Administrator Manual

## System Administration

### Tenant Management
Super Administrators and Ministry Administrators can create and manage tenants via the Tenants API or admin console. Each tenant has isolated data, branding, and configuration.

### User Management
1. Navigate to **Users** in the admin panel
2. Create users with email, name, and role assignment
3. Enable MFA for privileged accounts
4. Deactivate users instead of deleting for audit compliance

### Role Configuration
11 system roles are pre-seeded. Role-permission mappings can be customized via the database or future admin UI.

### ERP Integration
1. Navigate to **ERP Connections**
2. Create connection with connector type (Sage, SAP, etc.)
3. Configure integration method (Database, API, File)
4. Set schedule (Hourly, Daily, Weekly)
5. Run manual sync or wait for scheduled import

### Analytics Configuration
Run analytics engines individually or schedule via RabbitMQ job queue. Results generate forensic alerts automatically.

### Backup & Recovery
- PostgreSQL: daily pg_dump with 30-day retention
- MinIO: replicate to secondary bucket
- Redis: RDB snapshots

### Monitoring
- Grafana: http://localhost:3000 (admin / Forensic@2026!)
- Prometheus: http://localhost:9090
- API Health: http://localhost:5000/health

### Security Hardening
1. Rotate JWT secret quarterly
2. Enable MFA for all admin roles
3. Configure IP restrictions in appsettings
4. Review audit_logs weekly
5. Apply security patches promptly
