import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:forensic_platform/core/providers/auth_provider.dart';
import 'package:forensic_platform/core/providers/session_guard.dart';
import 'package:forensic_platform/features/erp/data/erp_repository.dart';
import 'package:forensic_platform/shared/widgets/api_error_view.dart';

class AddErpConnectionScreen extends ConsumerStatefulWidget {
  const AddErpConnectionScreen({super.key, this.initialConnectorType});

  final String? initialConnectorType;

  @override
  ConsumerState<AddErpConnectionScreen> createState() => _AddErpConnectionScreenState();
}

class _AddErpConnectionScreenState extends ConsumerState<AddErpConnectionScreen> {
  ErpConnectorDefinition? _selected;
  String? _defaultsAppliedFor;
  String _schedule = 'Manual';
  bool _saving = false;
  String? _error;

  final _nameController = TextEditingController();
  final _serverController = TextEditingController();
  final _databaseController = TextEditingController();
  final _usernameController = TextEditingController();
  final _passwordController = TextEditingController();
  final _apiUrlController = TextEditingController();
  final _apiKeyController = TextEditingController();
  final _filePathController = TextEditingController();
  final _folderPathController = TextEditingController(text: r'C:\Users\Admin\Documents\forencic\data\thesis');
  bool _useFolderImport = true;

  @override
  void dispose() {
    _nameController.dispose();
    _serverController.dispose();
    _databaseController.dispose();
    _usernameController.dispose();
    _passwordController.dispose();
    _apiUrlController.dispose();
    _apiKeyController.dispose();
    _filePathController.dispose();
    _folderPathController.dispose();
    super.dispose();
  }

  void _applyDefaults(ErpConnectorDefinition connector) {
    _nameController.text = '${connector.name} Connection';
    if (connector.usesDatabase) {
      _serverController.text = 'localhost';
      _databaseController.text = connector.connectorType.toLowerCase().contains('sage') ? 'SageEvolution' : 'erp_db';
    }
    if (connector.usesRestApi) {
      _apiUrlController.text = 'https://erp.example.com/api/v1';
    }
  }

  Future<void> _save() async {
    final connector = _selected;
    if (connector == null) {
      setState(() => _error = 'Select an ERP system to continue.');
      return;
    }
    if (_nameController.text.trim().isEmpty) {
      setState(() => _error = 'Enter a connection name.');
      return;
    }

    setState(() {
      _saving = true;
      _error = null;
    });

    try {
      ensureAuthenticatedSession(ref.read(authProvider));
      final payload = <String, dynamic>{
        'name': _nameController.text.trim(),
        'connectorType': connector.connectorType,
        'schedule': _schedule,
      };

      if (connector.usesDatabase) {
        payload.addAll({
          'server': _serverController.text.trim(),
          'database': _databaseController.text.trim(),
          'username': _usernameController.text.trim(),
          'password': _passwordController.text,
          'databaseProvider': 'SqlServer',
        });
      } else if (connector.usesRestApi) {
        payload.addAll({
          'apiBaseUrl': _apiUrlController.text.trim(),
          'apiKey': _apiKeyController.text.trim().isEmpty ? null : _apiKeyController.text.trim(),
          'username': _usernameController.text.trim().isEmpty ? null : _usernameController.text.trim(),
          'password': _passwordController.text.isEmpty ? null : _passwordController.text,
        });
      } else if (connector.usesFileImport) {
        if (_useFolderImport) {
          payload.addAll({
            'folderPath': _folderPathController.text.trim(),
            'filePattern': '*.csv',
            'fileFormat': 'CSV',
            'watchFolder': true,
          });
        } else {
          payload.addAll({
            'filePath': _filePathController.text.trim(),
            'fileFormat': 'CSV',
          });
        }
      }

      final repo = ref.read(erpRepositoryProvider);
      final created = await repo.createConnection(payload);
      ref.invalidate(erpConnectionsProvider);

      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(content: Text('${created['name']} connected successfully')),
      );
      Navigator.pop(context, true);
    } catch (e) {
      setState(() => _error = friendlyApiError(e));
    } finally {
      if (mounted) setState(() => _saving = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    final connectorsAsync = ref.watch(erpConnectorsCatalogProvider);
    final theme = Theme.of(context);

    return Scaffold(
      appBar: AppBar(title: const Text('Add ERP Connection')),
      body: connectorsAsync.when(
        loading: () => const Center(child: CircularProgressIndicator()),
        error: (e, _) => ApiErrorView(
          message: friendlyApiError(e),
          onRetry: () => ref.invalidate(erpConnectorsCatalogProvider),
        ),
        data: (connectors) {
          _selected ??= _resolveInitial(connectors);
          if (_selected != null && _defaultsAppliedFor != _selected!.connectorType) {
            _applyDefaults(_selected!);
            _defaultsAppliedFor = _selected!.connectorType;
          }

          return SingleChildScrollView(
            padding: const EdgeInsets.all(24),
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Text(
                  'Connect Sage, SAP, Oracle, Dynamics, Pastel, QuickBooks, or import from CSV.',
                  style: theme.textTheme.bodyLarge?.copyWith(color: theme.colorScheme.onSurfaceVariant),
                ),
                const SizedBox(height: 24),
                Text('ERP System', style: theme.textTheme.titleMedium),
                const SizedBox(height: 12),
                Wrap(
                  spacing: 8,
                  runSpacing: 8,
                  children: connectors.where((c) => !c.isSharedDataFolder).map((c) {
                    final selected = _selected?.connectorType == c.connectorType;
                    return FilterChip(
                      selected: selected,
                      label: Text(c.name),
                      onSelected: (_) {
                        setState(() {
                          _selected = c;
                          _defaultsAppliedFor = null;
                          _error = null;
                        });
                      },
                    );
                  }).toList(),
                ),
                if (_selected != null) ...[
                  const SizedBox(height: 8),
                  Text(_selected!.description, style: theme.textTheme.bodySmall),
                  const SizedBox(height: 24),
                  Text('Connection Details', style: theme.textTheme.titleMedium),
                  const SizedBox(height: 12),
                  TextField(
                    controller: _nameController,
                    decoration: const InputDecoration(labelText: 'Connection name'),
                  ),
                  const SizedBox(height: 12),
                  if (_selected!.usesDatabase) ...[
                    TextField(controller: _serverController, decoration: const InputDecoration(labelText: 'Database server')),
                    const SizedBox(height: 12),
                    TextField(controller: _databaseController, decoration: const InputDecoration(labelText: 'Database name')),
                    const SizedBox(height: 12),
                    TextField(controller: _usernameController, decoration: const InputDecoration(labelText: 'Username')),
                    const SizedBox(height: 12),
                    TextField(
                      controller: _passwordController,
                      decoration: const InputDecoration(labelText: 'Password'),
                      obscureText: true,
                    ),
                  ] else if (_selected!.usesRestApi) ...[
                    TextField(
                      controller: _apiUrlController,
                      decoration: const InputDecoration(labelText: 'API base URL'),
                    ),
                    const SizedBox(height: 12),
                    TextField(
                      controller: _apiKeyController,
                      decoration: const InputDecoration(labelText: 'API key (optional)'),
                    ),
                    const SizedBox(height: 12),
                    TextField(controller: _usernameController, decoration: const InputDecoration(labelText: 'Username (optional)')),
                    const SizedBox(height: 12),
                    TextField(
                      controller: _passwordController,
                      decoration: const InputDecoration(labelText: 'Password (optional)'),
                      obscureText: true,
                    ),
                  ] else if (_selected!.usesFileImport) ...[
                    SegmentedButton<bool>(
                      segments: const [
                        ButtonSegment(value: true, label: Text('Folder'), icon: Icon(Icons.folder_open)),
                        ButtonSegment(value: false, label: Text('Single file'), icon: Icon(Icons.insert_drive_file)),
                      ],
                      selected: {_useFolderImport},
                      onSelectionChanged: (value) => setState(() => _useFolderImport = value.first),
                    ),
                    const SizedBox(height: 12),
                    if (_useFolderImport)
                      TextField(
                        controller: _folderPathController,
                        decoration: const InputDecoration(
                          labelText: 'Folder path',
                          helperText: 'Drop ERP CSV exports here. Download templates from the ERP page.',
                        ),
                      )
                    else
                      TextField(
                        controller: _filePathController,
                        decoration: const InputDecoration(
                          labelText: 'CSV file path',
                          helperText: 'Path to a single expenditure CSV export.',
                        ),
                      ),
                    const SizedBox(height: 8),
                    Text(
                      'Folder imports are batch-only. Real-time notifications require an ERP or database connection.',
                      style: theme.textTheme.bodySmall?.copyWith(color: theme.colorScheme.outline),
                    ),
                  ],
                  const SizedBox(height: 16),
                  DropdownButtonFormField<String>(
                    initialValue: _schedule,
                    decoration: const InputDecoration(labelText: 'Sync schedule'),
                    items: [
                      const DropdownMenuItem(value: 'Manual', child: Text('Manual')),
                      const DropdownMenuItem(value: 'Daily', child: Text('Daily')),
                      const DropdownMenuItem(value: 'Hourly', child: Text('Hourly')),
                      const DropdownMenuItem(value: 'Weekly', child: Text('Weekly')),
                      if (!_selected!.usesFileImport) ...[
                        const DropdownMenuItem(value: 'Every5Minutes', child: Text('Every 5 minutes (live)')),
                        const DropdownMenuItem(value: 'RealTime', child: Text('Real-time (live)')),
                      ],
                    ],
                    onChanged: (value) => setState(() => _schedule = value ?? 'Manual'),
                  ),
                  if (_error != null) ...[
                    const SizedBox(height: 16),
                    Text(_error!, style: TextStyle(color: theme.colorScheme.error)),
                  ],
                  const SizedBox(height: 24),
                  Row(
                    children: [
                      OutlinedButton(
                        onPressed: _saving ? null : () => Navigator.pop(context),
                        child: const Text('Cancel'),
                      ),
                      const SizedBox(width: 12),
                      FilledButton.icon(
                        onPressed: _saving ? null : _save,
                        icon: _saving
                            ? const SizedBox(width: 16, height: 16, child: CircularProgressIndicator(strokeWidth: 2))
                            : const Icon(Icons.save),
                        label: Text(_saving ? 'Saving…' : 'Save Connection'),
                      ),
                    ],
                  ),
                ],
              ],
            ),
          );
        },
      ),
    );
  }

  ErpConnectorDefinition? _resolveInitial(List<ErpConnectorDefinition> connectors) {
    if (widget.initialConnectorType == null) return null;
    for (final connector in connectors) {
      if (connector.connectorType == widget.initialConnectorType) return connector;
    }
    return null;
  }
}

String? connectorTypeFromLabel(String label) {
  if (label.startsWith('Promun')) return null;
  return switch (label) {
    'Sage Evolution' => 'SageEvolution',
    'Sage 300' => 'Sage300',
    'SAP' => 'SAP',
    'Oracle ERP' => 'OracleErp',
    'Microsoft Dynamics' => 'MicrosoftDynamics',
    'Pastel' => 'Pastel',
    'QuickBooks' => 'QuickBooks',
    'Custom ERP' => 'Custom',
    _ => null,
  };
}
