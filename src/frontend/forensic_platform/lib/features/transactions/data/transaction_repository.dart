import 'package:dio/dio.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:forensic_platform/core/providers/auth_provider.dart';
import 'package:forensic_platform/core/providers/session_guard.dart';

class PaymentTransaction {
  PaymentTransaction({
    required this.id,
    required this.paymentNumber,
    required this.invoiceNumber,
    required this.amount,
    required this.paymentDate,
    required this.vendorName,
    required this.isFlagged,
    this.flagReason,
    this.flaggedAt,
    this.flagSource,
    this.initiatedBy,
    this.approvedBy,
    this.sourceSystem,
    this.riskScore,
  });

  final String id;
  final String paymentNumber;
  final String? invoiceNumber;
  final num amount;
  final String? paymentDate;
  final String? vendorName;
  final bool isFlagged;
  final String? flagReason;
  final String? flaggedAt;
  final String? flagSource;
  final String? initiatedBy;
  final String? approvedBy;
  final String? sourceSystem;
  final num? riskScore;

  factory PaymentTransaction.fromJson(Map<String, dynamic> json) {
    return PaymentTransaction(
      id: json['id']?.toString() ?? '',
      paymentNumber: json['paymentNumber'] as String? ?? '',
      invoiceNumber: json['invoiceNumber'] as String?,
      amount: json['amount'] as num? ?? 0,
      paymentDate: json['paymentDate']?.toString(),
      vendorName: json['vendorName'] as String?,
      isFlagged: json['isFlagged'] as bool? ?? false,
      flagReason: json['flagReason'] as String?,
      flaggedAt: json['flaggedAt']?.toString(),
      flagSource: json['flagSource'] as String?,
      initiatedBy: json['initiatedBy'] as String?,
      approvedBy: json['approvedBy'] as String?,
      sourceSystem: json['sourceSystem'] as String?,
      riskScore: json['riskScore'] as num?,
    );
  }
}

class TransactionRepository {
  TransactionRepository(this._dio);

  final Dio _dio;

  Future<({List<PaymentTransaction> items, int total})> listPayments({
    int page = 1,
    bool flaggedOnly = false,
  }) async {
    final res = await _dio.get('/api/v1/payments', queryParameters: {
      'page': page,
      'pageSize': 50,
      if (flaggedOnly) 'flaggedOnly': true,
    });
    final data = res.data['data'] as Map<String, dynamic>;
    final items = (data['items'] as List<dynamic>)
        .map((e) => PaymentTransaction.fromJson(e as Map<String, dynamic>))
        .toList();
    return (items: items, total: data['total'] as int? ?? items.length);
  }

  Future<void> flagPayment(String id, String reason) async {
    await _dio.post('/api/v1/payments/$id/flag', data: {'reason': reason});
  }

  Future<void> unflagPayment(String id, {String? reason}) async {
    await _dio.post('/api/v1/payments/$id/unflag', data: {'reason': reason});
  }
}

final transactionRepositoryProvider = Provider<TransactionRepository>((ref) {
  return TransactionRepository(ref.watch(dioProvider));
});

final flaggedTransactionsProvider = FutureProvider<List<PaymentTransaction>>((ref) async {
  ensureAuthenticatedSession(ref.watch(authProvider));
  final result = await ref.watch(transactionRepositoryProvider).listPayments(flaggedOnly: true);
  return result.items;
});

final allTransactionsProvider = FutureProvider.family<List<PaymentTransaction>, bool>((ref, flaggedOnly) async {
  ensureAuthenticatedSession(ref.watch(authProvider));
  final result = await ref.watch(transactionRepositoryProvider).listPayments(flaggedOnly: flaggedOnly);
  return result.items;
});
