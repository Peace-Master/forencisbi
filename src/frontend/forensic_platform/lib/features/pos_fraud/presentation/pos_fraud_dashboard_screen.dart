import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:forensic_platform/core/providers/session_guard.dart';
import 'package:forensic_platform/features/pos_fraud/data/pos_fraud_repository.dart';
import 'package:forensic_platform/shared/widgets/api_error_view.dart';
import 'package:intl/intl.dart';

class PosFraudDashboardScreen extends ConsumerWidget {
  const PosFraudDashboardScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final summaryAsync = ref.watch(posFraudSummaryProvider);
    final alertsAsync = ref.watch(posFraudAlertsProvider);
    final theme = Theme.of(context);
    final dateFormat = DateFormat('dd MMM yyyy, HH:mm');

    return Scaffold(
      appBar: AppBar(
        title: const Text('POS Fraud Dashboard'),
        actions: [
          IconButton(
            icon: const Icon(Icons.refresh),
            tooltip: 'Refresh',
            onPressed: () {
              ref.invalidate(posFraudSummaryProvider);
              ref.invalidate(posFraudAlertsProvider);
            },
          ),
        ],
      ),
      body: summaryAsync.when(
        loading: () => const Center(child: CircularProgressIndicator()),
        error: (e, _) => ApiErrorView(
          message: friendlyApiError(e),
          onRetry: () => ref.invalidate(posFraudSummaryProvider),
        ),
        data: (summary) => alertsAsync.when(
          loading: () => const Center(child: CircularProgressIndicator()),
          error: (e, _) => ApiErrorView(
            message: friendlyApiError(e),
            onRetry: () => ref.invalidate(posFraudAlertsProvider),
          ),
          data: (alerts) => RefreshIndicator(
            onRefresh: () async {
              ref.invalidate(posFraudSummaryProvider);
              ref.invalidate(posFraudAlertsProvider);
              await ref.read(posFraudAlertsProvider.future);
            },
            child: ListView(
              padding: const EdgeInsets.all(24),
              children: [
                Text('Risk Overview', style: theme.textTheme.titleLarge),
                const SizedBox(height: 16),
                Wrap(
                  spacing: 12,
                  runSpacing: 12,
                  children: [
                    _RiskSummaryCard(
                      emoji: '🔴',
                      label: 'High Risk',
                      count: summary.highRisk,
                      color: Colors.red.shade100,
                      textColor: Colors.red.shade900,
                    ),
                    _RiskSummaryCard(
                      emoji: '🟠',
                      label: 'Medium Risk',
                      count: summary.mediumRisk,
                      color: Colors.orange.shade100,
                      textColor: Colors.orange.shade900,
                    ),
                    _RiskSummaryCard(
                      emoji: '🟡',
                      label: 'Low Risk',
                      count: summary.lowRisk,
                      color: Colors.amber.shade100,
                      textColor: Colors.amber.shade900,
                    ),
                    _RiskSummaryCard(
                      emoji: '⚪',
                      label: 'Normal Today',
                      count: summary.normalToday,
                      color: theme.colorScheme.surfaceContainerHighest,
                      textColor: theme.colorScheme.onSurfaceVariant,
                    ),
                  ],
                ),
                const SizedBox(height: 28),
                Row(
                  children: [
                    Text('Flagged Transactions', style: theme.textTheme.titleLarge),
                    const Spacer(),
                    Text('${summary.totalOpen} open alerts', style: theme.textTheme.bodySmall),
                  ],
                ),
                const SizedBox(height: 12),
                if (alerts.isEmpty)
                  Card(
                    child: Padding(
                      padding: const EdgeInsets.all(24),
                      child: Column(
                        children: [
                          Icon(Icons.verified_user_outlined, size: 48, color: theme.colorScheme.outline),
                          const SizedBox(height: 12),
                          Text('No open fraud alerts', style: theme.textTheme.titleMedium),
                          const SizedBox(height: 8),
                          Text(
                            'POS transactions are analysed automatically after completion. Flagged sales will appear here with clear explanations.',
                            textAlign: TextAlign.center,
                            style: theme.textTheme.bodyMedium?.copyWith(color: theme.colorScheme.onSurfaceVariant),
                          ),
                        ],
                      ),
                    ),
                  )
                else
                  ...alerts.map((alert) => _FraudAlertCard(
                        alert: alert,
                        dateFormat: dateFormat,
                        onViewTransaction: () => _showTransaction(context, ref, alert.transactionId),
                        onReview: () => _markReviewed(ref, alert.id),
                        onResolve: () => _resolve(ref, alert.id),
                      )),
              ],
            ),
          ),
        ),
      ),
    );
  }

  Future<void> _showTransaction(BuildContext context, WidgetRef ref, String transactionId) async {
    try {
      final tx = await ref.read(posFraudRepositoryProvider).getTransaction(transactionId);
      if (!context.mounted) return;
      showDialog<void>(
        context: context,
        builder: (ctx) => AlertDialog(
          title: Text('Transaction ${tx['transactionNumber'] ?? ''}'),
          content: SingleChildScrollView(
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              mainAxisSize: MainAxisSize.min,
              children: [
                _DetailRow('Cashier', '${tx['cashierName']}'),
                _DetailRow('Amount', '${tx['amount']}'),
                _DetailRow('Kind', '${tx['kind']}'),
                _DetailRow('Payment', '${tx['paymentMethod']}'),
                _DetailRow('Risk', '${tx['riskLevel']}'),
                _DetailRow('Fraud Score', '${tx['fraudScore']}'),
                _DetailRow('Processed', '${tx['processedAt']}'),
              ],
            ),
          ),
          actions: [
            TextButton(onPressed: () => Navigator.pop(ctx), child: const Text('Close')),
          ],
        ),
      );
    } catch (e) {
      if (context.mounted) {
        ScaffoldMessenger.of(context).showSnackBar(
          SnackBar(content: Text(friendlyApiError(e))),
        );
      }
    }
  }

  Future<void> _markReviewed(WidgetRef ref, String alertId) async {
    await ref.read(posFraudRepositoryProvider).markReviewed(alertId);
    ref.invalidate(posFraudSummaryProvider);
    ref.invalidate(posFraudAlertsProvider);
  }

  Future<void> _resolve(WidgetRef ref, String alertId) async {
    await ref.read(posFraudRepositoryProvider).resolveAlert(alertId);
    ref.invalidate(posFraudSummaryProvider);
    ref.invalidate(posFraudAlertsProvider);
  }
}

class _RiskSummaryCard extends StatelessWidget {
  const _RiskSummaryCard({
    required this.emoji,
    required this.label,
    required this.count,
    required this.color,
    required this.textColor,
  });

  final String emoji;
  final String label;
  final int count;
  final Color color;
  final Color textColor;

  @override
  Widget build(BuildContext context) {
    return SizedBox(
      width: 160,
      child: Card(
        color: color,
        child: Padding(
          padding: const EdgeInsets.all(16),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Text(emoji, style: const TextStyle(fontSize: 24)),
              const SizedBox(height: 8),
              Text(label, style: TextStyle(color: textColor, fontWeight: FontWeight.w600)),
              Text('$count', style: Theme.of(context).textTheme.headlineMedium?.copyWith(color: textColor)),
            ],
          ),
        ),
      ),
    );
  }
}

class _FraudAlertCard extends StatelessWidget {
  const _FraudAlertCard({
    required this.alert,
    required this.dateFormat,
    required this.onViewTransaction,
    required this.onReview,
    required this.onResolve,
  });

  final PosFraudAlert alert;
  final DateFormat dateFormat;
  final VoidCallback onViewTransaction;
  final VoidCallback onReview;
  final VoidCallback onResolve;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final riskColor = _riskColor(alert.riskLevel);

    return Card(
      margin: const EdgeInsets.only(bottom: 16),
      child: Padding(
        padding: const EdgeInsets.all(20),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Row(
              children: [
                Container(
                  padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 4),
                  decoration: BoxDecoration(
                    color: riskColor.withValues(alpha: 0.15),
                    borderRadius: BorderRadius.circular(8),
                  ),
                  child: Text(
                    alert.riskLevel,
                    style: TextStyle(color: riskColor, fontWeight: FontWeight.bold),
                  ),
                ),
                const Spacer(),
                Text('Score: ${alert.fraudScore}', style: theme.textTheme.titleSmall),
              ],
            ),
            const SizedBox(height: 12),
            Text('Transaction ${alert.transactionNumber ?? alert.transactionId}', style: theme.textTheme.titleMedium),
            const SizedBox(height: 4),
            Text(
              'Cashier: ${alert.cashierName ?? 'Unknown'} · Amount: ${alert.amount?.toStringAsFixed(2) ?? '—'} · ${dateFormat.format(alert.timestamp.toLocal())}',
              style: theme.textTheme.bodySmall?.copyWith(color: theme.colorScheme.onSurfaceVariant),
            ),
            const SizedBox(height: 16),
            Text('Reasons', style: theme.textTheme.titleSmall),
            const SizedBox(height: 8),
            ...alert.reasons.map(
              (reason) => Padding(
                padding: const EdgeInsets.only(bottom: 4),
                child: Row(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    const Text('• '),
                    Expanded(child: Text(reason)),
                  ],
                ),
              ),
            ),
            const SizedBox(height: 12),
            Container(
              width: double.infinity,
              padding: const EdgeInsets.all(12),
              decoration: BoxDecoration(
                color: theme.colorScheme.surfaceContainerHighest,
                borderRadius: BorderRadius.circular(8),
              ),
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Text('Recommendation', style: theme.textTheme.labelLarge),
                  const SizedBox(height: 4),
                  Text(alert.recommendation),
                ],
              ),
            ),
            const SizedBox(height: 16),
            Wrap(
              spacing: 8,
              runSpacing: 8,
              children: [
                OutlinedButton.icon(
                  onPressed: onViewTransaction,
                  icon: const Icon(Icons.receipt_long),
                  label: const Text('View Transaction'),
                ),
                if (!alert.isReviewed)
                  OutlinedButton.icon(
                    onPressed: onReview,
                    icon: const Icon(Icons.visibility),
                    label: const Text('Mark Reviewed'),
                  ),
                if (!alert.isResolved)
                  FilledButton.icon(
                    onPressed: onResolve,
                    icon: const Icon(Icons.check_circle_outline),
                    label: const Text('Resolve Alert'),
                  ),
                if (alert.isResolved)
                  Chip(
                    label: const Text('Resolved'),
                    avatar: Icon(Icons.check, size: 18, color: Colors.green.shade700),
                  ),
              ],
            ),
          ],
        ),
      ),
    );
  }

  Color _riskColor(String level) {
    if (level.contains('HIGH')) return Colors.red;
    if (level.contains('MEDIUM')) return Colors.orange;
    if (level.contains('LOW')) return Colors.amber.shade800;
    return Colors.grey;
  }
}

class _DetailRow extends StatelessWidget {
  const _DetailRow(this.label, this.value);
  final String label;
  final String value;

  @override
  Widget build(BuildContext context) {
    return Padding(
      padding: const EdgeInsets.symmetric(vertical: 4),
      child: Row(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          SizedBox(width: 100, child: Text(label, style: const TextStyle(fontWeight: FontWeight.w600))),
          Expanded(child: Text(value)),
        ],
      ),
    );
  }
}
