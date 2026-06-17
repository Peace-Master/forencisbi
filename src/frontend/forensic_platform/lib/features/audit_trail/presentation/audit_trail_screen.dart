import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:forensic_platform/core/providers/session_guard.dart';
import 'package:forensic_platform/features/audit_trail/data/audit_trail_repository.dart';
import 'package:forensic_platform/shared/widgets/api_error_view.dart';
import 'package:intl/intl.dart';

class AuditTrailScreen extends ConsumerWidget {
  const AuditTrailScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final entriesAsync = ref.watch(auditTrailProvider);
    final summaryAsync = ref.watch(auditTrailSummaryProvider);
    final theme = Theme.of(context);
    final dateFormat = DateFormat('dd MMM yyyy HH:mm');

    return Scaffold(
      appBar: AppBar(title: const Text('Audit Trail')),
      body: entriesAsync.when(
        loading: () => const Center(child: CircularProgressIndicator()),
        error: (e, _) => ApiErrorView(
          message: friendlyApiError(e),
          onRetry: () {
            ref.invalidate(auditTrailProvider);
            ref.invalidate(auditTrailSummaryProvider);
          },
        ),
        data: (entries) => ListView(
          padding: const EdgeInsets.all(16),
          children: [
            summaryAsync.when(
              loading: () => const SizedBox.shrink(),
              error: (_, __) => const SizedBox.shrink(),
              data: (summary) => _SummaryPanel(summary: summary, theme: theme),
            ),
            const SizedBox(height: 16),
            Text('Activity log', style: theme.textTheme.titleMedium),
            const SizedBox(height: 8),
            if (entries.isEmpty)
              const Text('No audit events recorded yet.')
            else
              ...entries.map((entry) => _AuditEntryTile(entry: entry, dateFormat: dateFormat, theme: theme)),
          ],
        ),
      ),
    );
  }
}

class _SummaryPanel extends StatelessWidget {
  const _SummaryPanel({required this.summary, required this.theme});

  final Map<String, dynamic> summary;
  final ThemeData theme;

  @override
  Widget build(BuildContext context) {
    final flagged = summary['flaggedTransactions'] as int? ?? 0;
    final counts = (summary['counts'] as List<dynamic>? ?? [])
        .map((e) => Map<String, dynamic>.from(e as Map))
        .toList();

    return Card(
      child: Padding(
        padding: const EdgeInsets.all(16),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Text('Overview', style: theme.textTheme.titleMedium),
            const SizedBox(height: 8),
            Text('$flagged flagged transactions under review', style: theme.textTheme.bodyMedium),
            if (counts.isNotEmpty) ...[
              const SizedBox(height: 12),
              Wrap(
                spacing: 8,
                runSpacing: 8,
                children: counts
                    .map(
                      (c) => Chip(
                        label: Text('${c['action']}: ${c['count']}'),
                        visualDensity: VisualDensity.compact,
                      ),
                    )
                    .toList(),
              ),
            ],
          ],
        ),
      ),
    );
  }
}

class _AuditEntryTile extends StatelessWidget {
  const _AuditEntryTile({required this.entry, required this.dateFormat, required this.theme});

  final AuditTrailEntry entry;
  final DateFormat dateFormat;
  final ThemeData theme;

  IconData _iconForAction(String action) => switch (action) {
        'TransactionFlagged' => Icons.flag,
        'TransactionUnflagged' => Icons.outlined_flag,
        'ErpSyncCompleted' || 'PromunSyncCompleted' => Icons.sync,
        'ThesisDataImported' || 'ImportScanCompleted' => Icons.upload_file,
        'InvestigationCreated' => Icons.folder_open,
        'InvestigationCommentAdded' => Icons.comment,
        _ => Icons.history,
      };

  @override
  Widget build(BuildContext context) {
    return Card(
      margin: const EdgeInsets.only(bottom: 8),
      child: ListTile(
        leading: Icon(_iconForAction(entry.action)),
        title: Text(entry.action.replaceAll(RegExp(r'([A-Z])'), ' \$1').trim()),
        subtitle: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Text('${entry.entityType}${entry.entityId != null ? ' · ${entry.entityId}' : ''}'),
            if (entry.newValues != null && entry.newValues!.length < 180)
              Text(entry.newValues!, style: theme.textTheme.bodySmall, maxLines: 3, overflow: TextOverflow.ellipsis),
          ],
        ),
        trailing: entry.timestamp != null ? Text(dateFormat.format(entry.timestamp!), style: theme.textTheme.labelSmall) : null,
      ),
    );
  }
}
