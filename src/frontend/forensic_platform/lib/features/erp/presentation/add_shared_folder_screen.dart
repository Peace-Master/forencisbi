import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:forensic_platform/core/providers/erp_access_provider.dart';
import 'package:forensic_platform/core/providers/live_status_provider.dart';
import 'package:forensic_platform/core/providers/session_guard.dart';
import 'package:forensic_platform/features/dashboard/presentation/dashboard_screen.dart';
import 'package:forensic_platform/features/erp/data/erp_repository.dart';
import 'package:forensic_platform/shared/widgets/api_error_view.dart';

class AddSharedFolderScreen extends ConsumerStatefulWidget {
  const AddSharedFolderScreen({super.key});

  @override
  ConsumerState<AddSharedFolderScreen> createState() => _AddSharedFolderScreenState();
}

class _AddSharedFolderScreenState extends ConsumerState<AddSharedFolderScreen> {
  final _nameController = TextEditingController(text: 'Shared Data Folder');
  final _folderController = TextEditingController(text: r'C:\Users\Admin\Documents\forencic\data\imports');
  String _schedule = 'Hourly';
  bool _saving = false;
  String? _error;

  @override
  void dispose() {
    _nameController.dispose();
    _folderController.dispose();
    super.dispose();
  }

  Future<void> _save() async {
    if (_nameController.text.trim().isEmpty || _folderController.text.trim().isEmpty) {
      setState(() => _error = 'Enter a connection name and folder path.');
      return;
    }

    setState(() {
      _saving = true;
      _error = null;
    });

    try {
      await ref.read(erpRepositoryProvider).createSharedFolderConnection(
            name: _nameController.text.trim(),
            folderPath: _folderController.text.trim(),
            schedule: _schedule,
          );
      ref.invalidate(erpConnectionsProvider);
      ref.invalidate(sharedFolderProvider);
      ref.invalidate(liveStatusProvider);
      ref.invalidate(dashboardProvider);

      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(content: Text('Shared data folder connected. Drop CSV files and run Sync.')),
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
    final theme = Theme.of(context);

    return Scaffold(
      appBar: AppBar(title: const Text('Shared Data Folder')),
      body: SingleChildScrollView(
        padding: const EdgeInsets.all(24),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Card(
              color: theme.colorScheme.primaryContainer.withValues(alpha: 0.35),
              child: Padding(
                padding: const EdgeInsets.all(16),
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Row(
                      children: [
                        Icon(Icons.folder_shared, color: theme.colorScheme.primary),
                        const SizedBox(width: 12),
                        Text('Admin adds data · Everyone views', style: theme.textTheme.titleMedium),
                      ],
                    ),
                    const SizedBox(height: 8),
                    Text(
                      'Administrators drop CSV exports into the shared folder and run Sync. '
                      'All other users can view imported transactions, dashboards, and analytics — they cannot change the folder or sync.',
                      style: theme.textTheme.bodySmall,
                    ),
                  ],
                ),
              ),
            ),
            const SizedBox(height: 24),
            TextField(
              controller: _nameController,
              decoration: const InputDecoration(labelText: 'Connection name'),
            ),
            const SizedBox(height: 12),
            TextField(
              controller: _folderController,
              decoration: const InputDecoration(
                labelText: 'Shared folder path',
                helperText: 'Create this folder on the server/PC running the API. Use ERP templates for CSV format.',
              ),
            ),
            const SizedBox(height: 16),
            DropdownButtonFormField<String>(
              initialValue: _schedule,
              decoration: const InputDecoration(labelText: 'Auto-sync schedule'),
              items: const [
                DropdownMenuItem(value: 'Manual', child: Text('Manual — sync when admin chooses')),
                DropdownMenuItem(value: 'Hourly', child: Text('Hourly')),
                DropdownMenuItem(value: 'Daily', child: Text('Daily')),
                DropdownMenuItem(value: 'Weekly', child: Text('Weekly')),
              ],
              onChanged: (value) => setState(() => _schedule = value ?? 'Hourly'),
            ),
            if (_error != null) ...[
              const SizedBox(height: 16),
              Text(_error!, style: TextStyle(color: theme.colorScheme.error)),
            ],
            const SizedBox(height: 24),
            Row(
              children: [
                OutlinedButton(onPressed: _saving ? null : () => Navigator.pop(context), child: const Text('Cancel')),
                const SizedBox(width: 12),
                FilledButton.icon(
                  onPressed: _saving ? null : _save,
                  icon: _saving
                      ? const SizedBox(width: 16, height: 16, child: CircularProgressIndicator(strokeWidth: 2))
                      : const Icon(Icons.folder_shared),
                  label: Text(_saving ? 'Connecting…' : 'Connect Shared Folder'),
                ),
              ],
            ),
          ],
        ),
      ),
    );
  }
}
