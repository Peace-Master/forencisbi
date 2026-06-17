import 'dart:convert';

import 'dart:typed_data';

import 'package:dio/dio.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:forensic_platform/core/providers/auth_provider.dart';
import 'package:forensic_platform/features/reports/data/report_download_stub.dart'
    if (dart.library.html) 'package:forensic_platform/features/reports/data/report_download_web.dart'
    if (dart.library.io) 'package:forensic_platform/features/reports/data/report_download_io.dart' as download;
class AnalyticsEngineRun {
  AnalyticsEngineRun({
    required this.runId,
    required this.engine,
    required this.findingsCount,
    required this.summary,
    this.reportId,
    this.emailedTo = 0,
  });

  final String? runId;
  final String engine;
  final int findingsCount;
  final Map<String, dynamic> summary;
  final String? reportId;
  final int emailedTo;
}

class ForensicAlertItem {
  ForensicAlertItem({
    required this.id,
    required this.title,
    required this.description,
    required this.severity,
    required this.engine,
    required this.riskScore,
    required this.isResolved,
    required this.createdAt,
  });

  final String id;
  final String title;
  final String description;
  final String severity;
  final String engine;
  final double? riskScore;
  final bool isResolved;
  final DateTime? createdAt;

  factory ForensicAlertItem.fromJson(Map<String, dynamic> json) {
    return ForensicAlertItem(
      id: '${json['id']}',
      title: json['title'] as String? ?? 'Untitled alert',
      description: json['description'] as String? ?? '',
      severity: json['severity'] as String? ?? 'Medium',
      engine: json['engine'] as String? ?? '',
      riskScore: (json['riskScore'] as num?)?.toDouble(),
      isResolved: json['isResolved'] as bool? ?? false,
      createdAt: json['createdAt'] != null ? DateTime.tryParse('${json['createdAt']}') : null,
    );
  }
}

class AnalyticsRepository {
  AnalyticsRepository(this._dio);

  final Dio _dio;

  Future<List<String>> listEngines() async {
    final res = await _dio.get('/api/v1/analytics/engines');
    return List<String>.from(res.data['data'] as List<dynamic>);
  }

  Future<AnalyticsEngineRun> runEngine(String engine) async {
    final res = await _dio.post('/api/v1/analytics/run/$engine');
    final data = res.data['data'] as Map<String, dynamic>;
    final summaryRaw = data['summaryJson'] as String? ?? '{}';
    Map<String, dynamic> summary = {};
    try {
      summary = Map<String, dynamic>.from(jsonDecode(summaryRaw) as Map);
    } catch (_) {}

    return AnalyticsEngineRun(
      runId: data['runId']?.toString(),
      engine: data['engineType'] as String? ?? engine,
      findingsCount: data['findingsCount'] as int? ?? 0,
      summary: summary,
      reportId: data['reportId']?.toString(),
      emailedTo: data['emailedTo'] as int? ?? 0,
    );
  }

  Future<AnalyticsEngineRun> runAllEngines() async {
    final res = await _dio.post('/api/v1/analytics/run-all');
    final data = res.data['data'] as Map<String, dynamic>;
    final summaryRaw = data['summaryJson'] as String? ?? '{}';
    Map<String, dynamic> summary = {};
    try {
      summary = Map<String, dynamic>.from(jsonDecode(summaryRaw) as Map);
    } catch (_) {}

    return AnalyticsEngineRun(
      runId: data['runId']?.toString(),
      engine: data['engineType'] as String? ?? 'AllEngines',
      findingsCount: data['findingsCount'] as int? ?? 0,
      summary: summary,
      reportId: data['reportId']?.toString(),
      emailedTo: data['emailedTo'] as int? ?? 0,
    );
  }

  Future<String> downloadReport(String reportId) async {
    final res = await _dio.get<List<int>>(
      '/api/v1/analytics/reports/$reportId/download',
      options: Options(responseType: ResponseType.bytes),
    );
    final bytes = Uint8List.fromList(res.data ?? const []);
    final disposition = res.headers.value('content-disposition') ?? '';
    final match = RegExp(r'filename="?([^";]+)"?').firstMatch(disposition);
    final filename = match?.group(1) ?? 'forensic_analytics_report.csv';
    return download.saveReportFile(bytes, filename, 'text/csv');
  }

  Future<List<ForensicAlertItem>> fetchAlertsForEngine(String engine, {int pageSize = 100}) async {
    final res = await _dio.get('/api/v1/alerts', queryParameters: {'page': 1, 'pageSize': pageSize});
    final payload = res.data['data'] as Map<String, dynamic>;
    final items = payload['items'] as List<dynamic>? ?? [];
    return items
        .map((e) => ForensicAlertItem.fromJson(e as Map<String, dynamic>))
        .where((a) => a.engine == engine)
        .toList();
  }
}

final analyticsRepositoryProvider = Provider<AnalyticsRepository>((ref) {
  return AnalyticsRepository(ref.watch(dioProvider));
});
