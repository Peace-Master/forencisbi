-- Foreign keys for auth bridge (after public.tenants/users exist)

alter table app.user_auth_links
    drop constraint if exists fk_user_auth_links_tenant;

alter table app.user_auth_links
    add constraint fk_user_auth_links_tenant
    foreign key (tenant_id) references public.tenants ("Id") on delete cascade;

alter table app.user_auth_links
    drop constraint if exists fk_user_auth_links_app_user;

alter table app.user_auth_links
    add constraint fk_user_auth_links_app_user
    foreign key (app_user_id) references public.users ("Id") on delete cascade;
