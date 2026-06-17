"""FDA ODBC Connector Service - OpenEdge Progress / Promun ERP integration."""

from fastapi import FastAPI, HTTPException
from pydantic import BaseModel, Field
from typing import Optional, Any
import uvicorn

from odbc_connector import OdbcConnector
from promun_catalog import PROMUN_DEFAULT_MAPPINGS, PROMUN_MODULES

app = FastAPI(
    title="FDA ODBC Connector Service",
    version="1.0.0",
    description="OpenEdge Progress ODBC connectivity for Promun ERP integration",
)

connector = OdbcConnector()


class ConnectionConfig(BaseModel):
    server_name: str
    database_name: str
    port: int = 9998
    driver_type: str = "OpenEdge"
    dsn: Optional[str] = None
    use_dsn: bool = False
    use_ssl: bool = False
    read_only: bool = True
    pool_size: int = 5
    username: str
    password: str


class ExtractRequest(BaseModel):
    connection: ConnectionConfig
    schema: str = "PUB"
    table: str
    columns: Optional[list[str]] = None
    incremental_column: Optional[str] = None
    watermark: Optional[str] = None
    limit: int = Field(default=5000, le=50000)


class PreviewRequest(BaseModel):
    connection: ConnectionConfig
    schema: str = "PUB"
    table: str
    limit: int = Field(default=50, le=500)


@app.get("/health")
def health():
    drivers = connector.list_drivers()
    return {
        "status": "healthy",
        "service": "odbc-connector",
        "available_drivers": drivers,
        "promun_modules": len(PROMUN_MODULES),
    }


@app.get("/api/v1/promun/modules")
def promun_modules():
    return {"modules": PROMUN_MODULES, "default_mappings": PROMUN_DEFAULT_MAPPINGS}


@app.post("/api/v1/odbc/test")
def test_connection(config: ConnectionConfig):
    result = connector.test_connection(config.model_dump())
    if not result["success"]:
        raise HTTPException(status_code=400, detail=result["message"])
    return result


@app.post("/api/v1/odbc/discover")
def discover_schema(config: ConnectionConfig):
    try:
        tables = connector.discover_tables(config.model_dump())
        return {"tables": tables, "count": len(tables)}
    except Exception as ex:
        raise HTTPException(status_code=400, detail=str(ex)) from ex


@app.post("/api/v1/odbc/columns")
def get_columns(config: ConnectionConfig, schema: str = "PUB", table: str = ""):
    if not table:
        raise HTTPException(status_code=400, detail="table is required")
    try:
        columns = connector.get_columns(config.model_dump(), schema, table)
        return {"columns": columns}
    except Exception as ex:
        raise HTTPException(status_code=400, detail=str(ex)) from ex


@app.post("/api/v1/odbc/preview")
def preview_table(request: PreviewRequest):
    try:
        data = connector.preview_table(
            request.connection.model_dump(),
            request.schema,
            request.table,
            request.limit,
        )
        return data
    except Exception as ex:
        raise HTTPException(status_code=400, detail=str(ex)) from ex


@app.post("/api/v1/odbc/extract")
def extract_data(request: ExtractRequest):
    try:
        data = connector.extract_table(
            request.connection.model_dump(),
            request.schema,
            request.table,
            request.columns,
            request.incremental_column,
            request.watermark,
            request.limit,
        )
        return data
    except Exception as ex:
        raise HTTPException(status_code=400, detail=str(ex)) from ex


if __name__ == "__main__":
    uvicorn.run("main:app", host="0.0.0.0", port=9003, reload=True)
