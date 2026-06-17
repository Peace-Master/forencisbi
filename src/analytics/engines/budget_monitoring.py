"""Budget monitoring engine."""

import json
from dataclasses import dataclass


@dataclass
class EngineResult:
    findings: list[dict]
    summary_json: str


class BudgetMonitoringEngine:
    def analyze(self, tenant_id: str, data: list[dict]) -> EngineResult:
        budgets = data if data else self._sample_data()
        findings = []

        for b in budgets:
            allocated = float(b.get("allocated", b.get("AllocatedAmount", 0)))
            spent = float(b.get("spent", b.get("SpentAmount", 0)))
            committed = float(b.get("committed", b.get("CommittedAmount", 0)))
            dept = b.get("department", b.get("Department", "Unknown"))

            if allocated > 0:
                utilization = (spent + committed) / allocated
                if utilization > 1.0:
                    findings.append({
                        "title": "Budget overrun detected",
                        "description": f"Department {dept} exceeded budget by {(utilization-1)*100:.1f}%.",
                        "severity": "Critical",
                        "entity_type": "Budget",
                        "risk_score": min(99.0, utilization * 80),
                        "metadata_json": json.dumps({"department": dept, "utilization": utilization}),
                    })
                elif utilization > 0.9:
                    findings.append({
                        "title": "Budget threshold warning",
                        "description": f"Department {dept} at {utilization*100:.1f}% budget utilization.",
                        "severity": "Medium",
                        "entity_type": "Budget",
                        "risk_score": 55.0,
                        "metadata_json": json.dumps({"department": dept, "utilization": utilization}),
                    })

        summary = json.dumps({"tenant_id": tenant_id, "engine": "BudgetMonitoring", "budgets_analyzed": len(budgets)})
        return EngineResult(findings=findings, summary_json=summary)

    def _sample_data(self):
        return [
            {"department": "Operations", "allocated": 5000000, "spent": 4200000, "committed": 1200000},
            {"department": "IT", "allocated": 1000000, "spent": 850000, "committed": 100000},
        ]
