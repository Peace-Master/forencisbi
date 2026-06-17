"""Payroll fraud detection engine."""

import json
from dataclasses import dataclass
from collections import Counter


@dataclass
class EngineResult:
    findings: list[dict]
    summary_json: str


class PayrollFraudEngine:
    def analyze(self, tenant_id: str, data: list[dict]) -> EngineResult:
        employees = data if data else self._sample_data()
        findings = []

        bank_accounts = Counter(e.get("bank_account", e.get("BankAccount", "")) for e in employees)
        national_ids = Counter(e.get("national_id", e.get("NationalId", "")) for e in employees)

        for account, count in bank_accounts.items():
            if account and count > 1:
                findings.append({
                    "title": "Duplicate bank account detected",
                    "description": f"Bank account {account} used by {count} employees.",
                    "severity": "Critical",
                    "entity_type": "Employee",
                    "risk_score": 94.0,
                    "metadata_json": json.dumps({"bank_account": account, "count": count}),
                })

        for nid, count in national_ids.items():
            if nid and count > 1:
                findings.append({
                    "title": "Duplicate national ID detected",
                    "description": f"National ID {nid} associated with {count} employee records.",
                    "severity": "Critical",
                    "entity_type": "Employee",
                    "risk_score": 96.0,
                    "metadata_json": json.dumps({"national_id": nid, "count": count}),
                })

        for e in employees:
            if not e.get("is_active", e.get("IsActive", True)) and float(e.get("salary", e.get("Salary", 0))) > 0:
                findings.append({
                    "title": "Potential ghost worker",
                    "description": f"Inactive employee {e.get('employee_number', e.get('EmployeeNumber', ''))} has salary payments.",
                    "severity": "Critical",
                    "entity_type": "Employee",
                    "risk_score": 97.0,
                    "metadata_json": json.dumps({"employee": e.get("employee_number", e.get("EmployeeNumber", ""))}),
                })

        summary = json.dumps({"tenant_id": tenant_id, "engine": "PayrollFraud", "employees_analyzed": len(employees)})
        return EngineResult(findings=findings, summary_json=summary)

    def _sample_data(self):
        return [
            {"employee_number": "E001", "bank_account": "ACC-123", "national_id": "ID-001", "is_active": True, "salary": 5000},
            {"employee_number": "E002", "bank_account": "ACC-123", "national_id": "ID-002", "is_active": True, "salary": 4500},
            {"employee_number": "E003", "bank_account": "ACC-456", "national_id": "ID-003", "is_active": False, "salary": 3800},
        ]
