import 'dart:typed_data';
import 'package:dio/dio.dart';
import 'package:flutter/foundation.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:forensic_platform/core/providers/auth_provider.dart';
import 'report_download_stub.dart'
    if (dart.library.html) 'report_download_web.dart'
    if (dart.library.io) 'report_download_io.dart' as download;

enum ReportFormat { pdf, excel, csv }

class ShareReportResult {
  ShareReportResult({
    required this.sentCount,
    required this.recipientEmails,
    required this.reportName,
  });

  final int sentCount;
  final List<String> recipientEmails;
  final String reportName;

  factory ShareReportResult.fromJson(Map<String, dynamic> json) {
    return ShareReportResult(
      sentCount: json['sentCount'] as int? ?? 0,
      recipientEmails: (json['recipientEmails'] as List<dynamic>? ?? []).cast<String>(),
      reportName: json['reportName'] as String? ?? '',
    );
  }
}

class ReportDefinition {
  ReportDefinition({
    required this.id,
    required this.name,
    required this.description,
    required this.template,
    required this.reportType,
    required this.reportTypeKey,
  });

  final String id;
  final String name;
  final String description;
  final String template;
  final int reportType;
  final String reportTypeKey;

  factory ReportDefinition.fromJson(Map<String, dynamic> json) {
    final raw = json['reportType'];
    if (raw is int) {
      return ReportDefinition(
        id: json['id'] as String,
        name: json['name'] as String,
        description: json['description'] as String,
        template: json['template'] as String,
        reportType: raw,
        reportTypeKey: _reportTypeKeyFromInt(raw),
      );
    }

    final key = raw?.toString() ?? 'FraudReport';
    return ReportDefinition(
      id: json['id'] as String,
      name: json['name'] as String,
      description: json['description'] as String,
      template: json['template'] as String,
      reportType: _reportTypeIntFromKey(key),
      reportTypeKey: key,
    );
  }

  static int _reportTypeIntFromKey(String key) => switch (key) {
        'FraudReport' => 1,
        'AuditReport' => 2,
        'VendorRiskReport' => 3,
        'BudgetReport' => 4,
        'ProcurementComplianceReport' => 5,
        'SodComplianceReport' => 6,
        'PayrollFraudReport' => 7,
        'ExecutiveDashboard' => 8,
        _ => int.tryParse(key) ?? 1,
      };

  static String _reportTypeKeyFromInt(int value) => switch (value) {
        1 => 'FraudReport',
        2 => 'AuditReport',
        3 => 'VendorRiskReport',
        4 => 'BudgetReport',
        5 => 'ProcurementComplianceReport',
        6 => 'SodComplianceReport',
        7 => 'PayrollFraudReport',
        8 => 'ExecutiveDashboard',
        _ => '$value',
      };
}

class ReportRepository {
  ReportRepository(this._dio);
  final Dio _dio;

  Future<List<ReportDefinition>> listReports() async {
    final response = await _dio.get('/api/v1/reports');
    final data = response.data['data'] as List<dynamic>;
    return data.map((item) => ReportDefinition.fromJson(item as Map<String, dynamic>)).toList();
  }

  Future<String> downloadReport({required ReportDefinition report, required ReportFormat format}) async {
    final formatParam = switch (format) {
      ReportFormat.pdf => 'Pdf',
      ReportFormat.excel => 'Excel',
      ReportFormat.csv => 'Csv',
    };

    try {
      final response = await _dio.get(
        '/api/v1/reports/${report.reportTypeKey}/generate',
        queryParameters: {'format': formatParam},
        options: Options(responseType: ResponseType.bytes),
      );

      final data = response.data;
      final Uint8List bytes;
      if (data is Uint8List) {
        bytes = data;
      } else if (data is List<int>) {
        bytes = Uint8List.fromList(data);
      } else {
        throw Exception('Unexpected report response format');
      }

      if (bytes.isEmpty) throw Exception('Empty report response');

      final ext = switch (format) {
        ReportFormat.pdf => 'pdf',
        ReportFormat.excel => 'xlsx',
        ReportFormat.csv => 'csv',
      };

      final contentType = response.headers.value('content-type') ?? 'application/octet-stream';
      final disposition = response.headers.value('content-disposition');
      var filename = '${report.template}_${DateTime.now().toIso8601String().substring(0, 10)}.$ext';
      if (disposition != null && disposition.contains('filename=')) {
        filename = disposition.split('filename=').last.replaceAll('"', '').trim();
      }

      return download.saveReportFile(bytes, filename, contentType);
    } on DioException catch (e) {
      final message = _extractApiError(e);
      throw Exception(message);
    }
  }

  String _extractApiError(DioException e) {
    final data = e.response?.data;
    if (data is Map && data['message'] != null) return data['message'].toString();
    if (data is List<int> || data is Uint8List) {
      try {
        final text = String.fromCharCodes(data is Uint8List ? data : data as List<int>);
        return text.length > 200 ? '${text.substring(0, 200)}...' : text;
      } catch (_) {}
    }
    return e.message ?? 'Report download failed';
  }

  String _formatParam(ReportFormat format) => switch (format) {
        ReportFormat.pdf => 'Pdf',
        ReportFormat.excel => 'Excel',
        ReportFormat.csv => 'Csv',
      };

  Future<ShareReportResult> shareReportByEmail({
    required ReportDefinition report,
    required ReportFormat format,
    required List<String> userIds,
    String? message,
  }) async {
    try {
      final response = await _dio.post(
        '/api/v1/reports/${report.reportTypeKey}/share',
        data: {
          'userIds': userIds,
          'format': _formatParam(format),
          'message': message,
        },
      );
      final data = response.data['data'] as Map<String, dynamic>;
      return ShareReportResult.fromJson(data);
    } on DioException catch (e) {
      throw Exception(_extractApiError(e));
    }
  }
}

final reportRepositoryProvider = Provider<ReportRepository>((ref) {
  return ReportRepository(ref.watch(dioProvider));
});
