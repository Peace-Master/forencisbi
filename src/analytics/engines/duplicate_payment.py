"""Duplicate payment detection engine."""

import json
from dataclasses import dataclass
from itertools import combinations


@dataclass
class EngineResult:
    findings: list[dict]
    summary_json: str


class DuplicatePaymentEngine:
    def analyze(self, tenant_id: str, data: list[dict]) -> EngineResult:
        payments = data if data else self._sample_data()
        findings = []
        seen = {}

        for p in payments:
            key = (
                str(p.get("invoice_number", p.get("InvoiceNumber", ""))),
                float(p.get("amount", p.get("Amount", 0))),
                str(p.get("vendor_name", p.get("VendorName", ""))),
            )
            if key[0] and key in seen:
                findings.append({
                    "title": "Exact duplicate payment detected",
                    "description": f"Duplicate payment for invoice {key[0]} amount {key[1]} to {key[2]}.",
                    "severity": "Critical",
                    "entity_type": "Payment",
                    "risk_score": 95.0,
                    "metadata_json": json.dumps({"invoice": key[0], "amount": key[1]}),
                })
            seen[key] = p.get("id", p.get("Id"))

        for a, b in combinations(payments, 2):
            amt_a = float(a.get("amount", a.get("Amount", 0)))
            amt_b = float(b.get("amount", b.get("Amount", 0)))
            vendor_a = str(a.get("vendor_name", a.get("VendorName", "")))
            vendor_b = str(b.get("vendor_name", b.get("VendorName", "")))
            if vendor_a == vendor_b and amt_a == amt_b and amt_a > 0:
                inv_a = str(a.get("invoice_number", a.get("InvoiceNumber", "")))
                inv_b = str(b.get("invoice_number", b.get("InvoiceNumber", "")))
                if inv_a != inv_b and abs(hash(inv_a) - hash(inv_b)) % 100 < 10:
                    findings.append({
                        "title": "Near duplicate payment detected",
                        "description": f"Similar payments of {amt_a} to {vendor_a} with invoices {inv_a} and {inv_b}.",
                        "severity": "High",
                        "entity_type": "Payment",
                        "risk_score": 78.0,
                        "metadata_json": json.dumps({"invoice_a": inv_a, "invoice_b": inv_b}),
                    })

        summary = json.dumps({"tenant_id": tenant_id, "engine": "DuplicatePayment", "findings": len(findings)})
        return EngineResult(findings=findings[:20], summary_json=summary)

    def _sample_data(self):
        return [
            {"invoice_number": "INV-001", "amount": 15000, "vendor_name": "ABC Supplies"},
            {"invoice_number": "INV-001", "amount": 15000, "vendor_name": "ABC Supplies"},
            {"invoice_number": "INV-002", "amount": 9500, "vendor_name": "XYZ Services"},
        ]
