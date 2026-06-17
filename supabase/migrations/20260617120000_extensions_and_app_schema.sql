-- Forensic Platform: extensions + private app schema (helper functions, auth bridge)
-- Public tables remain in `public` to match the .NET EF Core hybrid sync layer.

create extension if not exists "pgcrypto";
create extension if not exists "uuid-ossp";

create schema if not exists app;
comment on schema app is 'Security helpers and Supabase Auth bridge — not exposed via PostgREST by default.';

revoke all on schema app from public;
grant usage on schema app to postgres, authenticated, service_role;

-- Links Supabase Auth users to application tenant + users row.
create table if not exists app.user_auth_links (
    auth_user_id uuid primary key references auth.users (id) on delete cascade,
    tenant_id uuid not null,
    app_user_id uuid not null,
    is_active boolean not null default true,
    created_at timestamptz not null default now(),
    updated_at timestamptz
);

create index if not exists ix_user_auth_links_tenant on app.user_auth_links (tenant_id);
create index if not exists ix_user_auth_links_app_user on app.user_auth_links (app_user_id);

alter table app.user_auth_links enable row level security;

-- Users can read their own auth link row only.
create policy user_auth_links_select_own
    on app.user_auth_links
    for select
    to authenticated
    using (auth_user_id = auth.uid());

-- Inserts/updates are performed by backend triggers or admin flows, not direct client writes.
revoke insert, update, delete on app.user_auth_links from anon, authenticated;

comment on table app.user_auth_links is
    'Maps auth.users.id → public.users.id + tenant. Populate when provisioning Supabase Auth users.';

-- Optional: auto-create link when a Supabase Auth user signs up (requires matching app user by email).
create or replace function app.handle_new_auth_user()
returns trigger
language plpgsql
security definer
set search_path = app, public
as $$
declare
    v_app_user public.users%rowtype;
begin
    select u.*
    into v_app_user
    from public.users u
    where lower(u."Email") = lower(new.email)
      and u."IsDeleted" = false
      and u."IsActive" = true
    order by u."CreatedAt"
    limit 1;

    if found then
        insert into app.user_auth_links (auth_user_id, tenant_id, app_user_id)
        values (new.id, v_app_user."TenantId", v_app_user."Id")
        on conflict (auth_user_id) do update
            set tenant_id = excluded.tenant_id,
                app_user_id = excluded.app_user_id,
                is_active = true,
                updated_at = now();
    end if;

    return new;
end;
$$;

drop trigger if exists on_auth_user_created on auth.users;
create trigger on_auth_user_created
    after insert on auth.users
    for each row execute function app.handle_new_auth_user();
