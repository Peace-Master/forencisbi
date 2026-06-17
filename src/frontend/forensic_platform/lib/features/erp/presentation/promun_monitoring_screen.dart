import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:forensic_platform/features/erp/data/promun_repository.dart';

class PromunMonitoringScreen extends ConsumerWidget {
  const PromunMonitoringScreen({super.key, required this.connectionId});
  final String connectionId;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final dashboardAsync = ref.watch(_dashboardProvider(connectionId));
    return Scaffold(
      appBar: AppBar(
        title: const Text('ODBC Integration Monitor'),
        actions: [
          IconButton(
            icon: const Icon(Icons.sync),
            onPressed: () async {
              await ref.read(promunRepositoryProvider).runSync(connectionId);
              ref.invalidate(_dashboardProvider(connectionId));
            },
          ),
        ],
      ),
      body: dashboardAsync.when(
        loading: () => const Center(child: CircularProgressIndicator()),
        error: (e, _) => Center(child: Text('Error: $e')),
        data: (d) => _DashboardView(data: d),
      ),
    );
  }
}

class _DashboardView extends StatelessWidget {
  const _DashboardView({required this.data});
  final Map<String, dynamic> data;

  @override
  Widget build(BuildContext context) {
    final history = (data['history'] as List<dynamic>? ?? []);
    return SingleChildScrollView(
      padding: const EdgeInsets.all(24),
      child: Column(crossAxisAlignment: CrossAxisAlignment.start, children: [
        Text(data['connectionName'] ?? 'Promun Connection', style: Theme.of(context).textTheme.headlineSmall),
        const SizedBox(height: 8),
        Chip(
          label: Text(data['isConnected'] == true ? 'Connected' : 'Disconnected'),
          backgroundColor: data['isConnected'] == true ? Colors.green.shade100 : Colors.red.shade100,
        ),
        Text(data['connectionStatus'] ?? ''),
        const SizedBox(height: 24),
        Wrap(spacing: 16, runSpacing: 16, children: [
          _MetricCard('Records Imported', '${data['recordsImported'] ?? 0}', Icons.download),
          _MetricCard('Failed Records', '${data['recordsFailed'] ?? 0}', Icons.error_outline),
          _MetricCard('Data Quality', '${data['dataQualityScore'] ?? 0}%', Icons.verified),
          _MetricCard('Health Score', '${data['integrationHealthScore'] ?? 0}%', Icons.monitor_heart),
        ]),
        const SizedBox(height: 24),
        Text('Synchronization History', style: Theme.of(context).textTheme.titleMedium),
        const SizedBox(height: 8),
        ...history.map((h) {
          final item = h as Map<String, dynamic>;
          return Card(
            child: ListTile(
              title: Text('${item['status']} - ${item['recordsImported']} imported'),
              subtitle: Text('Failed: ${item['recordsFailed']} | Quality: ${item['dataQualityScore']}%'),
              trailing: Text('${item['startedAt']}'.substring(0, 16)),
            ),
          );
        }),
      ]),
    );
  }
}

class _MetricCard extends StatelessWidget {
  const _MetricCard(this.label, this.value, this.icon);
  final String label, value;
  final IconData icon;

  @override
  Widget build(BuildContext context) => SizedBox(
    width: 180,
    child: Card(
      child: Padding(
        padding: const EdgeInsets.all(16),
        child: Column(crossAxisAlignment: CrossAxisAlignment.start, children: [
          Icon(icon, color: Theme.of(context).colorScheme.primary),
          const SizedBox(height: 8),
          Text(label, style: Theme.of(context).textTheme.bodySmall),
          Text(value, style: Theme.of(context).textTheme.headlineSmall),
        ]),
      ),
    ),
  );
}

final _dashboardProvider = FutureProvider.family<Map<String, dynamic>, String>((ref, connectionId) async {
  return ref.read(promunRepositoryProvider).getDashboard(connectionId);
});
