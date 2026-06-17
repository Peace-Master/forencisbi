import 'package:dio/dio.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:forensic_platform/core/providers/auth_provider.dart';
import 'package:forensic_platform/core/providers/session_guard.dart';

class AuditTrailEntry {
  AuditTrailEntry({
    required this.id,
    required this.action,
    required this.entityType,
    required this.timestamp,
    this.entityId,
    this.oldValues,
    this.newValues,
    this.userId,
  });

  final String id;
  final String action;
  final String entityType;
  final String? entityId;
  final String? oldValues;
  final String? newValues;
  final String? userId;
  final DateTime? timestamp;

  factory AuditTrailEntry.fromJson(Map<String, dynamic> json) {
    return AuditTrailEntry(
      id: json['id']?.toString() ?? '',
      action: json['action'] as String? ?? '',
      entityType: json['entityType'] as String? ?? '',
      entityId: json['entityId']?.toString(),
      oldValues: json['oldValues'] as String?,
      newValues: json['newValues'] as String?,
      userId: json['userId']?.toString(),
      timestamp: DateTime.tryParse(json['timestamp']?.toString() ?? ''),
    );
  }
}

class AuditTrailRepository {
  AuditTrailRepository(this._dio);

  final Dio _dio;

  Future<List<AuditTrailEntry>> listEntries({String? entityType, String? action}) async {
    final res = await _dio.get('/api/v1/audit-trail', queryParameters: {
      'pageSize': 100,
      if (entityType != null) 'entityType': entityType,
      if (action != null) 'action': action,
    });
    final data = res.data['data'] as Map<String, dynamic>;
    return (data['items'] as List<dynamic>)
        .map((e) => AuditTrailEntry.fromJson(e as Map<String, dynamic>))
        .toList();
  }

  Future<Map<String, dynamic>> getSummary() async {
    final res = await _dio.get('/api/v1/audit-trail/summary');
    return res.data['data'] as Map<String, dynamic>;
  }
}

final auditTrailRepositoryProvider = Provider<AuditTrailRepository>((ref) {
  return AuditTrailRepository(ref.watch(dioProvider));
});

final auditTrailProvider = FutureProvider<List<AuditTrailEntry>>((ref) async {
  ensureAuthenticatedSession(ref.watch(authProvider));
  return ref.watch(auditTrailRepositoryProvider).listEntries();
});

final auditTrailSummaryProvider = FutureProvider<Map<String, dynamic>>((ref) async {
  ensureAuthenticatedSession(ref.watch(authProvider));
  return ref.watch(auditTrailRepositoryProvider).getSummary();
});
