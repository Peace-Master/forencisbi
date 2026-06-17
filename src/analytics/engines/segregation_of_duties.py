"""Segregation of duties violation engine."""

import json
from dataclasses import dataclass


@dataclass
class EngineResult:
    findings: list[dict]
    summary_json: str


class SegregationOfDutiesEngine:
    CONFLICTING_ROLES = [
        ("PaymentInitiator", "PaymentApprover"),
        ("PurchaseRequester", "PurchaseApprover"),
        ("PayrollProcessor", "PayrollApprover"),
    ]

    def analyze(self, tenant_id: str, data: list[dict]) -> EngineResult:
        records = data if data else self._sample_data()
        findings = []

        for record in records:
            user = record.get("user", record.get("User", ""))
            initiated = record.get("initiated_by", record.get("InitiatedBy", ""))
            approved = record.get("approved_by", record.get("ApprovedBy", ""))

            if initiated and approved and initiated == approved:
                findings.append({
                    "title": "SoD violation: same user initiated and approved",
                    "description": f"User {initiated} both initiated and approved transaction.",
                    "severity": "Critical",
                    "entity_type": "Transaction",
                    "risk_score": 92.0,
                    "metadata_json": json.dumps({"user": initiated}),
                })

            roles = record.get("roles", record.get("Roles", []))
            for role_a, role_b in self.CONFLICTING_ROLES:
                if role_a in roles and role_b in roles:
                    findings.append({
                        "title": f"SoD violation: conflicting roles {role_a}/{role_b}",
                        "description": f"User {user} has incompatible roles {role_a} and {role_b}.",
                        "severity": "High",
                        "entity_type": "User",
                        "risk_score": 88.0,
                        "metadata_json": json.dumps({"user": user, "roles": [role_a, role_b]}),
                    })

        summary = json.dumps({"tenant_id": tenant_id, "engine": "SegregationOfDuties", "violations": len(findings)})
        return EngineResult(findings=findings, summary_json=summary)

    def _sample_data(self):
        return [
            {"initiated_by": "jsmith", "approved_by": "jsmith", "user": "jsmith", "roles": []},
            {"user": "mjones", "roles": ["PaymentInitiator", "PaymentApprover"]},
        ]
