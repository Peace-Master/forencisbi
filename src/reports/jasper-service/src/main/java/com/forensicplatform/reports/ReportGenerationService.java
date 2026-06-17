package com.forensicplatform.reports;

import net.sf.jasperreports.engine.*;
import net.sf.jasperreports.engine.data.JRMapCollectionDataSource;
import net.sf.jasperreports.engine.export.JRCsvExporter;
import net.sf.jasperreports.engine.export.ooxml.JRXlsxExporter;
import net.sf.jasperreports.engine.util.JRLoader;
import net.sf.jasperreports.export.*;
import org.slf4j.Logger;
import org.slf4j.LoggerFactory;
import org.springframework.core.io.ClassPathResource;
import org.springframework.stereotype.Service;

import java.io.ByteArrayOutputStream;
import java.io.InputStream;
import java.util.*;
import java.util.concurrent.ConcurrentHashMap;

@Service
public class ReportGenerationService {
    private static final Logger log = LoggerFactory.getLogger(ReportGenerationService.class);
    private final Map<String, JasperReport> compiledCache = new ConcurrentHashMap<>();

    public byte[] generate(GenerateReportRequest request) throws Exception {
        String template = normalizeTemplate(request.template());
        String format = request.format().toLowerCase(Locale.ROOT);
        JasperReport jasperReport = getCompiledReport(template);

        Map<String, Object> params = new HashMap<>(request.parameters() != null ? request.parameters() : Map.of());
        params.putIfAbsent("REPORT_TITLE", humanize(template));
        params.putIfAbsent("GENERATED_AT", new Date());

        List<Map<String, ?>> rows = request.data() != null ? new ArrayList<>(request.data()) : List.of();
        if (rows.isEmpty()) {
            rows = List.of(Map.of("col1", "No data available", "col2", "-", "col3", "-", "col4", "-", "col5", "-"));
        }

        JRMapCollectionDataSource dataSource = new JRMapCollectionDataSource(rows);
        JasperPrint jasperPrint = JasperFillManager.fillReport(jasperReport, params, dataSource);

        return switch (format) {
            case "pdf" -> exportPdf(jasperPrint);
            case "xlsx", "excel" -> exportExcel(jasperPrint);
            case "csv" -> exportCsv(jasperPrint);
            default -> throw new IllegalArgumentException("Unsupported format: " + format);
        };
    }

    public List<String> listTemplates() {
        return List.of(
                "fraud_report", "audit_report", "vendor_risk_report", "budget_report",
                "procurement_compliance_report", "sod_compliance_report",
                "payroll_fraud_report", "executive_dashboard"
        );
    }

    private JasperReport getCompiledReport(String template) throws Exception {
        return compiledCache.computeIfAbsent(template, key -> {
            try {
                String jrxmlPath = "reports/" + key + ".jrxml";
                ClassPathResource resource = new ClassPathResource(jrxmlPath);
                if (!resource.exists()) {
                    jrxmlPath = "reports/tabular_report.jrxml";
                    resource = new ClassPathResource(jrxmlPath);
                }
                try (InputStream is = resource.getInputStream()) {
                    return JasperCompileManager.compileReport(is);
                }
            } catch (Exception e) {
                throw new RuntimeException("Failed to compile report template: " + key, e);
            }
        });
    }

    private byte[] exportPdf(JasperPrint print) throws JRException {
        return JasperExportManager.exportReportToPdf(print);
    }

    private byte[] exportExcel(JasperPrint print) throws JRException {
        ByteArrayOutputStream out = new ByteArrayOutputStream();
        JRXlsxExporter exporter = new JRXlsxExporter();
        exporter.setExporterInput(new SimpleExporterInput(print));
        exporter.setExporterOutput(new SimpleOutputStreamExporterOutput(out));
        SimpleXlsxReportConfiguration config = new SimpleXlsxReportConfiguration();
        config.setDetectCellType(true);
        config.setCollapseRowSpan(false);
        exporter.setConfiguration(config);
        exporter.exportReport();
        return out.toByteArray();
    }

    private byte[] exportCsv(JasperPrint print) throws JRException {
        ByteArrayOutputStream out = new ByteArrayOutputStream();
        JRCsvExporter exporter = new JRCsvExporter();
        exporter.setExporterInput(new SimpleExporterInput(print));
        exporter.setExporterOutput(new SimpleWriterExporterOutput(out));
        SimpleCsvExporterConfiguration config = new SimpleCsvExporterConfiguration();
        config.setWriteBOM(true);
        exporter.setConfiguration(config);
        exporter.exportReport();
        return out.toByteArray();
    }

    private static String normalizeTemplate(String template) {
        if (template == null || template.isBlank()) return "tabular_report";
        return template.toLowerCase(Locale.ROOT).replace(' ', '_').replace('-', '_');
    }

    private static String humanize(String template) {
        return Arrays.stream(template.split("_"))
                .map(s -> s.substring(0, 1).toUpperCase(Locale.ROOT) + s.substring(1))
                .reduce((a, b) -> a + " " + b)
                .orElse(template);
    }
}
