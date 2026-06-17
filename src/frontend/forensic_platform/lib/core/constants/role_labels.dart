const userAdminRoles = {
  'SuperAdministrator',
  'MunicipalityAdministrator',
  'MinistryAdministrator',
};

const roleDisplayNames = {
  'SuperAdministrator': 'Super Administrator',
  'MinistryAdministrator': 'Ministry Administrator',
  'AuditorGeneral': 'Auditor General',
  'MunicipalityAdministrator': 'Municipality Administrator',
  'FinanceDirector': 'Finance Director',
  'InternalAuditor': 'Internal Auditor',
  'ProcurementOfficer': 'Procurement Officer',
  'PayrollOfficer': 'Payroll Officer',
  'AuditCommitteeMember': 'Audit Committee Member',
  'DepartmentManager': 'Department Manager',
  'ReadOnlyUser': 'Read Only User',
};

String displayRoleName(String role) => roleDisplayNames[role] ?? role;
