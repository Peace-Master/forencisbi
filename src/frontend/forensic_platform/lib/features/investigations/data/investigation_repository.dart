import 'package:dio/dio.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:forensic_platform/core/providers/auth_provider.dart';
import 'package:forensic_platform/core/providers/session_guard.dart';

class FlaggedReport {
  FlaggedReport({
    required this.id,
    required this.engine,
    required this.severity,
    required this.title,
    required this.description,
    required this.reportType,
    this.riskScore,
    this.createdAt,
  });

  final String id;
  final String engine;
  final String severity;
  final String title;
  final String description;
  final String reportType;
  final double? riskScore;
  final DateTime? createdAt;

  factory FlaggedReport.fromJson(Map<String, dynamic> json) {
    return FlaggedReport(
      id: json['id']?.toString() ?? '',
      engine: json['engine'] as String? ?? '',
      severity: json['severity'] as String? ?? '',
      title: json['title'] as String? ?? '',
      description: json['description'] as String? ?? '',
      reportType: json['reportType'] as String? ?? 'FraudReport',
      riskScore: (json['riskScore'] as num?)?.toDouble(),
      createdAt: DateTime.tryParse(json['createdAt']?.toString() ?? ''),
    );
  }
}

class CaseComment {
  CaseComment({
    required this.id,
    required this.content,
    required this.createdAt,
    this.authorUserId,
  });

  final String id;
  final String content;
  final DateTime? createdAt;
  final String? authorUserId;

  factory CaseComment.fromJson(Map<String, dynamic> json) {
    return CaseComment(
      id: json['id']?.toString() ?? '',
      content: json['content'] as String? ?? '',
      createdAt: DateTime.tryParse(json['createdAt']?.toString() ?? ''),
      authorUserId: json['authorUserId']?.toString(),
    );
  }
}

class RelatedReport {
  RelatedReport({
    required this.reportType,
    required this.name,
    required this.description,
  });

  final String reportType;
  final String name;
  final String description;

  factory RelatedReport.fromJson(Map<String, dynamic> json) {
    return RelatedReport(
      reportType: json['reportType'] as String? ?? 'FraudReport',
      name: json['name'] as String? ?? '',
      description: json['description'] as String? ?? '',
    );
  }
}

class InvestigationCaseSummary {
  InvestigationCaseSummary({
    required this.id,
    required this.caseNumber,
    required this.title,
    required this.description,
    required this.status,
    required this.priority,
    required this.flaggedReports,
    required this.comments,
    required this.relatedReports,
    this.findings,
    this.recommendations,
  });

  final String id;
  final String caseNumber;
  final String title;
  final String description;
  final String status;
  final String priority;
  final String? findings;
  final String? recommendations;
  final List<FlaggedReport> flaggedReports;
  final List<CaseComment> comments;
  final List<RelatedReport> relatedReports;

  factory InvestigationCaseSummary.fromJson(Map<String, dynamic> json) {
    return InvestigationCaseSummary(
      id: json['id']?.toString() ?? '',
      caseNumber: json['caseNumber'] as String? ?? '',
      title: json['title'] as String? ?? '',
      description: json['description'] as String? ?? '',
      status: json['status'] as String? ?? '',
      priority: json['priority'] as String? ?? '',
      findings: json['findings'] as String?,
      recommendations: json['recommendations'] as String?,
      flaggedReports: (json['flaggedReports'] as List<dynamic>? ?? [])
          .map((e) => FlaggedReport.fromJson(e as Map<String, dynamic>))
          .toList(),
      comments: (json['comments'] as List<dynamic>? ?? [])
          .map((e) => CaseComment.fromJson(e as Map<String, dynamic>))
          .toList(),
      relatedReports: (json['relatedReports'] as List<dynamic>? ?? [])
          .map((e) => RelatedReport.fromJson(e as Map<String, dynamic>))
          .toList(),
    );
  }
}

class InvestigationRepository {
  InvestigationRepository(this._dio);

  final Dio _dio;

  Future<List<InvestigationCaseSummary>> listCases() async {
    final res = await _dio.get('/api/v1/investigations');
    final data = res.data['data'] as List<dynamic>;
    return data.map((e) => InvestigationCaseSummary.fromJson(e as Map<String, dynamic>)).toList();
  }

  Future<void> createCase({required String title, required String description}) async {
    await _dio.post('/api/v1/investigations', data: {'title': title, 'description': description});
  }

  Future<void> addComment(String caseId, String content) async {
    await _dio.post('/api/v1/investigations/$caseId/notes', data: {'content': content});
  }
}

final investigationRepositoryProvider = Provider<InvestigationRepository>((ref) {
  return InvestigationRepository(ref.watch(dioProvider));
});

final investigationCasesProvider = FutureProvider<List<InvestigationCaseSummary>>((ref) async {
  ensureAuthenticatedSession(ref.watch(authProvider));
  return ref.watch(investigationRepositoryProvider).listCases();
});
