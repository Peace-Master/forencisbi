"""Order splitting detection engine."""

import json
from dataclasses import dataclass
from collections import defaultdict


@dataclass
class EngineResult:
    findings: list[dict]
    summary_json: str


class OrderSplittingEngine:
    THRESHOLD = 10000.0

    def analyze(self, tenant_id: str, data: list[dict]) -> EngineResult:
        orders = data if data else self._sample_data()
        findings = []
        vendor_orders = defaultdict(list)

        for o in orders:
            vendor = str(o.get("vendor_name", o.get("VendorName", "unknown")))
            amount = float(o.get("amount", o.get("Amount", 0)))
            vendor_orders[vendor].append(amount)

        for vendor, amounts in vendor_orders.items():
            below_threshold = [a for a in amounts if 0.8 * self.THRESHOLD <= a < self.THRESHOLD]
            if len(below_threshold) >= 3:
                total = sum(below_threshold)
                findings.append({
                    "title": "Order splitting pattern detected",
                    "description": f"{len(below_threshold)} orders from {vendor} just below approval threshold. Combined: {total:.2f}.",
                    "severity": "High",
                    "entity_type": "PurchaseOrder",
                    "risk_score": 82.0,
                    "metadata_json": json.dumps({"vendor": vendor, "count": len(below_threshold), "combined": total}),
                })

        summary = json.dumps({"tenant_id": tenant_id, "engine": "OrderSplitting", "threshold": self.THRESHOLD})
        return EngineResult(findings=findings, summary_json=summary)

    def _sample_data(self):
        return [
            {"vendor_name": "ABC Supplies", "amount": 9800},
            {"vendor_name": "ABC Supplies", "amount": 9900},
            {"vendor_name": "ABC Supplies", "amount": 9750},
            {"vendor_name": "ABC Supplies", "amount": 9950},
        ]
