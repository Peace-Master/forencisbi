-- RLS helper functions (security definer, fixed search_path)

create or replace function app.is_authenticated()
returns boolean
language sql
stable
as $$
    select auth.uid() is not null;
$$;

create or replace function app.current_app_user_id()
returns uuid
language sql
stable
security definer
set search_path = app, public
as $$
    select coalesce(
        nullif(auth.jwt() ->> 'app_user_id', '')::uuid,
        (select l.app_user_id
         from app.user_auth_links l
         where l.auth_user_id = auth.uid()
           and l.is_active = true)
    );
$$;

create or replace function app.current_tenant_id()
returns uuid
language sql
stable
security definer
set search_path = app, public
as $$
    select coalesce(
        nullif(auth.jwt() ->> 'tenant_id', '')::uuid,
        (select l.tenant_id
         from app.user_auth_links l
         where l.auth_user_id = auth.uid()
           and l.is_active = true),
        (select u."TenantId"
         from public.users u
         where u."Id" = app.current_app_user_id()
           and u."IsDeleted" = false)
    );
$$;

create or replace function app.tenant_matches(row_tenant_id uuid)
returns boolean
language sql
stable
security definer
set search_path = app, public
as $$
    select app.is_authenticated()
       and row_tenant_id = app.current_tenant_id();
$$;

create or replace function app.row_visible(is_deleted boolean, tenant_id uuid)
returns boolean
language sql
stable
security definer
set search_path = app, public
as $$
    select app.tenant_matches(tenant_id) and coalesce(is_deleted, false) = false;
$$;

create or replace function app.has_role(role_name text)
returns boolean
language sql
stable
security definer
set search_path = app, public
as $$
    select exists (
        select 1
        from public."UserRoles" ur
        join public."Roles" r on r."Id" = ur."RoleId"
        join public.users u on u."Id" = ur."UserId"
        where ur."UserId" = app.current_app_user_id()
          and ur."IsDeleted" = false
          and r."IsDeleted" = false
          and u."IsDeleted" = false
          and u."IsActive" = true
          and r."Name" = role_name
    );
$$;

create or replace function app.has_any_role(role_names text[])
returns boolean
language sql
stable
security definer
set search_path = app, public
as $$
    select exists (
        select 1
        from public."UserRoles" ur
        join public."Roles" r on r."Id" = ur."RoleId"
        join public.users u on u."Id" = ur."UserId"
        where ur."UserId" = app.current_app_user_id()
          and ur."IsDeleted" = false
          and r."IsDeleted" = false
          and u."IsDeleted" = false
          and u."IsActive" = true
          and r."Name" = any (role_names)
    );
$$;

create or replace function app.is_admin()
returns boolean
language sql
stable
security definer
set search_path = app, public
as $$
    select app.has_any_role(array[
        'SuperAdministrator',
        'MinistryAdministrator',
        'MunicipalityAdministrator'
    ]);
$$;

create or replace function app.is_read_only()
returns boolean
language sql
stable
security definer
set search_path = app, public
as $$
    select app.has_role('ReadOnlyUser') and not app.is_admin();
$$;

create or replace function app.can_write_tenant_data()
returns boolean
language sql
stable
security definer
set search_path = app, public
as $$
    select app.is_authenticated() and not app.is_read_only();
$$;

create or replace function app.can_manage_users()
returns boolean
language sql
stable
security definer
set search_path = app, public
as $$
    select app.is_admin();
$$;

create or replace function app.can_manage_integrations()
returns boolean
language sql
stable
security definer
set search_path = app, public
as $$
    select app.has_any_role(array[
        'SuperAdministrator',
        'MinistryAdministrator',
        'MunicipalityAdministrator',
        'FinanceDirector',
        'ProcurementOfficer'
    ]);
$$;

revoke all on function app.is_authenticated() from public;
revoke all on function app.current_app_user_id() from public;
revoke all on function app.current_tenant_id() from public;
revoke all on function app.tenant_matches(uuid) from public;
revoke all on function app.row_visible(boolean, uuid) from public;
revoke all on function app.has_role(text) from public;
revoke all on function app.has_any_role(text[]) from public;
revoke all on function app.is_admin() from public;
revoke all on function app.is_read_only() from public;
revoke all on function app.can_write_tenant_data() from public;
revoke all on function app.can_manage_users() from public;
revoke all on function app.can_manage_integrations() from public;

grant execute on all functions in schema app to authenticated;

-- Safe directory view (no password hash / MFA secrets)
create or replace view public.user_directory
with (security_invoker = true)
as
select
    u."Id",
    u."TenantId",
    u."Email",
    u."UserName",
    u."FirstName",
    u."LastName",
    u."PhoneNumber",
    u."IsActive",
    u."LastLoginAt",
    u."CreatedAt",
    u."UpdatedAt"
from public.users u
where u."IsDeleted" = false;

grant select on public.user_directory to authenticated;
