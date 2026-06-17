import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:forensic_platform/core/providers/session_guard.dart';
import 'package:forensic_platform/features/transactions/data/transaction_repository.dart';
import 'package:forensic_platform/shared/widgets/api_error_view.dart';
import 'package:intl/intl.dart';

class TransactionsScreen extends ConsumerStatefulWidget {
  const TransactionsScreen({super.key});

  @override
  ConsumerState<TransactionsScreen> createState() => _TransactionsScreenState();
}

class _TransactionsScreenState extends ConsumerState<TransactionsScreen> {
  var _flaggedOnly = true;

  @override
  Widget build(BuildContext context) {
    final transactionsAsync = ref.watch(allTransactionsProvider(_flaggedOnly));
    final theme = Theme.of(context);
    final currency = NumberFormat.currency(symbol: r'$');

    return Scaffold(
      appBar: AppBar(
        title: const Text('Transactions'),
        actions: [
          SegmentedButton<bool>(
            segments: const [
              ButtonSegment(value: true, label: Text('Flagged')),
              ButtonSegment(value: false, label: Text('All')),
            ],
            selected: {_flaggedOnly},
            onSelectionChanged: (value) => setState(() => _flaggedOnly = value.first),
          ),
          const SizedBox(width: 12),
        ],
      ),
      body: transactionsAsync.when(
        loading: () => const Center(child: CircularProgressIndicator()),
        error: (e, _) => ApiErrorView(
          message: friendlyApiError(e),
          onRetry: () => ref.invalidate(allTransactionsProvider(_flaggedOnly)),
        ),
        data: (items) {
          if (items.isEmpty) {
            return Center(
              child: Text(_flaggedOnly
                  ? 'No flagged transactions. Flags appear after import, analytics, or live ERP sync.'
                  : 'No transactions found.'),
            );
          }

          return ListView.separated(
            padding: const EdgeInsets.all(16),
            itemCount: items.length,
            separatorBuilder: (_, __) => const SizedBox(height: 10),
            itemBuilder: (_, i) => _TransactionCard(
              transaction: items[i],
              currency: currency,
              theme: theme,
              onChanged: () {
                ref.invalidate(allTransactionsProvider(true));
                ref.invalidate(allTransactionsProvider(false));
              },
            ),
          );
        },
      ),
    );
  }
}

class _TransactionCard extends ConsumerStatefulWidget {
  const _TransactionCard({
    required this.transaction,
    required this.currency,
    required this.theme,
    required this.onChanged,
  });

  final PaymentTransaction transaction;
  final NumberFormat currency;
  final ThemeData theme;
  final VoidCallback onChanged;

  @override
  ConsumerState<_TransactionCard> createState() => _TransactionCardState();
}

class _TransactionCardState extends ConsumerState<_TransactionCard> {
  var _busy = false;

  Future<void> _toggleFlag() async {
    setState(() => _busy = true);
    try {
      final repo = ref.read(transactionRepositoryProvider);
      if (widget.transaction.isFlagged) {
        await repo.unflagPayment(widget.transaction.id, reason: 'Cleared after manual review.');
      } else {
        await repo.flagPayment(widget.transaction.id, 'Manually flagged for investigation.');
      }
      widget.onChanged();
    } catch (e) {
      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text('$e')));
      }
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    final t = widget.transaction;
    final theme = widget.theme;

    return Card(
      color: t.isFlagged ? theme.colorScheme.errorContainer.withValues(alpha: 0.25) : null,
      child: Padding(
        padding: const EdgeInsets.all(16),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Row(
              children: [
                Icon(
                  t.isFlagged ? Icons.flag : Icons.receipt_long,
                  color: t.isFlagged ? theme.colorScheme.error : theme.colorScheme.primary,
                ),
                const SizedBox(width: 12),
                Expanded(
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Text(t.paymentNumber, style: theme.textTheme.titleMedium),
                      Text(
                        '${t.vendorName ?? 'Unknown vendor'} · ${widget.currency.format(t.amount)}',
                        style: theme.textTheme.bodySmall,
                      ),
                    ],
                  ),
                ),
                if (t.flagSource != null)
                  Chip(label: Text(t.flagSource!), visualDensity: VisualDensity.compact),
              ],
            ),
            if (t.isFlagged && t.flagReason != null) ...[
              const SizedBox(height: 10),
              Container(
                width: double.infinity,
                padding: const EdgeInsets.all(10),
                decoration: BoxDecoration(
                  borderRadius: BorderRadius.circular(8),
                  color: theme.colorScheme.surfaceContainerHighest,
                ),
                child: Text(t.flagReason!, style: theme.textTheme.bodySmall),
              ),
            ],
            if (t.initiatedBy != null || t.approvedBy != null) ...[
              const SizedBox(height: 8),
              Text(
                'Initiated: ${t.initiatedBy ?? '-'} · Approved: ${t.approvedBy ?? '-'}',
                style: theme.textTheme.labelSmall,
              ),
            ],
            if (t.sourceSystem != null) ...[
              const SizedBox(height: 4),
              Text('Source: ${t.sourceSystem}', style: theme.textTheme.labelSmall),
            ],
            const SizedBox(height: 12),
            Align(
              alignment: Alignment.centerRight,
              child: FilledButton.tonalIcon(
                onPressed: _busy ? null : _toggleFlag,
                icon: _busy
                    ? const SizedBox(width: 16, height: 16, child: CircularProgressIndicator(strokeWidth: 2))
                    : Icon(t.isFlagged ? Icons.flag_outlined : Icons.flag),
                label: Text(t.isFlagged ? 'Clear flag' : 'Flag transaction'),
              ),
            ),
          ],
        ),
      ),
    );
  }
}
