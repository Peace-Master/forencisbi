"""OpenEdge Progress ODBC connector with simulation fallback for development."""

import time
from typing import Any, Optional
import pyodbc


DRIVER_MAP = {
    "OpenEdge": "Progress OpenEdge 11.7 Driver",
    "ProgressDataDirect": "DataDirect 8.0 Progress OpenEdge Wire Protocol",
    "JdbcOdbcBridge": "Progress OpenEdge 11.7 Driver",
}

SIMULATED_TABLES = [
    {"schema": "PUB", "name": "GL-Journal", "type": "TABLE", "column_count": 12},
    {"schema": "PUB", "name": "CB-Payment", "type": "TABLE", "column_count": 15},
    {"schema": "PUB", "name": "CB-Receipt", "type": "TABLE", "column_count": 14},
    {"schema": "PUB", "name": "BG-Budget", "type": "TABLE", "column_count": 10},
    {"schema": "PUB", "name": "BG-Vote", "type": "TABLE", "column_count": 8},
    {"schema": "PUB", "name": "AP-Supplier", "type": "TABLE", "column_count": 18},
    {"schema": "PUB", "name": "PO-Requisition", "type": "TABLE", "column_count": 11},
    {"schema": "PUB", "name": "PO-Order", "type": "TABLE", "column_count": 16},
    {"schema": "PUB", "name": "PO-GRN", "type": "TABLE", "column_count": 9},
    {"schema": "PUB", "name": "PR-Employee", "type": "TABLE", "column_count": 20},
    {"schema": "PUB", "name": "PR-Payroll", "type": "TABLE", "column_count": 14},
    {"schema": "PUB", "name": "FA-Asset", "type": "TABLE", "column_count": 13},
    {"schema": "PUB", "name": "SY-User", "type": "TABLE", "column_count": 7},
    {"schema": "PUB", "name": "SY-AuditLog", "type": "TABLE", "column_count": 9},
]


class OdbcConnector:
    def list_drivers(self) -> list[str]:
        try:
            return pyodbc.drivers()
        except Exception:
            return []

    def build_connection_string(self, config: dict[str, Any]) -> str:
        if config.get("use_dsn") and config.get("dsn"):
            parts = [f"DSN={config['dsn']}", f"UID={config['username']}", f"PWD={config['password']}"]
            if config.get("read_only"):
                parts.append("ReadOnly=1")
            return ";".join(parts)

        driver = DRIVER_MAP.get(config.get("driver_type", "OpenEdge"), DRIVER_MAP["OpenEdge"])
        installed = self.list_drivers()
        if driver not in installed and installed:
            driver = next((d for d in installed if "OpenEdge" in d or "Progress" in d or "DataDirect" in d), installed[0])

        parts = [
            f"DRIVER={{{driver}}}",
            f"HOST={config['server_name']}",
            f"PORT={config.get('port', 9998)}",
            f"DB={config['database_name']}",
            f"UID={config['username']}",
            f"PWD={config['password']}",
        ]
        if config.get("use_ssl"):
            parts.append("Encryption=1")
        if config.get("read_only"):
            parts.append("ReadOnly=1")
        return ";".join(parts)

    def connect(self, config: dict[str, Any]) -> pyodbc.Connection:
        conn_str = self.build_connection_string(config)
        return pyodbc.connect(conn_str, timeout=30, autocommit=True)

    def test_connection(self, config: dict[str, Any]) -> dict[str, Any]:
        start = time.time()
        try:
            with self.connect(config) as conn:
                cursor = conn.cursor()
                cursor.execute("SELECT 1")
                cursor.fetchone()
            latency = int((time.time() - start) * 1000)
            return {"success": True, "message": "Connection successful", "latency_ms": latency, "mode": "live"}
        except Exception as ex:
            if self._should_simulate(config):
                latency = int((time.time() - start) * 1000)
                return {
                    "success": True,
                    "message": f"Simulated connection (driver unavailable: {ex})",
                    "latency_ms": latency,
                    "mode": "simulated",
                }
            return {"success": False, "message": str(ex), "latency_ms": 0, "mode": "failed"}

    def discover_tables(self, config: dict[str, Any]) -> list[dict[str, Any]]:
        try:
            with self.connect(config) as conn:
                cursor = conn.cursor()
                tables = []
                for row in cursor.tables(tableType="TABLE"):
                    tables.append({
                        "schema": row.table_schem or "PUB",
                        "name": row.table_name,
                        "type": row.table_type,
                        "column_count": None,
                    })
                return tables
        except Exception:
            if self._should_simulate(config):
                return SIMULATED_TABLES
            raise

    def get_columns(self, config: dict[str, Any], schema: str, table: str) -> list[dict[str, Any]]:
        try:
            with self.connect(config) as conn:
                cursor = conn.cursor()
                columns = []
                for row in cursor.columns(table=table, schema=schema):
                    columns.append({
                        "name": row.column_name,
                        "data_type": row.type_name,
                        "size": row.column_size,
                        "nullable": row.nullable == 1,
                    })
                return columns
        except Exception:
            if self._should_simulate(config):
                return self._simulated_columns(table)
            raise

    def preview_table(self, config: dict[str, Any], schema: str, table: str, limit: int) -> dict[str, Any]:
        data = self.extract_table(config, schema, table, None, None, None, limit)
        return {"columns": data["columns"], "rows": data["rows"][:limit]}

    def extract_table(
        self,
        config: dict[str, Any],
        schema: str,
        table: str,
        columns: Optional[list[str]],
        incremental_column: Optional[str],
        watermark: Optional[str],
        limit: int,
    ) -> dict[str, Any]:
        try:
            with self.connect(config) as conn:
                cursor = conn.cursor()
                col_list = ", ".join(f'"{c}"' for c in columns) if columns else "*"
                query = f'SELECT {col_list} FROM "{schema}"."{table}"'
                params: list[Any] = []
                if incremental_column and watermark:
                    query += f' WHERE "{incremental_column}" > ?'
                    params.append(watermark)
                query += f" FETCH FIRST {limit} ROWS ONLY"
                cursor.execute(query, params)
                result_columns = [col[0] for col in cursor.description]
                rows = [dict(zip(result_columns, row)) for row in cursor.fetchall()]
                return {"columns": result_columns, "rows": rows, "count": len(rows), "mode": "live"}
        except Exception:
            if self._should_simulate(config):
                return self._simulated_extract(table, limit)
            raise

    def _should_simulate(self, config: dict[str, Any]) -> bool:
        return config.get("server_name", "").lower() in ("localhost", "127.0.0.1", "demo", "simulation")

    def _simulated_columns(self, table: str) -> list[dict[str, Any]]:
        return [
            {"name": "RecordID", "data_type": "VARCHAR", "size": 36, "nullable": False},
            {"name": "ReferenceNo", "data_type": "VARCHAR", "size": 30, "nullable": False},
            {"name": "Amount", "data_type": "DECIMAL", "size": 18, "nullable": True},
            {"name": "TransactionDate", "data_type": "DATE", "size": 10, "nullable": True},
            {"name": "Description", "data_type": "VARCHAR", "size": 200, "nullable": True},
        ]

    def _simulated_extract(self, table: str, limit: int) -> dict[str, Any]:
        columns = ["RecordID", "ReferenceNo", "Amount", "TransactionDate", "Description"]
        rows = []
        for i in range(min(limit, 25)):
            rows.append({
                "RecordID": f"SIM-{table}-{i+1:04d}",
                "ReferenceNo": f"REF-{1000 + i}",
                "Amount": round(1500 + i * 237.5, 2),
                "TransactionDate": "2026-06-01",
                "Description": f"Simulated {table} record {i+1}",
            })
        return {"columns": columns, "rows": rows, "count": len(rows), "mode": "simulated"}
