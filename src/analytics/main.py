"""Forensic Analytics Microservice - Production analytics engines."""

from fastapi import FastAPI, HTTPException
from pydantic import BaseModel, Field
from typing import Optional
import uvicorn

from engines.benford import BenfordEngine
from engines.duplicate_payment import DuplicatePaymentEngine
from engines.order_splitting import OrderSplittingEngine
from engines.vendor_risk import VendorRiskEngine
from engines.segregation_of_duties import SegregationOfDutiesEngine
from engines.payroll_fraud import PayrollFraudEngine
from engines.budget_monitoring import BudgetMonitoringEngine
from engines.ai_risk_scoring import AiRiskScoringEngine

app = FastAPI(
    title="Forensic Analytics Service",
    version="1.0.0",
    description="Python microservice for forensic data analytics engines"
)

ENGINES = {
    "BenfordsLaw": BenfordEngine(),
    "DuplicatePayment": DuplicatePaymentEngine(),
    "OrderSplitting": OrderSplittingEngine(),
    "VendorRisk": VendorRiskEngine(),
    "SegregationOfDuties": SegregationOfDutiesEngine(),
    "PayrollFraud": PayrollFraudEngine(),
    "BudgetMonitoring": BudgetMonitoringEngine(),
    "AiRiskScoring": AiRiskScoringEngine(),
}


class AnalyticsRequest(BaseModel):
    tenant_id: str
    engine: str
    data: Optional[list[dict]] = None


class Finding(BaseModel):
    title: str
    description: str
    severity: str
    entity_type: Optional[str] = None
    entity_id: Optional[str] = None
    risk_score: Optional[float] = None
    metadata_json: Optional[str] = None


class AnalyticsResponse(BaseModel):
    findings_count: int
    summary_json: str
    findings: list[Finding]


@app.get("/health")
def health():
    return {"status": "healthy", "engines": list(ENGINES.keys())}


@app.post("/api/v1/analytics/run", response_model=AnalyticsResponse)
def run_analytics(request: AnalyticsRequest):
    engine = ENGINES.get(request.engine)
    if not engine:
        raise HTTPException(status_code=400, detail=f"Unknown engine: {request.engine}")

    result = engine.analyze(request.tenant_id, request.data or [])
    return AnalyticsResponse(
        findings_count=len(result.findings),
        summary_json=result.summary_json,
        findings=[Finding(**f) for f in result.findings],
    )


@app.get("/api/v1/analytics/engines")
def list_engines():
    return {"engines": list(ENGINES.keys())}


if __name__ == "__main__":
    uvicorn.run("main:app", host="0.0.0.0", port=8000, reload=True)
