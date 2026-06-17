-- Seed system roles used by the Forensic Platform .NET API (idempotent)

insert into public."Roles" ("Id", "Name", "Description", "CreatedAt", "IsDeleted")
select gen_random_uuid(), v.name, v.description, now(), false
from (values
    ('SuperAdministrator', 'Full platform access'),
    ('MinistryAdministrator', 'Ministry-level administration'),
    ('AuditorGeneral', 'Auditor General oversight'),
    ('MunicipalityAdministrator', 'Municipality administration'),
    ('FinanceDirector', 'Finance director'),
    ('InternalAuditor', 'Internal audit investigations'),
    ('ProcurementOfficer', 'Procurement operations'),
    ('PayrollOfficer', 'Payroll operations'),
    ('AuditCommitteeMember', 'Audit committee read/review'),
    ('DepartmentManager', 'Department manager'),
    ('ReadOnlyUser', 'Read-only access')
) as v(name, description)
where not exists (
    select 1 from public."Roles" r where r."Name" = v.name and r."IsDeleted" = false
);
