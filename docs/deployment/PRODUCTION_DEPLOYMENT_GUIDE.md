# Production Deployment Guide

## Option 1: Docker Compose (Recommended for POC/Small Deployments)

```bash
cd deploy/docker
docker compose up -d
```

Services started:
- PostgreSQL (5432)
- Redis (6379)
- RabbitMQ (5672, management 15672)
- MinIO (9000, console 9001)
- Analytics (8000)
- API (5000)
- Prometheus (9090)
- Grafana (3000)

## Option 2: Kubernetes (Production)

```bash
kubectl create namespace forensic-platform
kubectl create secret generic forensic-secrets \
  --from-literal=database-url="Host=postgres;..." \
  --from-literal=jwt-secret="your-secret-key" \
  -n forensic-platform
kubectl apply -f deploy/kubernetes/
```

## Option 3: On-Premise Manual

1. Install PostgreSQL 16, Redis 7, RabbitMQ
2. Create database: `forensic_platform`
3. Run migrations: `dotnet ef database update`
4. Configure `appsettings.Production.json`
5. Deploy API as Windows Service or systemd unit
6. Deploy analytics: `uvicorn main:app --host 0.0.0.0 --port 8000`
7. Build Flutter web: `flutter build web` → serve via Nginx

## Environment Variables

| Variable | Description |
|----------|-------------|
| ConnectionStrings__DefaultConnection | PostgreSQL connection |
| ConnectionStrings__Redis | Redis connection |
| Jwt__Secret | JWT signing key (min 32 chars) |
| AnalyticsService__BaseUrl | Python service URL |

## Post-Deployment Checklist

- [ ] Change default admin password
- [ ] Configure TLS certificates
- [ ] Set up backup schedule for PostgreSQL
- [ ] Configure SMTP for email alerts
- [ ] Configure SMS/WhatsApp gateway
- [ ] Import ERP connections
- [ ] Run initial analytics scan
- [ ] Configure Grafana dashboards
