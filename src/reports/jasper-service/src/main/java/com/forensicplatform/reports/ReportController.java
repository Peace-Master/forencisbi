package com.forensicplatform.reports;

import org.springframework.http.HttpHeaders;
import org.springframework.http.MediaType;
import org.springframework.http.ResponseEntity;
import org.springframework.web.bind.annotation.*;

import java.util.List;
import java.util.Map;

@RestController
@RequestMapping("/api/v1/reports")
public class ReportController {
    private final ReportGenerationService reportService;

    public ReportController(ReportGenerationService reportService) {
        this.reportService = reportService;
    }

    @GetMapping("/health")
    public Map<String, Object> health() {
        return Map.of("status", "healthy", "engine", "JasperReports", "templates", reportService.listTemplates());
    }

    @GetMapping("/templates")
    public List<String> templates() {
        return reportService.listTemplates();
    }

    @PostMapping("/generate")
    public ResponseEntity<byte[]> generate(@RequestBody GenerateReportRequest request) throws Exception {
        byte[] content = reportService.generate(request);
        String format = request.format().toLowerCase();
        String mediaType = switch (format) {
            case "pdf" -> MediaType.APPLICATION_PDF_VALUE;
            case "xlsx", "excel" -> "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
            case "csv" -> "text/csv";
            default -> MediaType.APPLICATION_OCTET_STREAM_VALUE;
        };
        String extension = format.equals("excel") ? "xlsx" : (format.equals("xlsx") ? "xlsx" : format);
        String filename = request.template() + "." + extension;

        return ResponseEntity.ok()
                .header(HttpHeaders.CONTENT_DISPOSITION, "attachment; filename=\"" + filename + "\"")
                .contentType(MediaType.parseMediaType(mediaType))
                .body(content);
    }
}
