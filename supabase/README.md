# Supabase migrations — Forensic Platform

Migrations match the .NET EF Core schema (hybrid SQLite ↔ Supabase sync) plus RLS for direct Supabase/PostgREST access.

## Migration order

| File | Purpose |
|------|---------|
| `20260617120000_extensions_and_app_schema.sql` | Extensions, `app` schema, auth bridge |
| `20260617120100_initial_app_tables.sql` | All application tables (from EF) |
| `20260617120150_auth_link_foreign_keys.sql` | FKs on `app.user_auth_links` |
| `20260617120200_rls_helpers.sql` | Security definer functions + `user_directory` view |
| `20260617120300_rls_policies_and_grants.sql` | RLS + GRANTs |
| `20260617120400_seed_system_roles.sql` | System roles seed |

## Auth model

- **Supabase Auth** (`auth.users`) links to app users via `app.user_auth_links`.
- **JWT custom claims** (optional, from your .NET API): `tenant_id`, `app_user_id`.
- RLS uses tenant isolation + role checks (`SuperAdministrator`, `ReadOnlyUser`, etc.).
- **No `service_role` in policies.** Backend uses the `postgres` DB role (bypasses RLS) for hybrid sync.

## Sensitive data

- `users.PasswordHash`, `MfaSecret`, `RefreshToken` — column REVOKE for `authenticated`; use `user_directory` view.
- `RefreshTokens`, `__EFMigrationsHistory` — no client grants.
- `odbc_connection_profiles` — integration managers only.

## Apply with Supabase CLI

```bash
# 1. Install CLI: https://supabase.com/docs/guides/cli
npm install -g supabase

# 2. Login and link project
supabase login
cd C:\Users\Admin\Documents\forencic
supabase link --project-ref lhjlhekdbgtvpvqcqxmk

# 3. Set PoolerRegion in API appsettings for IPv4, then push migrations
supabase db push

# 4. Verify
supabase db remote commit   # optional: pull remote state
```

Use **Session pooler** connection string from Supabase Dashboard → Connect (IPv4-safe).

After push, set `Supabase:PoolerRegion` in `appsettings.Development.json` and restart the API to enable hybrid cloud sync.

## Regenerate table migration from EF (optional)

```bash
cd src/backend
dotnet ef migrations script --idempotent \
  --project ForensicPlatform.Infrastructure \
  --startup-project ForensicPlatform.API \
  -o ../../supabase/migrations/20260617120100_initial_app_tables.sql
```
