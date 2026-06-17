"""Vendor risk analysis engine."""

import json
from dataclasses import dataclass
from collections import Counter


@dataclass
class EngineResult:
    findings: list[dict]
    summary_json: str


class VendorRiskEngine:
    def analyze(self, tenant_id: str, data: list[dict]) -> EngineResult:
        vendors = data if data else self._sample_data()
        findings = []
        total_spend = sum(float(v.get("total_spend", v.get("TotalSpend", 0))) for v in vendors)
        vendor_spends = [(v.get("name", v.get("Name", "")), float(v.get("total_spend", v.get("TotalSpend", 0)))) for v in vendors]

        for name, spend in vendor_spends:
            if total_spend > 0 and spend / total_spend > 0.4:
                findings.append({
                    "title": "Supplier concentration risk",
                    "description": f"Vendor {name} represents {spend/total_spend*100:.1f}% of total spend.",
                    "severity": "Medium",
                    "entity_type": "Vendor",
                    "risk_score": 65.0,
                    "metadata_json": json.dumps({"vendor": name, "concentration_pct": spend/total_spend*100}),
                })

        for v in vendors:
            name = v.get("name", v.get("Name", ""))
            if v.get("is_blacklisted") or v.get("IsBlacklisted"):
                findings.append({
                    "title": "Blacklisted vendor transaction",
                    "description": f"Blacklisted vendor {name} has active transactions.",
                    "severity": "Critical",
                    "entity_type": "Vendor",
                    "risk_score": 98.0,
                    "metadata_json": json.dumps({"vendor": name, "status": "blacklisted"}),
                })
            if v.get("is_related_party") or v.get("IsRelatedParty"):
                findings.append({
                    "title": "Related party vendor detected",
                    "description": f"Vendor {name} flagged as related party.",
                    "severity": "High",
                    "entity_type": "Vendor",
                    "risk_score": 85.0,
                    "metadata_json": json.dumps({"vendor": name, "status": "related_party"}),
                })

        summary = json.dumps({"tenant_id": tenant_id, "engine": "VendorRisk", "vendors_analyzed": len(vendors)})
        return EngineResult(findings=findings, summary_json=summary)

    def _sample_data(self):
        return [
            {"name": "ABC Supplies", "total_spend": 450000, "is_blacklisted": False, "is_related_party": False},
            {"name": "XYZ Services", "total_spend": 120000, "is_blacklisted": False, "is_related_party": True},
        ]
