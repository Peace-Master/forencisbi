"""AI/ML risk scoring engine using scikit-learn."""

import json
from dataclasses import dataclass
import numpy as np
from sklearn.ensemble import IsolationForest


@dataclass
class EngineResult:
    findings: list[dict]
    summary_json: str


class AiRiskScoringEngine:
    def analyze(self, tenant_id: str, data: list[dict]) -> EngineResult:
        transactions = data if data else self._sample_data()
        findings = []

        if len(transactions) < 5:
            summary = json.dumps({"tenant_id": tenant_id, "engine": "AiRiskScoring", "status": "insufficient_data"})
            return EngineResult(findings=[], summary_json=summary)

        features = np.array([
            [float(t.get("amount", t.get("Amount", 0))),
             float(t.get("days_since_approval", t.get("DaysSinceApproval", 0))),
             float(t.get("vendor_risk", t.get("VendorRisk", 0)))]
            for t in transactions
        ])

        model = IsolationForest(contamination=0.1, random_state=42)
        predictions = model.fit_predict(features)
        scores = model.decision_function(features)

        for i, (pred, score) in enumerate(zip(predictions, scores)):
            if pred == -1:
                t = transactions[i]
                fraud_prob = min(99.0, max(50.0, (0.5 - score) * 100))
                severity = "Critical" if fraud_prob > 85 else "High" if fraud_prob > 70 else "Medium"
                findings.append({
                    "title": "AI anomaly detected",
                    "description": f"Transaction flagged with fraud probability {fraud_prob:.1f}%.",
                    "severity": severity,
                    "entity_type": "Payment",
                    "risk_score": fraud_prob,
                    "metadata_json": json.dumps({
                        "amount": t.get("amount", t.get("Amount", 0)),
                        "anomaly_score": float(score),
                        "fraud_probability": fraud_prob,
                    }),
                })

        avg_risk = float(np.mean([f["risk_score"] for f in findings])) if findings else 0.0
        summary = json.dumps({
            "tenant_id": tenant_id,
            "engine": "AiRiskScoring",
            "anomalies": len(findings),
            "average_risk": avg_risk,
        })
        return EngineResult(findings=findings, summary_json=summary)

    def _sample_data(self):
        np.random.seed(42)
        normal = [{"amount": float(x), "days_since_approval": 2, "vendor_risk": 0.2} for x in np.random.normal(10000, 2000, 50)]
        anomaly = [{"amount": 99999, "days_since_approval": 0, "vendor_risk": 0.9}]
        return normal + anomaly
