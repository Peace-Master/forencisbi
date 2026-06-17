package com.forensicplatform.reports;

import java.util.List;
import java.util.Map;

public record GenerateReportRequest(
        String template,
        String format,
        Map<String, Object> parameters,
        List<Map<String, Object>> data
) {}
