-- Enable RLS, revoke anon, grant authenticated, tenant-scoped policies.
-- Backend (.NET API) connects as postgres and bypasses RLS for hybrid sync.

-- ---------------------------------------------------------------------------
-- 1) Lock down anon on all application tables
-- ---------------------------------------------------------------------------
do $$
declare
    t text;
begin
    for t in
        select tablename
        from pg_tables
        where schemaname = 'public'
          and tablename not in ('schema_migrations', 'supabase_migrations')
    loop
        execute format('revoke all on public.%I from anon', t);
    end loop;
end $$;

revoke all on public.user_directory from anon;
grant select on public.user_directory to authenticated;

-- ---------------------------------------------------------------------------
-- 2) Helper to attach standard tenant policies
-- ---------------------------------------------------------------------------
create or replace function app.apply_standard_tenant_policies(p_table regclass, p_tenant_col text default 'TenantId')
returns void
language plpgsql
as $$
declare
    tbl text := p_table::text;
    pol_prefix text := replace(replace(tbl, 'public.', ''), '"', '');
begin
    execute format('alter table %s enable row level security', p_table);

    execute format('drop policy if exists %I on %s', pol_prefix || '_select', p_table);
    execute format(
        'create policy %I on %s for select to authenticated using (app.row_visible("IsDeleted", %I))',
        pol_prefix || '_select', p_table, p_tenant_col
    );

    execute format('drop policy if exists %I on %s', pol_prefix || '_insert', p_table);
    execute format(
        'create policy %I on %s for insert to authenticated with check (app.can_write_tenant_data() and app.tenant_matches(%I) and coalesce("IsDeleted", false) = false)',
        pol_prefix || '_insert', p_table, p_tenant_col
    );

    execute format('drop policy if exists %I on %s', pol_prefix || '_update', p_table);
    execute format(
        'create policy %I on %s for update to authenticated using (app.row_visible("IsDeleted", %I)) with check (app.can_write_tenant_data() and app.tenant_matches(%I))',
        pol_prefix || '_update', p_table, p_tenant_col, p_tenant_col
    );

    execute format('drop policy if exists %I on %s', pol_prefix || '_delete', p_table);
    execute format(
        'create policy %I on %s for delete to authenticated using (app.is_admin() and app.tenant_matches(%I))',
        pol_prefix || '_delete', p_table, p_tenant_col
    );

    execute format('grant select, insert, update, delete on %s to authenticated', p_table);
end;
$$;

-- ---------------------------------------------------------------------------
-- 3) Standard tenant-scoped tables (matches EF hybrid sync)
-- ---------------------------------------------------------------------------
select app.apply_standard_tenant_policies('public."AnalyticsRuns"'::regclass);
select app.apply_standard_tenant_policies('public."Budgets"'::regclass);
select app.apply_standard_tenant_policies('public."Employees"'::regclass);
select app.apply_standard_tenant_policies('public."Vendors"'::regclass);
select app.apply_standard_tenant_policies('public.payments'::regclass);
select app.apply_standard_tenant_policies('public."PurchaseOrders"'::regclass);
select app.apply_standard_tenant_policies('public."PayrollRecords"'::regclass);
select app.apply_standard_tenant_policies('public.forensic_alerts'::regclass);
select app.apply_standard_tenant_policies('public.investigation_cases'::regclass);
select app.apply_standard_tenant_policies('public."CaseNotes"'::regclass);
select app.apply_standard_tenant_policies('public."CaseAttachments"'::regclass);
select app.apply_standard_tenant_policies('public."ImportJobs"'::regclass);
select app.apply_standard_tenant_policies('public.integration_health_snapshots'::regclass);
select app.apply_standard_tenant_policies('public.sync_job_runs'::regclass);
select app.apply_standard_tenant_policies('public."SyncScheduleConfigs"'::regclass);
select app.apply_standard_tenant_policies('public.table_mappings'::regclass);
select app.apply_standard_tenant_policies('public.transaction_flags'::regclass);
select app.apply_standard_tenant_policies('public.pos_transactions'::regclass);
select app.apply_standard_tenant_policies('public.pos_fraud_alerts'::regclass);
select app.apply_standard_tenant_policies('public.pos_cashier_logins'::regclass);
select app.apply_standard_tenant_policies('public.pos_store_settings'::regclass);

-- ERP connections: admins/integration managers only for writes; all tenant users can read
alter table public."ErpConnections" enable row level security;
drop policy if exists ErpConnections_select on public."ErpConnections";
create policy ErpConnections_select on public."ErpConnections"
    for select to authenticated
    using (app.row_visible("IsDeleted", "TenantId"));
drop policy if exists ErpConnections_insert on public."ErpConnections";
create policy ErpConnections_insert on public."ErpConnections"
    for insert to authenticated
    with check (app.can_manage_integrations() and app.tenant_matches("TenantId"));
drop policy if exists ErpConnections_update on public."ErpConnections";
create policy ErpConnections_update on public."ErpConnections"
    for update to authenticated
    using (app.row_visible("IsDeleted", "TenantId"))
    with check (app.can_manage_integrations() and app.tenant_matches("TenantId"));
drop policy if exists ErpConnections_delete on public."ErpConnections";
create policy ErpConnections_delete on public."ErpConnections"
    for delete to authenticated
    using (app.is_admin() and app.tenant_matches("TenantId"));
grant select, insert, update, delete on public."ErpConnections" to authenticated;

-- ODBC profiles contain encrypted credentials — integration managers only
alter table public.odbc_connection_profiles enable row level security;
drop policy if exists odbc_connection_profiles_select on public.odbc_connection_profiles;
create policy odbc_connection_profiles_select on public.odbc_connection_profiles
    for select to authenticated
    using (app.can_manage_integrations() and app.row_visible("IsDeleted", "TenantId"));
drop policy if exists odbc_connection_profiles_write on public.odbc_connection_profiles;
create policy odbc_connection_profiles_write on public.odbc_connection_profiles
    for all to authenticated
    using (app.can_manage_integrations() and app.tenant_matches("TenantId"))
    with check (app.can_manage_integrations() and app.tenant_matches("TenantId"));
grant select, insert, update, delete on public.odbc_connection_profiles to authenticated;

-- Audit logs: read in tenant; append-only for writers; no client delete
alter table public."AuditLogs" enable row level security;
drop policy if exists AuditLogs_select on public."AuditLogs";
create policy AuditLogs_select on public."AuditLogs"
    for select to authenticated
    using (app.row_visible("IsDeleted", "TenantId"));
drop policy if exists AuditLogs_insert on public."AuditLogs";
create policy AuditLogs_insert on public."AuditLogs"
    for insert to authenticated
    with check (app.can_write_tenant_data() and app.tenant_matches("TenantId"));
grant select, insert on public."AuditLogs" to authenticated;

-- Tenants: read own tenant; admins update branding/settings
alter table public.tenants enable row level security;
drop policy if exists tenants_select on public.tenants;
create policy tenants_select on public.tenants
    for select to authenticated
    using (app.row_visible("IsDeleted", "Id") and app.tenant_matches("Id"));
drop policy if exists tenants_update on public.tenants;
create policy tenants_update on public.tenants
    for update to authenticated
    using (app.is_admin() and app.tenant_matches("Id"))
    with check (app.is_admin() and app.tenant_matches("Id"));
grant select, update on public.tenants to authenticated;

-- Users: protect secrets — use user_directory for listings
alter table public.users enable row level security;
drop policy if exists users_select on public.users;
create policy users_select on public.users
    for select to authenticated
    using (
        app.row_visible("IsDeleted", "TenantId")
        and (
            app.can_manage_users()
            or "Id" = app.current_app_user_id()
        )
    );
drop policy if exists users_insert on public.users;
create policy users_insert on public.users
    for insert to authenticated
    with check (app.can_manage_users() and app.tenant_matches("TenantId"));
drop policy if exists users_update on public.users;
create policy users_update on public.users
    for update to authenticated
    using (
        app.row_visible("IsDeleted", "TenantId")
        and (app.can_manage_users() or "Id" = app.current_app_user_id())
    )
    with check (app.tenant_matches("TenantId"));
drop policy if exists users_delete on public.users;
create policy users_delete on public.users
    for delete to authenticated
    using (app.can_manage_users() and app.tenant_matches("TenantId"));

revoke all on public.users from authenticated;
grant select ("Id", "TenantId", "Email", "UserName", "FirstName", "LastName", "PhoneNumber", "IsActive", "MfaEnabled", "LastLoginAt", "CreatedAt", "UpdatedAt", "IsDeleted")
    on public.users to authenticated;
grant insert, update, delete on public.users to authenticated;

-- Global RBAC catalog (no TenantId) — read-only to clients; mutations via backend seed/admin API
alter table public."Roles" enable row level security;
alter table public."Permissions" enable row level security;
alter table public."RolePermissions" enable row level security;
alter table public."UserRoles" enable row level security;

drop policy if exists Roles_select on public."Roles";
create policy Roles_select on public."Roles"
    for select to authenticated using ("IsDeleted" = false);
drop policy if exists Permissions_select on public."Permissions";
create policy Permissions_select on public."Permissions"
    for select to authenticated using ("IsDeleted" = false);
drop policy if exists RolePermissions_select on public."RolePermissions";
create policy RolePermissions_select on public."RolePermissions"
    for select to authenticated using ("IsDeleted" = false);
drop policy if exists UserRoles_select on public."UserRoles";
create policy UserRoles_select on public."UserRoles"
    for select to authenticated
    using (
        "IsDeleted" = false
        and exists (
            select 1 from public.users u
            where u."Id" = "UserRoles"."UserId"
              and app.tenant_matches(u."TenantId")
              and u."IsDeleted" = false
        )
    );
drop policy if exists UserRoles_write on public."UserRoles";
create policy UserRoles_write on public."UserRoles"
    for all to authenticated
    using (app.can_manage_users())
    with check (app.can_manage_users());

grant select on public."Roles", public."Permissions", public."RolePermissions" to authenticated;
grant select, insert, update, delete on public."UserRoles" to authenticated;

-- Refresh tokens: backend-only (no direct client access)
alter table public."RefreshTokens" enable row level security;
revoke all on public."RefreshTokens" from anon, authenticated;

-- EF migrations history: backend-only
alter table public."__EFMigrationsHistory" enable row level security;
revoke all on public."__EFMigrationsHistory" from anon, authenticated;

-- Performance indexes for RLS lookups (if not already created by EF migration)
create index if not exists ix_users_tenant_active on public.users ("TenantId") where "IsDeleted" = false;
create index if not exists ix_user_roles_user on public."UserRoles" ("UserId") where "IsDeleted" = false;
create index if not exists ix_payments_tenant_date on public.payments ("TenantId", "PaymentDate") where "IsDeleted" = false;
create index if not exists ix_forensic_alerts_tenant_created on public.forensic_alerts ("TenantId", "CreatedAt" desc) where "IsDeleted" = false;

drop function if exists app.apply_standard_tenant_policies(regclass, text);
