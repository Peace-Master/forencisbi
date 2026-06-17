import 'dart:typed_data';

import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:forensic_platform/core/providers/live_status_provider.dart';
import 'package:forensic_platform/features/erp/data/erp_repository.dart';
import 'package:forensic_platform/features/reports/data/report_download_stub.dart'
    if (dart.library.html) 'package:forensic_platform/features/reports/data/report_download_web.dart'
    if (dart.library.io) 'package:forensic_platform/features/reports/data/report_download_io.dart';

class LiveStatusBanner extends ConsumerWidget {
  const LiveStatusBanner({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final statusAsync = ref.watch(liveStatusProvider);
    final notificationsAsync = ref.watch(liveNotificationsProvider);
    final theme = Theme.of(context);

    return statusAsync.when(
      loading: () => const SizedBox.shrink(),
      error: (_, __) => const SizedBox.shrink(),
      data: (status) {
        final latest = notificationsAsync.valueOrNull?.isNotEmpty == true
            ? notificationsAsync.value!.first
            : null;

        final isVerified = status.hasLiveConnections;
        final isConfiguredOnly = !isVerified && status.hasConfiguredLiveConnections;
        final isOfflineDb = !status.isCloudConnected;
        final isOnlineDb = status.isCloudConnected;

        return Material(
          color: isOnlineDb
              ? theme.colorScheme.primaryContainer.withValues(alpha: 0.35)
              : isOfflineDb
                  ? theme.colorScheme.secondaryContainer.withValues(alpha: 0.35)
                  : isVerified
                      ? theme.colorScheme.primaryContainer.withValues(alpha: 0.35)
                      : isConfiguredOnly
                          ? theme.colorScheme.tertiaryContainer.withValues(alpha: 0.35)
                          : theme.colorScheme.surfaceContainerHighest,
          child: Padding(
            padding: const EdgeInsets.symmetric(horizontal: 16, vertical: 10),
            child: Row(
              children: [
                Icon(
                  isOnlineDb
                      ? Icons.cloud_done
                      : isOfflineDb
                          ? Icons.offline_bolt
                          : isVerified
                              ? Icons.sensors
                              : isConfiguredOnly
                                  ? Icons.link_off
                                  : Icons.upload_file,
                  color: isOnlineDb
                      ? theme.colorScheme.primary
                      : isOfflineDb
                          ? theme.colorScheme.secondary
                          : isVerified
                              ? theme.colorScheme.primary
                              : isConfiguredOnly
                                  ? theme.colorScheme.tertiary
                                  : theme.colorScheme.outline,
                ),
                const SizedBox(width: 12),
                Expanded(
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Text(
                        isOnlineDb
                            ? 'Online — Supabase connected'
                            : isOfflineDb
                                ? 'Offline mode — local SQLite'
                                : isVerified
                                    ? 'Live data connected'
                                    : isConfiguredOnly
                                        ? 'Live connection configured — not verified'
                                        : 'Batch import mode',
                        style: theme.textTheme.titleSmall,
                      ),
                      Text(
                        isOnlineDb
                            ? 'Data is stored in Supabase and synced from local changes when connectivity returns.'
                            : isOfflineDb
                                ? status.isRemoteConfigured
                                    ? 'Working locally. Changes sync to Supabase automatically when the connection is restored.'
                                    : 'Working locally. Set Supabase PoolerRegion in API config to enable cloud sync.'
                                : isVerified
                                    ? 'Real-time sync notifications are active for verified ERP/database connections.'
                                    : isConfiguredOnly
                                        ? 'A database or ERP connection exists but has not completed a successful sync yet. Run sync or test the connection to go live.'
                                        : 'Connect an ERP or database for live notifications. Folder/CSV imports sync on schedule only.',
                        style: theme.textTheme.bodySmall,
                      ),
                      if (latest != null) ...[
                        const SizedBox(height: 4),
                        Text(
                          'Latest: ${latest.title} — ${latest.message}',
                          style: theme.textTheme.bodySmall?.copyWith(fontWeight: FontWeight.w600),
                          maxLines: 2,
                          overflow: TextOverflow.ellipsis,
                        ),
                      ],
                    ],
                  ),
                ),
                if (isOnlineDb)
                  const Padding(
                    padding: EdgeInsets.only(left: 8),
                    child: Icon(Icons.circle, size: 10, color: Colors.green),
                  )
                else if (isOfflineDb)
                  Padding(
                    padding: const EdgeInsets.only(left: 8),
                    child: Icon(Icons.circle, size: 10, color: theme.colorScheme.secondary),
                  )
                else if (isVerified)
                  const Padding(
                    padding: EdgeInsets.only(left: 8),
                    child: Icon(Icons.circle, size: 10, color: Colors.green),
                  )
                else if (isConfiguredOnly)
                  Padding(
                    padding: const EdgeInsets.only(left: 8),
                    child: Icon(Icons.circle, size: 10, color: theme.colorScheme.tertiary),
                  ),
              ],
            ),
          ),
        );
      },
    );
  }
}

class ImportTemplatesPanel extends ConsumerWidget {
  const ImportTemplatesPanel({super.key});

  Future<void> _download(WidgetRef ref, BuildContext context, String fileName, List<int> bytes) async {
    final savedPath = await saveReportFile(
      bytes is Uint8List ? bytes : Uint8List.fromList(bytes),
      fileName,
      fileName.endsWith('.zip') ? 'application/zip' : 'text/csv',
    );
    if (context.mounted) {
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(content: Text('Saved to $savedPath'), duration: const Duration(seconds: 4)),
      );
    }
  }

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final templatesAsync = ref.watch(importTemplatesProvider);
    final repo = ref.watch(erpRepositoryProvider);
    final theme = Theme.of(context);

    return Card(
      margin: const EdgeInsets.fromLTRB(16, 0, 16, 16),
      child: Padding(
        padding: const EdgeInsets.all(16),
        child: templatesAsync.when(
          loading: () => const Center(child: CircularProgressIndicator()),
          error: (e, _) => Text('Could not load templates: $e'),
          data: (templates) {
            return Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Row(
                  children: [
                    Expanded(
                      child: Text('ERP Export Templates', style: theme.textTheme.titleMedium),
                    ),
                    OutlinedButton.icon(
                      icon: const Icon(Icons.download),
                      label: const Text('Download all'),
                      onPressed: () async {
                        final bytes = await repo.downloadTemplatesZipBytes();
                        if (context.mounted) await _download(ref, context, 'erp-import-templates.zip', bytes);
                      },
                    ),
                  ],
                ),
                const SizedBox(height: 8),
                Text(
                  'Export data from your ERP using these CSV templates, then drop files into a watched folder connection.',
                  style: theme.textTheme.bodySmall,
                ),
                const SizedBox(height: 12),
                ...templates.map((t) {
                  final fileName = t['fileName'] as String? ?? '';
                  return ListTile(
                    contentPadding: EdgeInsets.zero,
                    dense: true,
                    leading: const Icon(Icons.table_chart_outlined, size: 20),
                    title: Text(fileName),
                    subtitle: Text('${t['entity']} — ${t['description']}'),
                    trailing: IconButton(
                      icon: const Icon(Icons.download_outlined),
                      tooltip: 'Download template',
                      onPressed: () async {
                        final bytes = await repo.downloadTemplateBytes(fileName);
                        if (context.mounted) await _download(ref, context, fileName, bytes);
                      },
                    ),
                  );
                }),
              ],
            );
          },
        ),
      ),
    );
  }
}

class DataSourceModesPanel extends ConsumerWidget {
  const DataSourceModesPanel({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final statusAsync = ref.watch(liveStatusProvider);
    final theme = Theme.of(context);

    return statusAsync.when(
      loading: () => const SizedBox.shrink(),
      error: (_, __) => const SizedBox.shrink(),
      data: (status) {
        return Padding(
          padding: const EdgeInsets.fromLTRB(16, 16, 16, 0),
          child: Wrap(
            spacing: 12,
            runSpacing: 12,
            children: status.dataSourceModes.map((mode) {
              final isLive = mode['isLive'] as bool? ?? false;
              return SizedBox(
                width: 280,
                child: Card(
                  child: Padding(
                    padding: const EdgeInsets.all(12),
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        Row(
                          children: [
                            Icon(isLive ? Icons.cloud_sync : Icons.folder_open, size: 20),
                            const SizedBox(width: 8),
                            Text('${mode['mode']}', style: theme.textTheme.titleSmall),
                            const Spacer(),
                            Chip(
                              label: Text(isLive ? 'Live' : 'Batch'),
                              visualDensity: VisualDensity.compact,
                              backgroundColor: isLive
                                  ? theme.colorScheme.primaryContainer
                                  : theme.colorScheme.surfaceContainerHighest,
                            ),
                          ],
                        ),
                        const SizedBox(height: 6),
                        Text('${mode['description']}', style: theme.textTheme.bodySmall),
                      ],
                    ),
                  ),
                ),
              );
            }).toList(),
          ),
        );
      },
    );
  }
}
