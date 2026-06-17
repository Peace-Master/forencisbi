import 'package:dio/dio.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:forensic_platform/core/providers/auth_provider.dart';
import 'package:forensic_platform/core/providers/session_guard.dart';

class PosFraudAlert {
  PosFraudAlert({
    required this.id,
    required this.transactionId,
    required this.transactionNumber,
    required this.cashierName,
    required this.amount,
    required this.riskLevel,
    required this.fraudScore,
    required this.reasons,
    required this.recommendation,
    required this.timestamp,
    required this.isReviewed,
    required this.isResolved,
  });

  final String id;
  final String transactionId;
  final String? transactionNumber;
  final String? cashierName;
  final double? amount;
  final String riskLevel;
  final int fraudScore;
  final List<String> reasons;
  final String recommendation;
  final DateTime timestamp;
  final bool isReviewed;
  final bool isResolved;

  factory PosFraudAlert.fromJson(Map<String, dynamic> json) {
    return PosFraudAlert(
      id: json['id']?.toString() ?? '',
      transactionId: json['transactionId']?.toString() ?? '',
      transactionNumber: json['transactionNumber'] as String?,
      cashierName: json['cashierName'] as String?,
      amount: (json['amount'] as num?)?.toDouble(),
      riskLevel: json['riskLevel'] as String? ?? 'NORMAL',
      fraudScore: json['fraudScore'] as int? ?? 0,
      reasons: (json['reasons'] as List<dynamic>? ?? []).map((e) => '$e').toList(),
      recommendation: json['recommendation'] as String? ?? '',
      timestamp: DateTime.tryParse(json['timestamp']?.toString() ?? '') ?? DateTime.now(),
      isReviewed: json['isReviewed'] as bool? ?? false,
      isResolved: json['isResolved'] as bool? ?? false,
    );
  }
}

class PosFraudSummary {
  PosFraudSummary({
    required this.highRisk,
    required this.mediumRisk,
    required this.lowRisk,
    required this.normalToday,
    required this.totalOpen,
  });

  final int highRisk;
  final int mediumRisk;
  final int lowRisk;
  final int normalToday;
  final int totalOpen;

  factory PosFraudSummary.fromJson(Map<String, dynamic> json) {
    return PosFraudSummary(
      highRisk: json['highRisk'] as int? ?? 0,
      mediumRisk: json['mediumRisk'] as int? ?? 0,
      lowRisk: json['lowRisk'] as int? ?? 0,
      normalToday: json['normalToday'] as int? ?? 0,
      totalOpen: json['totalOpen'] as int? ?? 0,
    );
  }
}

class PosFraudRepository {
  PosFraudRepository(this._dio);

  final Dio _dio;

  Future<PosFraudSummary> getSummary() async {
    final res = await _dio.get('/api/v1/pos/fraud-alerts/summary');
    return PosFraudSummary.fromJson(res.data['data'] as Map<String, dynamic>);
  }

  Future<List<PosFraudAlert>> listAlerts({String? riskLevel, bool unresolvedOnly = true}) async {
    final res = await _dio.get('/api/v1/pos/fraud-alerts', queryParameters: {
      if (riskLevel != null) 'riskLevel': riskLevel,
      'unresolvedOnly': unresolvedOnly,
      'pageSize': 50,
    });
    final data = res.data['data'] as Map<String, dynamic>;
    final items = data['items'] as List<dynamic>? ?? [];
    return items.map((e) => PosFraudAlert.fromJson(e as Map<String, dynamic>)).toList();
  }

  Future<Map<String, dynamic>> getTransaction(String id) async {
    final res = await _dio.get('/api/v1/pos/transactions/$id');
    return res.data['data'] as Map<String, dynamic>;
  }

  Future<void> markReviewed(String alertId) async {
    await _dio.post('/api/v1/pos/fraud-alerts/$alertId/review');
  }

  Future<void> resolveAlert(String alertId) async {
    await _dio.post('/api/v1/pos/fraud-alerts/$alertId/resolve');
  }
}

final posFraudRepositoryProvider = Provider<PosFraudRepository>((ref) {
  return PosFraudRepository(ref.watch(dioProvider));
});

final posFraudSummaryProvider = FutureProvider<PosFraudSummary>((ref) async {
  ensureAuthenticatedSession(ref.watch(authProvider));
  return ref.watch(posFraudRepositoryProvider).getSummary();
});

final posFraudAlertsProvider = FutureProvider<List<PosFraudAlert>>((ref) async {
  ensureAuthenticatedSession(ref.watch(authProvider));
  return ref.watch(posFraudRepositoryProvider).listAlerts();
});
