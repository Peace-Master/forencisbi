import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:forensic_platform/core/providers/auth_provider.dart';
import 'package:forensic_platform/core/providers/session_guard.dart';
import 'package:forensic_platform/features/analytics/data/analytics_repository.dart';
import 'package:forensic_platform/features/erp/data/erp_repository.dart';
import 'package:forensic_platform/shared/widgets/api_error_view.dart';
import 'package:forensic_platform/shared/widgets/no_data_source_empty_state.dart';
import 'package:intl/intl.dart';

class _EngineCatalog {
  const _EngineCatalog({
    required this.title,
    required this.description,
    required this.icon,
    required this.color,
  });

  final String title;
  final String description;
  final IconData icon;
  final Color color;

  static const Map<String, _EngineCatalog> byId = {
    'BenfordsLaw': _EngineCatalog(
      title: "Benford's Law",
      description: 'Detects unnatural digit patterns in payment amounts.',
      icon: Icons.bar_chart,
      color: Color(0xFF1565C0),
    ),
    'DuplicatePayment': _EngineCatalog(
      title: 'Duplicate Payments',
      description: 'Finds repeated or near-duplicate payment transactions.',
      icon: Icons.content_copy,
      color: Color(0xFF6A1B9A),
    ),
    'OrderSplitting': _EngineCatalog(
      title: 'Order Splitting',
      description: 'Identifies sub-threshold purchase order splitting.',
      icon: Icons.call_split,
      color: Color(0xFFEF6C00),
    ),
    'VendorRisk': _EngineCatalog(
      title: 'Vendor Risk',
      description: 'Highlights supplier concentration and risky vendors.',
      icon: Icons.business,
      color: Color(0xFF00897B),
    ),
    'SegregationOfDuties': _EngineCatalog(
      title: 'Segregation of Duties',
      description: 'Flags payments where initiator and approver match.',
      icon: Icons.security,
      color: Color(0xFFC62828),
    ),
    'PayrollFraud': _EngineCatalog(
      title: 'Payroll Fraud',
      description: 'Surfaces ghost workers and duplicate bank accounts.',
      icon: Icons.payments,
      color: Color(0xFFAD1457),
    ),
    'BudgetMonitoring': _EngineCatalog(
      title: 'Budget Monitoring',
      description: 'Tracks departmental budget overruns and utilisation.',
      icon: Icons.account_balance_wallet,
      color: Color(0xFF2E7D32),
    ),
    'AiRiskScoring': _EngineCatalog(
      title: 'AI Risk Scoring',
      description: 'Machine-learning risk ranking across transactions.',
      icon: Icons.psychology,
      color: Color(0xFF4527A0),
    ),
  };

  static _EngineCatalog forEngine(String id) =>
      byId[id] ??
      _EngineCatalog(
        title: id,
        description: 'Forensic analytics engine',
        icon: Icons.analytics,
        color: Colors.blueGrey,
      );
}

final analyticsEnginesProvider = FutureProvider<List<String>>((ref) async {
  ensureAuthenticatedSession(ref.watch(authProvider));
  return ref.watch(analyticsRepositoryProvider).listEngines();
});

class AnalyticsScreen extends ConsumerStatefulWidget {
  const AnalyticsScreen({super.key});

  @override
  ConsumerState<AnalyticsScreen> createState() => _AnalyticsScreenState();
}

class _AnalyticsScreenState extends ConsumerState<AnalyticsScreen> {
  String? _selectedEngine;
  String? _runningEngine;
  bool _runningAll = false;
  AnalyticsEngineRun? _lastRun;
  List<ForensicAlertItem> _alerts = [];
  String? _error;
  bool _downloadingReport = false;

  Future<void> _downloadReport(String reportId) async {
    setState(() => _downloadingReport = true);
    try {
      final path = await ref.read(analyticsRepositoryProvider).downloadReport(reportId);
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(content: Text('Report saved to $path')),
      );
    } catch (e) {
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(content: Text(friendlyApiError(e))),
      );
    } finally {
      if (mounted) setState(() => _downloadingReport = false);
    }
  }

  void _showReportDeliveredSnackBar(AnalyticsEngineRun result) {
    if (!mounted) return;
    final emailed = result.emailedTo > 0
        ? 'Detailed report emailed to ${result.emailedTo} user${result.emailedTo == 1 ? '' : 's'}.'
        : 'Report generated. Add users with deliverable email addresses to receive notifications.';
    ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(emailed)));
  }

  Future<void> _runEngine(String engine) async {
    setState(() {
      _runningEngine = engine;
      _selectedEngine = engine;
      _error = null;
      _lastRun = null;
      _alerts = [];
    });

    try {
      final repo = ref.read(analyticsRepositoryProvider);
      final result = await repo.runEngine(engine);
      final alerts = await repo.fetchAlertsForEngine(engine);
      if (!mounted) return;
      setState(() {
        _lastRun = result;
        _alerts = alerts;
      });
      _showReportDeliveredSnackBar(result);
    } catch (e) {
      if (!mounted) return;
      setState(() => _error = friendlyApiError(e));
    } finally {
      if (mounted) setState(() => _runningEngine = null);
    }
  }

  Future<void> _runAll(List<String> engines) async {
    setState(() {
      _runningAll = true;
      _error = null;
      _lastRun = null;
      _alerts = [];
      _selectedEngine = null;
    });

    try {
      final repo = ref.read(analyticsRepositoryProvider);
      setState(() => _runningEngine = 'AllEngines');
      final result = await repo.runAllEngines();

      if (!mounted) return;
      setState(() {
        _lastRun = result;
        _alerts = [];
      });
      _showReportDeliveredSnackBar(result);
    } catch (e) {
      if (!mounted) return;
      setState(() => _error = friendlyApiError(e));
    } finally {
      if (mounted) {
        setState(() {
          _runningEngine = null;
          _runningAll = false;
        });
      }
    }
  }

  @override
  Widget build(BuildContext context) {
    final connectionsAsync = ref.watch(erpConnectionsProvider);
    final enginesAsync = ref.watch(analyticsEnginesProvider);
    final theme = Theme.of(context);
    final isBusy = _runningEngine != null || _runningAll;

    return Scaffold(
      appBar: AppBar(
        title: const Text('Forensic Analytics'),
        actions: [
          connectionsAsync.maybeWhen(
            data: (connections) => connections.isEmpty
                ? const SizedBox.shrink()
                : enginesAsync.maybeWhen(
                    data: (engines) => TextButton.icon(
                      onPressed: isBusy ? null : () => _runAll(engines),
                      icon: const Icon(Icons.play_circle_outline),
                      label: const Text('Run All'),
                    ),
                    orElse: () => const SizedBox.shrink(),
                  ),
            orElse: () => const SizedBox.shrink(),
          ),
          const SizedBox(width: 8),
        ],
      ),
      body: connectionsAsync.when(
        loading: () => const Center(child: CircularProgressIndicator()),
        error: (e, _) => ApiErrorView(
          message: friendlyApiError(e),
          onRetry: () => ref.invalidate(erpConnectionsProvider),
        ),
        data: (connections) {
          if (connections.isEmpty) {
            return const NoDataSourceEmptyState(
              title: 'Analytics unavailable',
              message:
                  'Forensic engines analyse imported transaction data. Connect a data source and sync before running analytics.',
            );
          }

          return enginesAsync.when(
            loading: () => const Center(child: CircularProgressIndicator()),
            error: (e, _) => ApiErrorView(
              message: friendlyApiError(e),
              onRetry: () => ref.invalidate(analyticsEnginesProvider),
            ),
            data: (engines) => SingleChildScrollView(
          padding: const EdgeInsets.all(24),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Text(
                'Select an engine to analyse imported expenditure data. Findings are saved as alerts for investigation.',
                style: theme.textTheme.bodyLarge?.copyWith(color: theme.colorScheme.onSurfaceVariant),
              ),
              const SizedBox(height: 24),
              Text('Analytics Engines', style: theme.textTheme.titleMedium),
              const SizedBox(height: 12),
              LayoutBuilder(
                builder: (context, constraints) {
                  final crossAxisCount = constraints.maxWidth >= 1100
                      ? 4
                      : constraints.maxWidth >= 760
                          ? 3
                          : constraints.maxWidth >= 520
                              ? 2
                              : 1;
                  return GridView.builder(
                    shrinkWrap: true,
                    physics: const NeverScrollableScrollPhysics(),
                    gridDelegate: SliverGridDelegateWithFixedCrossAxisCount(
                      crossAxisCount: crossAxisCount,
                      mainAxisSpacing: 12,
                      crossAxisSpacing: 12,
                      mainAxisExtent: 148,
                    ),
                    itemCount: engines.length,
                    itemBuilder: (_, i) {
                      final engine = engines[i];
                      final catalog = _EngineCatalog.forEngine(engine);
                      final selected = _selectedEngine == engine;
                      final running = _runningEngine == engine;

                      return _EngineCard(
                        catalog: catalog,
                        selected: selected,
                        running: running,
                        onRun: isBusy ? null : () => _runEngine(engine),
                      );
                    },
                  );
                },
              ),
              if (isBusy) ...[
                const SizedBox(height: 24),
                Card(
                  child: Padding(
                    padding: const EdgeInsets.all(20),
                    child: Row(
                      children: [
                        const SizedBox(
                          width: 28,
                          height: 28,
                          child: CircularProgressIndicator(strokeWidth: 3),
                        ),
                        const SizedBox(width: 16),
                        Expanded(
                          child: Text(
                            _runningAll
                                ? 'Running all engines… (${_runningEngine ?? ''})'
                                : 'Analysing ${_EngineCatalog.forEngine(_runningEngine ?? '').title}…',
                            style: theme.textTheme.titleSmall,
                          ),
                        ),
                      ],
                    ),
                  ),
                ),
              ],
              if (_error != null) ...[
                const SizedBox(height: 24),
                ApiErrorView(
                  message: _error!,
                  onRetry: () {
                    final engine = _selectedEngine;
                    if (engine != null) _runEngine(engine);
                  },
                ),
              ],
              if (_lastRun != null && _error == null) ...[
                const SizedBox(height: 24),
                _ResultsPanel(
                  run: _lastRun!,
                  alerts: _alerts,
                  downloadingReport: _downloadingReport,
                  onDownloadReport: _lastRun!.reportId != null ? () => _downloadReport(_lastRun!.reportId!) : null,
                ),
              ],
            ],
          ),
        ),
          );
        },
      ),
    );
  }
}

class _EngineCard extends StatelessWidget {
  const _EngineCard({
    required this.catalog,
    required this.selected,
    required this.running,
    required this.onRun,
  });

  final _EngineCatalog catalog;
  final bool selected;
  final bool running;
  final VoidCallback? onRun;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    return Card(
      clipBehavior: Clip.antiAlias,
      shape: RoundedRectangleBorder(
        borderRadius: BorderRadius.circular(12),
        side: BorderSide(
          color: selected ? catalog.color : theme.dividerColor.withValues(alpha: 0.4),
          width: selected ? 2 : 1,
        ),
      ),
      child: InkWell(
        onTap: onRun,
        child: Padding(
          padding: const EdgeInsets.all(16),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Row(
                children: [
                  CircleAvatar(
                    radius: 18,
                    backgroundColor: catalog.color.withValues(alpha: 0.12),
                    child: running
                        ? SizedBox(
                            width: 18,
                            height: 18,
                            child: CircularProgressIndicator(strokeWidth: 2, color: catalog.color),
                          )
                        : Icon(catalog.icon, size: 20, color: catalog.color),
                  ),
                  const Spacer(),
                  Icon(Icons.play_arrow_rounded, color: catalog.color),
                ],
              ),
              const SizedBox(height: 12),
              Text(
                catalog.title,
                style: theme.textTheme.titleSmall?.copyWith(fontWeight: FontWeight.w600),
                maxLines: 1,
                overflow: TextOverflow.ellipsis,
              ),
              const SizedBox(height: 4),
              Text(
                catalog.description,
                style: theme.textTheme.bodySmall?.copyWith(color: theme.colorScheme.onSurfaceVariant),
                maxLines: 2,
                overflow: TextOverflow.ellipsis,
              ),
            ],
          ),
        ),
      ),
    );
  }
}

class _ResultsPanel extends StatelessWidget {
  const _ResultsPanel({
    required this.run,
    required this.alerts,
    this.downloadingReport = false,
    this.onDownloadReport,
  });

  final AnalyticsEngineRun run;
  final List<ForensicAlertItem> alerts;
  final bool downloadingReport;
  final VoidCallback? onDownloadReport;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final isAllEngines = run.engine == 'AllEngines';
    final catalog = isAllEngines ? null : _EngineCatalog.forEngine(run.engine);
    final severityCounts = _countBySeverity(alerts);
    final displayAlerts = alerts.take(12).toList();

    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        Text('Analysis Results', style: theme.textTheme.titleMedium),
        const SizedBox(height: 12),
        Card(
          color: run.findingsCount > 0
              ? theme.colorScheme.errorContainer.withValues(alpha: 0.35)
              : theme.colorScheme.primaryContainer.withValues(alpha: 0.35),
          child: Padding(
            padding: const EdgeInsets.all(20),
            child: Row(
              children: [
                Icon(
                  run.findingsCount > 0 ? Icons.warning_amber_rounded : Icons.check_circle_outline,
                  size: 40,
                  color: run.findingsCount > 0 ? theme.colorScheme.error : theme.colorScheme.primary,
                ),
                const SizedBox(width: 16),
                Expanded(
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Text(
                        isAllEngines
                            ? 'All engines completed'
                            : '${catalog!.title} analysis complete',
                        style: theme.textTheme.titleMedium?.copyWith(fontWeight: FontWeight.w600),
                      ),
                      const SizedBox(height: 4),
                      Text(
                        run.findingsCount == 0
                            ? 'No anomalies detected in the current dataset.'
                            : '${run.findingsCount} finding${run.findingsCount == 1 ? '' : 's'} detected and logged as alerts.',
                        style: theme.textTheme.bodyMedium,
                      ),
                      if (run.emailedTo > 0) ...[
                        const SizedBox(height: 6),
                        Text(
                          'Detailed CSV report emailed to ${run.emailedTo} user${run.emailedTo == 1 ? '' : 's'}.',
                          style: theme.textTheme.bodySmall?.copyWith(color: theme.colorScheme.primary),
                        ),
                      ],
                    ],
                  ),
                ),
                _FindingsBadge(count: run.findingsCount),
              ],
            ),
          ),
        ),
        if (onDownloadReport != null) ...[
          const SizedBox(height: 12),
          Align(
            alignment: Alignment.centerLeft,
            child: FilledButton.icon(
              onPressed: downloadingReport ? null : onDownloadReport,
              icon: downloadingReport
                  ? const SizedBox(
                      width: 18,
                      height: 18,
                      child: CircularProgressIndicator(strokeWidth: 2, color: Colors.white),
                    )
                  : const Icon(Icons.download),
              label: Text(downloadingReport ? 'Downloading…' : 'Download detailed report'),
            ),
          ),
        ],
        if (run.summary.isNotEmpty) ...[
          const SizedBox(height: 16),
          Wrap(
            spacing: 8,
            runSpacing: 8,
            children: _summaryChips(run.summary),
          ),
        ],
        if (severityCounts.isNotEmpty) ...[
          const SizedBox(height: 16),
          Wrap(
            spacing: 8,
            runSpacing: 8,
            children: severityCounts.entries
                .map((e) => Chip(
                      avatar: Icon(_severityIcon(e.key), size: 16, color: _severityColor(e.key)),
                      label: Text('${e.key}: ${e.value}'),
                    ))
                .toList(),
          ),
        ],
        const SizedBox(height: 20),
        Row(
          children: [
            Text('Detected Findings', style: theme.textTheme.titleSmall),
            const Spacer(),
            if (alerts.length > displayAlerts.length)
              Text('Showing ${displayAlerts.length} of ${alerts.length}', style: theme.textTheme.bodySmall),
          ],
        ),
        const SizedBox(height: 8),
        if (displayAlerts.isEmpty)
          Card(
            child: Padding(
              padding: const EdgeInsets.all(24),
              child: Center(
                child: Text(
                  run.findingsCount > 0
                      ? 'Findings were recorded. Open Investigations or Dashboard for the full alert list.'
                      : 'No alert records for this engine yet.',
                  style: theme.textTheme.bodyMedium,
                  textAlign: TextAlign.center,
                ),
              ),
            ),
          )
        else
          ListView.separated(
            shrinkWrap: true,
            physics: const NeverScrollableScrollPhysics(),
            itemCount: displayAlerts.length,
            separatorBuilder: (context, index) => const SizedBox(height: 8),
            itemBuilder: (_, i) => _AlertCard(alert: displayAlerts[i]),
          ),
      ],
    );
  }

  List<Widget> _summaryChips(Map<String, dynamic> summary) {
    const hiddenKeys = {'tenant_id', 'engine', 'error'};
    return summary.entries.where((e) => !hiddenKeys.contains(e.key)).map((entry) {
      if (entry.value is Map) {
        final map = entry.value as Map;
        return Wrap(
          spacing: 8,
          runSpacing: 8,
          children: map.entries
              .map((e) => _MetricChip(label: _labelize('${e.key}'), value: '${e.value}'))
              .toList(),
        );
      }
      return _MetricChip(label: _labelize(entry.key), value: '${entry.value}');
    }).toList();
  }

  Map<String, int> _countBySeverity(List<ForensicAlertItem> items) {
    final counts = <String, int>{};
    for (final alert in items) {
      counts[alert.severity] = (counts[alert.severity] ?? 0) + 1;
    }
    return counts;
  }

  String _labelize(String key) => key
      .replaceAll('_', ' ')
      .split(' ')
      .map((w) => w.isEmpty ? w : '${w[0].toUpperCase()}${w.substring(1)}')
      .join(' ');
}

class _FindingsBadge extends StatelessWidget {
  const _FindingsBadge({required this.count});
  final int count;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    return Container(
      padding: const EdgeInsets.symmetric(horizontal: 16, vertical: 10),
      decoration: BoxDecoration(
        color: theme.colorScheme.surface,
        borderRadius: BorderRadius.circular(999),
        border: Border.all(color: theme.dividerColor),
      ),
      child: Text(
        '$count',
        style: theme.textTheme.headlineSmall?.copyWith(fontWeight: FontWeight.bold),
      ),
    );
  }
}

class _MetricChip extends StatelessWidget {
  const _MetricChip({required this.label, required this.value});

  final String label;
  final String value;

  @override
  Widget build(BuildContext context) {
    return Chip(
      label: Text('$label: $value'),
      avatar: const Icon(Icons.insights_outlined, size: 16),
    );
  }
}

class _AlertCard extends StatelessWidget {
  const _AlertCard({required this.alert});

  final ForensicAlertItem alert;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final severityColor = _severityColor(alert.severity);
    final date = alert.createdAt != null ? DateFormat('dd MMM yyyy, HH:mm').format(alert.createdAt!.toLocal()) : null;

    return Card(
      child: Padding(
        padding: const EdgeInsets.all(16),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Row(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Container(
                  padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 4),
                  decoration: BoxDecoration(
                    color: severityColor.withValues(alpha: 0.15),
                    borderRadius: BorderRadius.circular(999),
                  ),
                  child: Text(
                    alert.severity,
                    style: theme.textTheme.labelSmall?.copyWith(
                      color: severityColor,
                      fontWeight: FontWeight.w700,
                    ),
                  ),
                ),
                const Spacer(),
                if (alert.riskScore != null)
                  Text(
                    'Risk ${alert.riskScore!.toStringAsFixed(0)}',
                    style: theme.textTheme.labelMedium?.copyWith(fontWeight: FontWeight.w600),
                  ),
              ],
            ),
            const SizedBox(height: 10),
            Text(alert.title, style: theme.textTheme.titleSmall?.copyWith(fontWeight: FontWeight.w600)),
            if (alert.description.isNotEmpty) ...[
              const SizedBox(height: 6),
              Text(
                alert.description,
                style: theme.textTheme.bodyMedium?.copyWith(color: theme.colorScheme.onSurfaceVariant),
              ),
            ],
            if (date != null) ...[
              const SizedBox(height: 10),
              Text(date, style: theme.textTheme.bodySmall?.copyWith(color: theme.colorScheme.outline)),
            ],
          ],
        ),
      ),
    );
  }
}

Color _severityColor(String severity) => switch (severity.toLowerCase()) {
      'critical' => const Color(0xFFB71C1C),
      'high' => const Color(0xFFE65100),
      'medium' => const Color(0xFFF9A825),
      'low' => const Color(0xFF2E7D32),
      _ => Colors.blueGrey,
    };

IconData _severityIcon(String severity) => switch (severity.toLowerCase()) {
      'critical' => Icons.error,
      'high' => Icons.priority_high,
      'medium' => Icons.info_outline,
      'low' => Icons.check_circle_outline,
      _ => Icons.circle,
    };
