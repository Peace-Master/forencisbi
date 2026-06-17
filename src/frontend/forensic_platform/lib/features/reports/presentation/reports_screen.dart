import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:forensic_platform/core/providers/auth_provider.dart';
import 'package:forensic_platform/core/providers/session_guard.dart';
import 'package:forensic_platform/core/providers/user_access_provider.dart';
import 'package:forensic_platform/features/reports/data/report_repository.dart';
import 'package:forensic_platform/features/users/data/users_repository.dart';
import 'package:forensic_platform/shared/widgets/api_error_view.dart';

final reportsListProvider = FutureProvider<List<ReportDefinition>>((ref) async {
  ensureAuthenticatedSession(ref.watch(authProvider));
  final repo = ref.watch(reportRepositoryProvider);
  return repo.listReports();
});

class ReportsScreen extends ConsumerWidget {
  const ReportsScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final reportsAsync = ref.watch(reportsListProvider);
    final isAdmin = ref.watch(isUserAdminProvider);

    return Scaffold(
      appBar: AppBar(title: const Text('Reports')),
      body: reportsAsync.when(
        loading: () => const Center(child: CircularProgressIndicator()),
        error: (e, _) => ApiErrorView(
          message: friendlyApiError(e),
          onRetry: () => ref.invalidate(reportsListProvider),
        ),
        data: (reports) => GridView.builder(
          padding: const EdgeInsets.all(24),
          gridDelegate: const SliverGridDelegateWithMaxCrossAxisExtent(
            maxCrossAxisExtent: 280,
            mainAxisSpacing: 16,
            crossAxisSpacing: 16,
            mainAxisExtent: 230,
          ),
          itemCount: reports.length,
          itemBuilder: (_, i) {
            final report = reports[i];
            return _ReportCard(
              report: report,
              icon: _iconFor(report.id),
              onTap: () => _showExportDialog(context, ref, report, isAdmin),
            );
          },
        ),
      ),
    );
  }

  IconData _iconFor(String id) => switch (id) {
        'fraud_report' => Icons.warning,
        'audit_report' => Icons.fact_check,
        'vendor_risk_report' => Icons.business,
        'budget_report' => Icons.account_balance,
        'procurement_compliance_report' => Icons.shopping_cart,
        'sod_compliance_report' => Icons.security,
        'payroll_fraud_report' => Icons.payments,
        'executive_dashboard' => Icons.dashboard,
        _ => Icons.description,
      };

  void _showExportDialog(BuildContext context, WidgetRef ref, ReportDefinition report, bool isAdmin) {
    showDialog<void>(
      context: context,
      builder: (dialogContext) => AlertDialog(
        title: Text('Export ${report.name}'),
        content: const Text('Select export format:'),
        actions: [
          TextButton(
            onPressed: () {
              Navigator.pop(dialogContext);
              _download(context, ref, report, ReportFormat.pdf);
            },
            child: const Text('PDF'),
          ),
          TextButton(
            onPressed: () {
              Navigator.pop(dialogContext);
              _download(context, ref, report, ReportFormat.excel);
            },
            child: const Text('Excel'),
          ),
          FilledButton(
            onPressed: () {
              Navigator.pop(dialogContext);
              _download(context, ref, report, ReportFormat.csv);
            },
            child: const Text('CSV'),
          ),
          if (isAdmin)
            TextButton.icon(
              onPressed: () {
                Navigator.pop(dialogContext);
                _showShareDialog(context, ref, report);
              },
              icon: const Icon(Icons.email_outlined),
              label: const Text('Share via email'),
            ),
        ],
      ),
    );
  }

  void _showShareDialog(BuildContext context, WidgetRef ref, ReportDefinition report) {
    showDialog<void>(
      context: context,
      builder: (_) => _ShareReportDialog(report: report),
    );
  }

  Future<void> _download(BuildContext context, WidgetRef ref, ReportDefinition report, ReportFormat format) async {
    if (!context.mounted) return;
    final messenger = ScaffoldMessenger.of(context);
    messenger.showSnackBar(SnackBar(content: Text('Generating ${report.name} (${format.name})...')));

    try {
      final repo = ref.read(reportRepositoryProvider);
      final savedPath = await repo.downloadReport(report: report, format: format);
      if (!context.mounted) return;
      messenger.hideCurrentSnackBar();
      messenger.showSnackBar(
        SnackBar(
          content: Text('${report.name} saved to $savedPath'),
          duration: const Duration(seconds: 5),
        ),
      );
    } catch (e) {
      if (!context.mounted) return;
      messenger.hideCurrentSnackBar();
      messenger.showSnackBar(SnackBar(content: Text('Export failed: $e')));
    }
  }
}

class _ShareReportDialog extends ConsumerStatefulWidget {
  const _ShareReportDialog({required this.report});

  final ReportDefinition report;

  @override
  ConsumerState<_ShareReportDialog> createState() => _ShareReportDialogState();
}

class _ShareReportDialogState extends ConsumerState<_ShareReportDialog> {
  ReportFormat _format = ReportFormat.pdf;
  final _messageCtrl = TextEditingController();
  final _selectedUserIds = <String>{};
  bool _sending = false;

  @override
  void dispose() {
    _messageCtrl.dispose();
    super.dispose();
  }

  Future<void> _send(List<ManagedUser> users) async {
    if (_selectedUserIds.isEmpty) {
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(content: Text('Select at least one user.')),
      );
      return;
    }

    setState(() => _sending = true);
    try {
      final result = await ref.read(reportRepositoryProvider).shareReportByEmail(
            report: widget.report,
            format: _format,
            userIds: _selectedUserIds.toList(),
            message: _messageCtrl.text.trim().isEmpty ? null : _messageCtrl.text.trim(),
          );
      if (!mounted) return;
      Navigator.pop(context);
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(
          content: Text(
            '${result.reportName} sent to ${result.sentCount} recipient(s): ${result.recipientEmails.join(', ')}',
          ),
          duration: const Duration(seconds: 6),
        ),
      );
    } catch (e) {
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text('Share failed: $e')));
    } finally {
      if (mounted) setState(() => _sending = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    final usersAsync = ref.watch(managedUsersProvider);

    return AlertDialog(
      title: Text('Share ${widget.report.name}'),
      content: SizedBox(
        width: 480,
        child: usersAsync.when(
          loading: () => const SizedBox(height: 120, child: Center(child: CircularProgressIndicator())),
          error: (e, _) => Text('Could not load users: $e'),
          data: (users) {
            final deliverable = users.where((u) => u.isActive && u.email.isNotEmpty).toList();
            if (deliverable.isEmpty) {
              return const Text('No users with email addresses are available.');
            }

            return SingleChildScrollView(
              child: Column(
                mainAxisSize: MainAxisSize.min,
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Text(
                    'Select recipients and format. The report will be emailed as an attachment.',
                    style: Theme.of(context).textTheme.bodySmall,
                  ),
                  const SizedBox(height: 12),
                  DropdownButtonFormField<ReportFormat>(
                    value: _format,
                    decoration: const InputDecoration(labelText: 'Format'),
                    items: ReportFormat.values
                        .map((f) => DropdownMenuItem(value: f, child: Text(f.name.toUpperCase())))
                        .toList(),
                    onChanged: _sending ? null : (v) => setState(() => _format = v ?? ReportFormat.pdf),
                  ),
                  const SizedBox(height: 12),
                  TextField(
                    controller: _messageCtrl,
                    enabled: !_sending,
                    maxLines: 2,
                    decoration: const InputDecoration(
                      labelText: 'Message (optional)',
                      hintText: 'Add a note for recipients',
                    ),
                  ),
                  const SizedBox(height: 12),
                  Row(
                    children: [
                      Text('Recipients', style: Theme.of(context).textTheme.titleSmall),
                      const Spacer(),
                      TextButton(
                        onPressed: _sending
                            ? null
                            : () => setState(() => _selectedUserIds.addAll(deliverable.map((u) => u.id))),
                        child: const Text('Select all'),
                      ),
                      TextButton(
                        onPressed: _sending ? null : () => setState(_selectedUserIds.clear),
                        child: const Text('Clear'),
                      ),
                    ],
                  ),
                  ...deliverable.map((user) {
                    return CheckboxListTile(
                      dense: true,
                      contentPadding: EdgeInsets.zero,
                      value: _selectedUserIds.contains(user.id),
                      onChanged: _sending
                          ? null
                          : (checked) => setState(() {
                                if (checked == true) {
                                  _selectedUserIds.add(user.id);
                                } else {
                                  _selectedUserIds.remove(user.id);
                                }
                              }),
                      title: Text(user.fullName),
                      subtitle: Text(user.email),
                    );
                  }),
                ],
              ),
            );
          },
        ),
      ),
      actions: [
        TextButton(
          onPressed: _sending ? null : () => Navigator.pop(context),
          child: const Text('Cancel'),
        ),
        FilledButton.icon(
          onPressed: _sending
              ? null
              : () {
                  final users = usersAsync.valueOrNull ?? [];
                  _send(users);
                },
          icon: _sending
              ? const SizedBox(width: 16, height: 16, child: CircularProgressIndicator(strokeWidth: 2))
              : const Icon(Icons.send),
          label: Text(_sending ? 'Sending…' : 'Send email'),
        ),
      ],
    );
  }
}

class _ReportCard extends StatelessWidget {
  const _ReportCard({required this.report, required this.icon, required this.onTap});

  static const _cardHeight = 230.0;

  final ReportDefinition report;
  final IconData icon;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    return SizedBox(
      height: _cardHeight,
      child: Card(
        clipBehavior: Clip.antiAlias,
        margin: EdgeInsets.zero,
        child: InkWell(
          onTap: onTap,
          child: Padding(
            padding: const EdgeInsets.all(16),
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Icon(icon, size: 24, color: theme.colorScheme.primary),
                const SizedBox(height: 8),
                Text(
                  report.name,
                  style: theme.textTheme.titleSmall?.copyWith(fontWeight: FontWeight.w600),
                  maxLines: 2,
                  overflow: TextOverflow.ellipsis,
                ),
                const SizedBox(height: 4),
                Text(
                  report.description,
                  style: theme.textTheme.bodySmall,
                  maxLines: 2,
                  overflow: TextOverflow.ellipsis,
                ),
                const Spacer(),
                Text('PDF | Excel | CSV | Email', style: theme.textTheme.labelSmall),
              ],
            ),
          ),
        ),
      ),
    );
  }
}
