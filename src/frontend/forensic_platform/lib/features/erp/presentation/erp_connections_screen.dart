import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:forensic_platform/core/providers/erp_access_provider.dart';
import 'package:forensic_platform/core/providers/live_status_provider.dart';
import 'package:forensic_platform/core/providers/session_guard.dart';
import 'package:forensic_platform/features/dashboard/presentation/dashboard_screen.dart';
import 'package:forensic_platform/features/erp/data/erp_repository.dart';
import 'package:forensic_platform/features/erp/presentation/add_erp_connection_screen.dart';
import 'package:forensic_platform/features/erp/presentation/add_shared_folder_screen.dart';
import 'package:forensic_platform/features/erp/presentation/promun_monitoring_screen.dart';
import 'package:forensic_platform/features/erp/presentation/promun_wizard_screen.dart';
import 'package:forensic_platform/shared/widgets/api_error_view.dart';
import 'package:forensic_platform/shared/widgets/live_status_banner.dart';

class ErpConnectionsScreen extends ConsumerWidget {
  const ErpConnectionsScreen({super.key});

  static const _connectors = [
    'Promun ERP (OpenEdge ODBC)',
    'Sage Evolution',
    'Sage 300',
    'SAP',
    'Oracle ERP',
    'Microsoft Dynamics',
    'Pastel',
    'QuickBooks',
    'Custom ERP',
  ];

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final connectionsAsync = ref.watch(erpConnectionsProvider);
    final sharedFolderAsync = ref.watch(sharedFolderProvider);
    final isManager = ref.watch(isErpManagerProvider);

    return Scaffold(
      appBar: AppBar(
        title: const Text('ERP & ODBC Connections'),
        actions: [
          if (isManager)
            OutlinedButton.icon(
              icon: const Icon(Icons.folder_shared),
              label: const Text('Shared Folder'),
              onPressed: () => Navigator.push(
                context,
                MaterialPageRoute(builder: (_) => const AddSharedFolderScreen()),
              ).then((saved) {
                if (saved == true) {
                  ref.invalidate(erpConnectionsProvider);
                  ref.invalidate(sharedFolderProvider);
                }
              }),
            ),
          if (isManager) const SizedBox(width: 8),
          OutlinedButton.icon(
            icon: const Icon(Icons.add_link),
            label: const Text('Add ERP'),
            onPressed: () => Navigator.push(
              context,
              MaterialPageRoute(builder: (_) => const AddErpConnectionScreen()),
            ).then((saved) {
              if (saved == true) ref.invalidate(erpConnectionsProvider);
            }),
          ),
          const SizedBox(width: 8),
          FilledButton.icon(
            icon: const Icon(Icons.add),
            label: const Text('Promun Wizard'),
            onPressed: () => Navigator.push(
              context,
              MaterialPageRoute(builder: (_) => const PromunWizardScreen()),
            ).then((_) => ref.invalidate(erpConnectionsProvider)),
          ),
          const SizedBox(width: 8),
        ],
      ),
      body: Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          const DataSourceModesPanel(),
          sharedFolderAsync.when(
            loading: () => const SizedBox.shrink(),
            error: (_, __) => const SizedBox.shrink(),
            data: (info) => _SharedFolderBanner(
              info: info,
              isManager: isManager,
              onConnect: isManager
                  ? () => Navigator.push(
                        context,
                        MaterialPageRoute(builder: (_) => const AddSharedFolderScreen()),
                      ).then((saved) {
                        if (saved == true) {
                          ref.invalidate(erpConnectionsProvider);
                          ref.invalidate(sharedFolderProvider);
                        }
                      })
                  : null,
            ),
          ),
          Expanded(
            child: LayoutBuilder(
              builder: (context, constraints) {
                final connectionsPanel = _ConnectionsPanel(
                  connectionsAsync: connectionsAsync,
                  isManager: isManager,
                  onSync: (id) => _sync(ref, id),
                  onDelete: (id, name) => _delete(context, ref, id, name),
                  onConnectSharedFolder: isManager
                      ? () => Navigator.push(
                            context,
                            MaterialPageRoute(builder: (_) => const AddSharedFolderScreen()),
                          ).then((saved) {
                            if (saved == true) {
                              ref.invalidate(erpConnectionsProvider);
                              ref.invalidate(sharedFolderProvider);
                            }
                          })
                      : null,
                  onRetry: () => ref.invalidate(erpConnectionsProvider),
                );
                final sidebar = _SupportedConnectorsPanel(
                  connectors: _connectors,
                  onConnectorTap: (label) {
                    final type = connectorTypeFromLabel(label);
                    if (type == null) {
                      Navigator.push(
                        context,
                        MaterialPageRoute(builder: (_) => const PromunWizardScreen()),
                      ).then((_) => ref.invalidate(erpConnectionsProvider));
                      return;
                    }
                    Navigator.push(
                      context,
                      MaterialPageRoute(builder: (_) => AddErpConnectionScreen(initialConnectorType: type)),
                    ).then((saved) {
                      if (saved == true) ref.invalidate(erpConnectionsProvider);
                    });
                  },
                );
                final isWide = constraints.maxWidth >= 960;

                if (isWide) {
                  return Row(
                    crossAxisAlignment: CrossAxisAlignment.stretch,
                    children: [
                      Expanded(flex: 3, child: connectionsPanel),
                      SizedBox(
                        width: 320,
                        child: SingleChildScrollView(
                          padding: const EdgeInsets.only(top: 16, bottom: 16),
                          child: Column(
                            crossAxisAlignment: CrossAxisAlignment.stretch,
                            children: [
                              sidebar,
                              const ImportTemplatesPanel(),
                            ],
                          ),
                        ),
                      ),
                    ],
                  );
                }

                return Column(
                  crossAxisAlignment: CrossAxisAlignment.stretch,
                  children: [
                    Expanded(flex: 3, child: connectionsPanel),
                    Expanded(
                      flex: 2,
                      child: SingleChildScrollView(
                        child: Column(
                          crossAxisAlignment: CrossAxisAlignment.stretch,
                          children: [
                            sidebar,
                            const ImportTemplatesPanel(),
                          ],
                        ),
                      ),
                    ),
                  ],
                );
              },
            ),
          ),
        ],
      ),
    );
  }

  Future<void> _sync(WidgetRef ref, String id) async {
    await ref.read(erpRepositoryProvider).syncConnection(id);
    ref.invalidate(erpConnectionsProvider);
    ref.invalidate(liveStatusProvider);
    ref.invalidate(dashboardProvider);
    ref.invalidate(sharedFolderProvider);
  }

  Future<void> _delete(BuildContext context, WidgetRef ref, String id, String name) async {
    final confirmed = await showDialog<bool>(
      context: context,
      builder: (ctx) => AlertDialog(
        title: const Text('Remove connection?'),
        content: Text('Delete "$name"? You can add it again manually at any time.'),
        actions: [
          TextButton(onPressed: () => Navigator.pop(ctx, false), child: const Text('Cancel')),
          FilledButton(onPressed: () => Navigator.pop(ctx, true), child: const Text('Delete')),
        ],
      ),
    );
    if (confirmed != true || !context.mounted) return;

    await ref.read(erpRepositoryProvider).deleteConnection(id);
    ref.invalidate(erpConnectionsProvider);
    ref.invalidate(liveStatusProvider);
    ref.invalidate(dashboardProvider);
    ref.invalidate(sharedFolderProvider);
  }
}

class _SharedFolderBanner extends StatelessWidget {
  const _SharedFolderBanner({
    required this.info,
    required this.isManager,
    this.onConnect,
  });

  final Map<String, dynamic> info;
  final bool isManager;
  final VoidCallback? onConnect;

  @override
  Widget build(BuildContext context) {
    if (info['configured'] != true) {
      if (!isManager) return const SizedBox.shrink();
      return Padding(
        padding: const EdgeInsets.fromLTRB(16, 8, 16, 0),
        child: Material(
          color: Theme.of(context).colorScheme.surfaceContainerHighest,
          borderRadius: BorderRadius.circular(12),
          child: ListTile(
            leading: const Icon(Icons.folder_shared),
            title: const Text('No shared data folder yet'),
            subtitle: const Text('Connect a folder where you add CSV files and all users can view imported data.'),
            trailing: const Icon(Icons.chevron_right),
            onTap: onConnect,
          ),
        ),
      );
    }

    final connection = info['connection'] as Map<String, dynamic>? ?? {};
    final folderPath = info['folderPath'] as String? ?? '';
    final instructions = info['instructions'] as String? ?? '';
    final accessMode = connection['accessMode'] as String? ?? '';

    return Padding(
      padding: const EdgeInsets.fromLTRB(16, 8, 16, 0),
      child: Material(
        color: Theme.of(context).colorScheme.secondaryContainer.withValues(alpha: 0.35),
        borderRadius: BorderRadius.circular(12),
        child: Padding(
          padding: const EdgeInsets.all(16),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Row(
                children: [
                  Icon(Icons.folder_shared, color: Theme.of(context).colorScheme.secondary),
                  const SizedBox(width: 8),
                  Text('Shared Data Folder', style: Theme.of(context).textTheme.titleSmall),
                  const Spacer(),
                  Chip(label: Text(accessMode), visualDensity: VisualDensity.compact),
                ],
              ),
              const SizedBox(height: 8),
              SelectableText(folderPath, style: Theme.of(context).textTheme.bodyMedium),
              const SizedBox(height: 6),
              Text(instructions, style: Theme.of(context).textTheme.bodySmall),
            ],
          ),
        ),
      ),
    );
  }
}

class _ConnectionsPanel extends StatelessWidget {
  const _ConnectionsPanel({
    required this.connectionsAsync,
    required this.isManager,
    required this.onSync,
    required this.onDelete,
    required this.onConnectSharedFolder,
    required this.onRetry,
  });

  final AsyncValue<List<dynamic>> connectionsAsync;
  final bool isManager;
  final Future<void> Function(String id) onSync;
  final Future<void> Function(String id, String name) onDelete;
  final VoidCallback? onConnectSharedFolder;
  final VoidCallback onRetry;

  @override
  Widget build(BuildContext context) {
    return connectionsAsync.when(
      loading: () => const Center(child: CircularProgressIndicator()),
      error: (e, _) => ApiErrorView(
        message: friendlyApiError(e),
        onRetry: onRetry,
      ),
      data: (connections) {
        if (connections.isEmpty) {
          return Center(
            child: Column(
              mainAxisSize: MainAxisSize.min,
              children: [
                const Icon(Icons.cable, size: 48),
                const Text('No ERP connections configured.'),
                const SizedBox(height: 8),
                Text(
                  isManager
                      ? 'Connect a shared data folder, ERP system, or Promun integration.'
                      : 'An administrator can connect data sources. You will be able to view imported data here.',
                  textAlign: TextAlign.center,
                  style: Theme.of(context).textTheme.bodySmall,
                ),
                const SizedBox(height: 12),
                Wrap(
                  spacing: 8,
                  runSpacing: 8,
                  alignment: WrapAlignment.center,
                  children: [
                    if (isManager && onConnectSharedFolder != null)
                      FilledButton.icon(
                        onPressed: onConnectSharedFolder,
                        icon: const Icon(Icons.folder_shared),
                        label: const Text('Shared Data Folder'),
                      ),
                    if (isManager)
                      FilledButton(
                      onPressed: () => Navigator.push(
                        context,
                        MaterialPageRoute(builder: (_) => const AddErpConnectionScreen()),
                      ).then((saved) {
                        if (saved == true) onRetry();
                      }),
                      child: const Text('Add ERP Connection'),
                    ),
                    OutlinedButton(
                      onPressed: () => Navigator.push(
                        context,
                        MaterialPageRoute(builder: (_) => const PromunWizardScreen()),
                      ),
                      child: const Text('Setup Promun ERP'),
                    ),
                  ],
                ),
              ],
            ),
          );
        }

        return ListView.builder(
          padding: const EdgeInsets.all(16),
          itemCount: connections.length,
          itemBuilder: (_, i) {
            final c = connections[i];
            final isPromun = '${c['connectorType']}'.contains('Promun');
            final method = '${c['method'] ?? 'Unknown'}';
            final status = '${c['lastSyncStatus'] ?? 'Never synced'}';
            final isShared = c['isSharedDataFolder'] == true;
            final canManage = c['canManage'] as bool? ?? true;
            final folderPath = c['folderPath'] as String?;
            return Card(
              child: ListTile(
                leading: Icon(isShared ? Icons.folder_shared : (isPromun ? Icons.account_balance : Icons.link)),
                title: Text(c['name'] ?? ''),
                subtitle: Text(
                  isShared && folderPath != null
                      ? '$method · $folderPath'
                      : '$method · $status',
                  maxLines: 2,
                  overflow: TextOverflow.ellipsis,
                ),
                trailing: Row(
                  mainAxisSize: MainAxisSize.min,
                  children: [
                    if (isShared)
                      Chip(
                        label: Text(canManage ? 'Shared · Admin' : 'Shared · View'),
                        visualDensity: VisualDensity.compact,
                      )
                    else if (method == 'FileImport')
                      const Chip(label: Text('Batch'), visualDensity: VisualDensity.compact)
                    else if (status.toLowerCase().contains('completed') || status.toLowerCase() == 'running')
                      const Chip(label: Text('Live'), visualDensity: VisualDensity.compact)
                    else if (method != 'FileImport')
                      Chip(
                        label: const Text('Not connected'),
                        visualDensity: VisualDensity.compact,
                        backgroundColor: Theme.of(context).colorScheme.surfaceContainerHighest,
                      ),
                    if (isPromun)
                      IconButton(
                        icon: const Icon(Icons.monitor_heart),
                        tooltip: 'Monitor',
                        onPressed: () => Navigator.push(
                          context,
                          MaterialPageRoute(
                            builder: (_) => PromunMonitoringScreen(connectionId: c['id']),
                          ),
                        ),
                      ),
                    if (canManage)
                      IconButton(
                        icon: const Icon(Icons.sync),
                        tooltip: 'Sync now',
                        onPressed: () => onSync(c['id']),
                      ),
                    if (canManage)
                      IconButton(
                        icon: const Icon(Icons.delete_outline),
                        tooltip: 'Remove connection',
                        onPressed: () => onDelete('${c['id']}', '${c['name'] ?? ''}'),
                      ),
                  ],
                ),
              ),
            );
          },
        );
      },
    );
  }
}

class _SupportedConnectorsPanel extends StatelessWidget {
  const _SupportedConnectorsPanel({required this.connectors, required this.onConnectorTap});

  final List<String> connectors;
  final ValueChanged<String> onConnectorTap;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    return Card(
      margin: const EdgeInsets.fromLTRB(0, 0, 16, 0),
      clipBehavior: Clip.antiAlias,
      child: Padding(
        padding: const EdgeInsets.all(16),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          mainAxisSize: MainAxisSize.min,
          children: [
            Text('Supported Connectors', style: theme.textTheme.titleMedium),
            const SizedBox(height: 8),
            ...connectors.map(
              (c) => ListTile(
                dense: true,
                visualDensity: VisualDensity.compact,
                contentPadding: EdgeInsets.zero,
                leading: Icon(
                  c.startsWith('Promun') ? Icons.star : Icons.link,
                  size: 20,
                  color: c.startsWith('Promun') ? Colors.amber : null,
                ),
                title: Text(c, style: theme.textTheme.bodyMedium),
                trailing: const Icon(Icons.chevron_right, size: 18),
                onTap: () => onConnectorTap(c),
              ),
            ),
            const Divider(height: 24),
            Text('Other ERP Systems', style: theme.textTheme.titleSmall),
            const SizedBox(height: 4),
            Text(
              'Tap a connector to configure Sage, SAP, Oracle, Dynamics, Pastel, QuickBooks, or CSV file import.',
              style: theme.textTheme.bodySmall,
            ),
            const Divider(height: 24),
            Text('Promun Integration', style: theme.textTheme.titleSmall),
            const SizedBox(height: 4),
            Text(
              'Direct OpenEdge Progress ODBC connectivity with schema discovery, CDC, ETL, and monitoring.',
              style: theme.textTheme.bodySmall,
            ),
          ],
        ),
      ),
    );
  }
}
