import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:forensic_platform/core/providers/auth_provider.dart';
import 'package:forensic_platform/core/providers/session_guard.dart';
import 'package:forensic_platform/shared/widgets/api_error_view.dart';
import 'package:forensic_platform/shared/widgets/no_data_source_empty_state.dart';
import 'package:fl_chart/fl_chart.dart';

final dashboardProvider = FutureProvider<Map<String, dynamic>>((ref) async {
  ensureAuthenticatedSession(ref.watch(authProvider));
  final dio = ref.watch(dioProvider);
  final response = await dio.get('/api/v1/dashboard');
  return response.data['data'] as Map<String, dynamic>;
});

class DashboardScreen extends ConsumerWidget {
  const DashboardScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final dashboardAsync = ref.watch(dashboardProvider);
    return Scaffold(
      appBar: AppBar(title: const Text('Dashboard')),
      body: dashboardAsync.when(
        loading: () => const Center(child: CircularProgressIndicator()),
        error: (e, _) => ApiErrorView(
          message: friendlyApiError(e),
          onRetry: () => ref.invalidate(dashboardProvider),
        ),
        data: (data) => _DashboardContent(data: data),
      ),
    );
  }
}

class _DashboardContent extends StatelessWidget {
  const _DashboardContent({required this.data});
  final Map<String, dynamic> data;

  @override
  Widget build(BuildContext context) {
    final hasDataSource = data['hasDataSource'] as bool? ?? true;
    if (!hasDataSource) {
      return const NoDataSourceEmptyState(
        title: 'No data source connected',
        message:
            'Connect an ERP, database, or folder import to import transactions. Dashboard metrics appear after a data source is active and synced.',
      );
    }

    final theme = Theme.of(context);
    final metrics = [
      ('Transactions', '${data['totalTransactions'] ?? 0}', Icons.receipt_long, Colors.blue),
      ('Active Alerts', '${data['activeAlerts'] ?? 0}', Icons.warning_amber, Colors.orange),
      ('Open Cases', '${data['openCases'] ?? 0}', Icons.folder_open, Colors.purple),
      ('Compliance', '${data['complianceScore'] ?? 0}%', Icons.verified, Colors.green),
    ];

    return SingleChildScrollView(
      padding: const EdgeInsets.all(24),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Wrap(
            spacing: 16,
            runSpacing: 16,
            children: metrics.map((m) => SizedBox(
              width: 220,
              child: Card(
                child: Padding(
                  padding: const EdgeInsets.all(20),
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Icon(m.$3, color: m.$4),
                      const SizedBox(height: 8),
                      Text(m.$1, style: theme.textTheme.bodySmall),
                      Text(m.$2, style: theme.textTheme.headlineMedium?.copyWith(fontWeight: FontWeight.bold)),
                    ],
                  ),
                ),
              ),
            )).toList(),
          ),
          const SizedBox(height: 24),
          Row(
            children: [
              Expanded(child: Card(
                child: Padding(
                  padding: const EdgeInsets.all(20),
                  child: Column(crossAxisAlignment: CrossAxisAlignment.start, children: [
                    Text('Budget Performance', style: theme.textTheme.titleMedium),
                    const SizedBox(height: 16),
                    SizedBox(
                      height: 200,
                      child: PieChart(PieChartData(sections: [
                        PieChartSectionData(value: (data['budgetSpent'] as num?)?.toDouble() ?? 0, title: 'Spent', color: Colors.red, radius: 60),
                        PieChartSectionData(value: ((data['budgetAllocated'] as num?)?.toDouble() ?? 1) - ((data['budgetSpent'] as num?)?.toDouble() ?? 0), title: 'Remaining', color: Colors.green, radius: 60),
                      ])),
                    ),
                  ]),
                ),
              )),
              const SizedBox(width: 16),
              Expanded(child: Card(
                child: Padding(
                  padding: const EdgeInsets.all(20),
                  child: Column(crossAxisAlignment: CrossAxisAlignment.start, children: [
                    Text('Risk Indicators', style: theme.textTheme.titleMedium),
                    const SizedBox(height: 16),
                    _RiskRow('Duplicate Payments', '${data['duplicatePayments'] ?? 0}'),
                    _RiskRow('SoD Violations', '${data['sodViolations'] ?? 0}'),
                    _RiskRow('Critical Alerts', '${data['criticalAlerts'] ?? 0}'),
                  ]),
                ),
              )),
            ],
          ),
        ],
      ),
    );
  }
}

class _RiskRow extends StatelessWidget {
  const _RiskRow(this.label, this.value);
  final String label, value;
  @override
  Widget build(BuildContext context) => Padding(
    padding: const EdgeInsets.symmetric(vertical: 8),
    child: Row(mainAxisAlignment: MainAxisAlignment.spaceBetween, children: [Text(label), Text(value, style: const TextStyle(fontWeight: FontWeight.bold))]),
  );
}
