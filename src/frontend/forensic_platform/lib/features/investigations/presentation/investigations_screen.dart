import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:forensic_platform/features/investigations/data/investigation_repository.dart';
import 'package:forensic_platform/features/reports/data/report_repository.dart';
import 'package:forensic_platform/core/providers/session_guard.dart';
import 'package:forensic_platform/shared/widgets/api_error_view.dart';
import 'package:intl/intl.dart';

class InvestigationsScreen extends ConsumerWidget {
  const InvestigationsScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final casesAsync = ref.watch(investigationCasesProvider);

    return Scaffold(
      appBar: AppBar(
        title: const Text('Investigation Cases'),
        actions: [
          IconButton(
            icon: const Icon(Icons.add),
            onPressed: () => _showCreateDialog(context, ref),
          ),
        ],
      ),
      body: casesAsync.when(
        loading: () => const Center(child: CircularProgressIndicator()),
        error: (e, _) => ApiErrorView(
          message: friendlyApiError(e),
          onRetry: () => ref.invalidate(investigationCasesProvider),
        ),
        data: (cases) => cases.isEmpty
            ? const Center(child: Text('No investigation cases. Create one to get started.'))
            : ListView.separated(
                padding: const EdgeInsets.all(16),
                itemCount: cases.length,
                separatorBuilder: (_, __) => const SizedBox(height: 12),
                itemBuilder: (_, i) => _InvestigationCaseCard(investigationCase: cases[i]),
              ),
      ),
    );
  }

  void _showCreateDialog(BuildContext context, WidgetRef ref) {
    final titleController = TextEditingController();
    final descController = TextEditingController();
    showDialog(
      context: context,
      builder: (_) => AlertDialog(
        title: const Text('New Investigation Case'),
        content: Column(
          mainAxisSize: MainAxisSize.min,
          children: [
            TextField(controller: titleController, decoration: const InputDecoration(labelText: 'Title')),
            TextField(controller: descController, decoration: const InputDecoration(labelText: 'Description')),
          ],
        ),
        actions: [
          TextButton(onPressed: () => Navigator.pop(context), child: const Text('Cancel')),
          FilledButton(
            onPressed: () async {
              await ref.read(investigationRepositoryProvider).createCase(
                    title: titleController.text,
                    description: descController.text,
                  );
              ref.invalidate(investigationCasesProvider);
              if (context.mounted) Navigator.pop(context);
            },
            child: const Text('Create'),
          ),
        ],
      ),
    );
  }
}

class _InvestigationCaseCard extends ConsumerStatefulWidget {
  const _InvestigationCaseCard({required this.investigationCase});

  final InvestigationCaseSummary investigationCase;

  @override
  ConsumerState<_InvestigationCaseCard> createState() => _InvestigationCaseCardState();
}

class _InvestigationCaseCardState extends ConsumerState<_InvestigationCaseCard> {
  final _commentController = TextEditingController();
  bool _addingComment = false;

  @override
  void dispose() {
    _commentController.dispose();
    super.dispose();
  }

  Future<void> _addComment() async {
    final content = _commentController.text.trim();
    if (content.isEmpty) return;

    setState(() => _addingComment = true);
    try {
      await ref.read(investigationRepositoryProvider).addComment(widget.investigationCase.id, content);
      _commentController.clear();
      ref.invalidate(investigationCasesProvider);
    } finally {
      if (mounted) setState(() => _addingComment = false);
    }
  }

  Future<void> _downloadReport(RelatedReport report) async {
    final definition = ReportDefinition(
      id: report.reportType.toLowerCase(),
      name: report.name,
      description: report.description,
      template: report.reportType,
      reportType: 1,
      reportTypeKey: report.reportType,
    );

    try {
      await ref.read(reportRepositoryProvider).downloadReport(report: definition, format: ReportFormat.pdf);
      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text('Downloaded ${report.name}')));
      }
    } catch (e) {
      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text('Report download failed: $e')));
      }
    }
  }

  @override
  Widget build(BuildContext context) {
    final c = widget.investigationCase;
    final theme = Theme.of(context);
    final dateFormat = DateFormat('dd MMM yyyy, HH:mm');

    return Card(
      clipBehavior: Clip.antiAlias,
      child: Padding(
        padding: const EdgeInsets.all(16),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Row(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                CircleAvatar(
                  backgroundColor: theme.colorScheme.errorContainer,
                  child: Icon(Icons.flag, color: theme.colorScheme.onErrorContainer, size: 20),
                ),
                const SizedBox(width: 12),
                Expanded(
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Text(c.title, style: theme.textTheme.titleMedium),
                      const SizedBox(height: 4),
                      Text('${c.caseNumber} · ${c.status}', style: theme.textTheme.bodySmall),
                    ],
                  ),
                ),
                Chip(label: Text(c.priority), visualDensity: VisualDensity.compact),
              ],
            ),
            const SizedBox(height: 12),
            Text(c.description, style: theme.textTheme.bodyMedium),
            if (c.findings != null) ...[
              const SizedBox(height: 12),
              Text('Findings', style: theme.textTheme.titleSmall),
              const SizedBox(height: 4),
              Text(c.findings!, style: theme.textTheme.bodySmall),
            ],
            if (c.recommendations != null) ...[
              const SizedBox(height: 12),
              Text('Recommendations', style: theme.textTheme.titleSmall),
              const SizedBox(height: 4),
              Text(c.recommendations!, style: theme.textTheme.bodySmall),
            ],
            const SizedBox(height: 16),
            _SectionHeader(
              icon: Icons.assessment_outlined,
              title: 'Flagged reports',
              count: c.flaggedReports.length,
            ),
            const SizedBox(height: 8),
            if (c.flaggedReports.isEmpty)
              Text('No flagged analytics reports linked yet.', style: theme.textTheme.bodySmall)
            else
              ...c.flaggedReports.map((report) => _FlaggedReportTile(report: report, dateFormat: dateFormat)),
            if (c.relatedReports.isNotEmpty) ...[
              const SizedBox(height: 12),
              Wrap(
                spacing: 8,
                runSpacing: 8,
                children: c.relatedReports
                    .map(
                      (report) => ActionChip(
                        avatar: const Icon(Icons.picture_as_pdf, size: 18),
                        label: Text(report.name),
                        onPressed: () => _downloadReport(report),
                      ),
                    )
                    .toList(),
              ),
            ],
            const SizedBox(height: 16),
            _SectionHeader(
              icon: Icons.comment_outlined,
              title: 'Comments',
              count: c.comments.length,
            ),
            const SizedBox(height: 8),
            if (c.comments.isEmpty)
              Text('No investigator comments yet.', style: theme.textTheme.bodySmall)
            else
              ...c.comments.map((comment) => _CommentTile(comment: comment, dateFormat: dateFormat)),
            const SizedBox(height: 12),
            Row(
              children: [
                Expanded(
                  child: TextField(
                    controller: _commentController,
                    decoration: const InputDecoration(
                      hintText: 'Add investigation comment…',
                      isDense: true,
                    ),
                    minLines: 1,
                    maxLines: 3,
                  ),
                ),
                const SizedBox(width: 8),
                IconButton.filled(
                  onPressed: _addingComment ? null : _addComment,
                  icon: _addingComment
                      ? const SizedBox(width: 18, height: 18, child: CircularProgressIndicator(strokeWidth: 2))
                      : const Icon(Icons.send),
                ),
              ],
            ),
          ],
        ),
      ),
    );
  }
}

class _SectionHeader extends StatelessWidget {
  const _SectionHeader({required this.icon, required this.title, required this.count});

  final IconData icon;
  final String title;
  final int count;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    return Row(
      children: [
        Icon(icon, size: 18, color: theme.colorScheme.primary),
        const SizedBox(width: 8),
        Text(title, style: theme.textTheme.titleSmall),
        const SizedBox(width: 8),
        Chip(label: Text('$count'), visualDensity: VisualDensity.compact, padding: EdgeInsets.zero),
      ],
    );
  }
}

class _FlaggedReportTile extends StatelessWidget {
  const _FlaggedReportTile({required this.report, required this.dateFormat});

  final FlaggedReport report;
  final DateFormat dateFormat;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    return Container(
      width: double.infinity,
      margin: const EdgeInsets.only(bottom: 8),
      padding: const EdgeInsets.all(12),
      decoration: BoxDecoration(
        color: theme.colorScheme.surfaceContainerHighest.withValues(alpha: 0.5),
        borderRadius: BorderRadius.circular(12),
        border: Border.all(color: theme.colorScheme.outlineVariant),
      ),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Row(
            children: [
              Chip(
                label: Text(report.engine),
                visualDensity: VisualDensity.compact,
                backgroundColor: theme.colorScheme.primaryContainer,
              ),
              const SizedBox(width: 8),
              Chip(
                label: Text(report.severity),
                visualDensity: VisualDensity.compact,
              ),
              const Spacer(),
              if (report.riskScore != null)
                Text('Risk ${report.riskScore!.toStringAsFixed(0)}', style: theme.textTheme.labelSmall),
            ],
          ),
          const SizedBox(height: 8),
          Text(report.title, style: theme.textTheme.titleSmall),
          const SizedBox(height: 4),
          Text(report.description, style: theme.textTheme.bodySmall),
          if (report.createdAt != null) ...[
            const SizedBox(height: 6),
            Text(dateFormat.format(report.createdAt!), style: theme.textTheme.labelSmall),
          ],
        ],
      ),
    );
  }
}

class _CommentTile extends StatelessWidget {
  const _CommentTile({required this.comment, required this.dateFormat});

  final CaseComment comment;
  final DateFormat dateFormat;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    return Container(
      width: double.infinity,
      margin: const EdgeInsets.only(bottom: 8),
      padding: const EdgeInsets.all(12),
      decoration: BoxDecoration(
        borderRadius: BorderRadius.circular(12),
        border: Border.all(color: theme.colorScheme.outlineVariant),
      ),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Row(
            children: [
              Icon(Icons.person_outline, size: 16, color: theme.colorScheme.outline),
              const SizedBox(width: 6),
              Text('Investigator', style: theme.textTheme.labelMedium),
              const Spacer(),
              if (comment.createdAt != null)
                Text(dateFormat.format(comment.createdAt!), style: theme.textTheme.labelSmall),
            ],
          ),
          const SizedBox(height: 6),
          Text(comment.content, style: theme.textTheme.bodyMedium),
        ],
      ),
    );
  }
}
