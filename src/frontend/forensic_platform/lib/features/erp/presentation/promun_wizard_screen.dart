import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:forensic_platform/features/erp/data/promun_repository.dart';
import 'package:forensic_platform/features/erp/presentation/promun_monitoring_screen.dart';

class PromunWizardScreen extends ConsumerStatefulWidget {
  const PromunWizardScreen({super.key});

  @override
  ConsumerState<PromunWizardScreen> createState() => _PromunWizardScreenState();
}

class _PromunWizardScreenState extends ConsumerState<PromunWizardScreen> {
  int _step = 0;
  String? _connectionId;
  bool _testing = false;
  String? _testResult;

  final _nameController = TextEditingController(text: 'Promun ERP Production');
  final _serverController = TextEditingController(text: 'localhost');
  final _databaseController = TextEditingController(text: 'promun');
  final _portController = TextEditingController(text: '9998');
  final _usernameController = TextEditingController(text: 'promun_readonly');
  final _passwordController = TextEditingController(text: 'readonly');
  final _dsnController = TextEditingController();

  String _driverType = 'OpenEdge';
  String _schedule = 'Daily';
  bool _useDsn = false;
  bool _useSsl = false;
  bool _readOnly = true;

  @override
  void dispose() {
    _nameController.dispose();
    _serverController.dispose();
    _databaseController.dispose();
    _portController.dispose();
    _usernameController.dispose();
    _passwordController.dispose();
    _dsnController.dispose();
    super.dispose();
  }

  Map<String, dynamic> _odbcPayload() => {
        'serverName': _serverController.text,
        'databaseName': _databaseController.text,
        'port': int.tryParse(_portController.text) ?? 9998,
        'driverType': _driverType,
        'dsn': _dsnController.text.isEmpty ? null : _dsnController.text,
        'useDsn': _useDsn,
        'useSsl': _useSsl,
        'readOnly': _readOnly,
        'poolSize': 5,
        'username': _usernameController.text,
        'password': _passwordController.text,
      };

  Future<void> _testConnection() async {
    setState(() { _testing = true; _testResult = null; });
    try {
      final repo = ref.read(promunRepositoryProvider);
      final result = _connectionId != null
          ? await repo.testConnection(_connectionId!)
          : await repo.testConnectionConfig(_odbcPayload());
      setState(() => _testResult = result['success'] == true
          ? 'Connected (${result['latencyMs'] ?? result['latency_ms']}ms) - ${result['message']}'
          : 'Failed: ${result['message']}');
    } catch (e) {
      setState(() => _testResult = 'Error: $e');
    } finally {
      setState(() => _testing = false);
    }
  }

  Future<void> _createConnection() async {
    final repo = ref.read(promunRepositoryProvider);
    final result = await repo.createConnection({
      'name': _nameController.text,
      'odbc': _odbcPayload(),
      'schedule': _schedule,
    });
    setState(() => _connectionId = result['id'] as String?);
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(title: const Text('Promun ERP Integration Wizard')),
      body: Stepper(
        currentStep: _step,
        onStepContinue: () async {
          if (_step == 1) await _createConnection();
          if (_step < 3) setState(() => _step++);
        },
        onStepCancel: () { if (_step > 0) setState(() => _step--); },
        steps: [
          Step(
            title: const Text('ODBC Connection'),
            isActive: _step >= 0,
            content: Column(children: [
              TextField(controller: _nameController, decoration: const InputDecoration(labelText: 'Connection Name')),
              TextField(controller: _serverController, decoration: const InputDecoration(labelText: 'Server Name')),
              TextField(controller: _databaseController, decoration: const InputDecoration(labelText: 'Database Name')),
              TextField(controller: _portController, decoration: const InputDecoration(labelText: 'Port'), keyboardType: TextInputType.number),
              DropdownButtonFormField<String>(
                value: _driverType,
                decoration: const InputDecoration(labelText: 'ODBC Driver'),
                items: const [
                  DropdownMenuItem(value: 'OpenEdge', child: Text('OpenEdge ODBC Driver')),
                  DropdownMenuItem(value: 'ProgressDataDirect', child: Text('Progress DataDirect ODBC')),
                  DropdownMenuItem(value: 'JdbcOdbcBridge', child: Text('JDBC-ODBC Bridge')),
                ],
                onChanged: (v) => setState(() => _driverType = v ?? 'OpenEdge'),
              ),
              SwitchListTile(title: const Text('Use DSN'), value: _useDsn, onChanged: (v) => setState(() => _useDsn = v)),
              if (_useDsn) TextField(controller: _dsnController, decoration: const InputDecoration(labelText: 'DSN Name')),
              TextField(controller: _usernameController, decoration: const InputDecoration(labelText: 'Username')),
              TextField(controller: _passwordController, decoration: const InputDecoration(labelText: 'Password'), obscureText: true),
              SwitchListTile(title: const Text('SSL/TLS'), value: _useSsl, onChanged: (v) => setState(() => _useSsl = v)),
              SwitchListTile(title: const Text('Read-Only Mode'), value: _readOnly, onChanged: (v) => setState(() => _readOnly = v)),
              const SizedBox(height: 12),
              FilledButton(onPressed: _testing ? null : _testConnection, child: _testing ? const CircularProgressIndicator() : const Text('Test Connection')),
              if (_testResult != null) Padding(padding: const EdgeInsets.only(top: 8), child: Text(_testResult!)),
            ]),
          ),
          Step(
            title: const Text('Schedule & Mapping'),
            isActive: _step >= 1,
            content: Column(crossAxisAlignment: CrossAxisAlignment.start, children: [
              DropdownButtonFormField<String>(
                value: _schedule,
                decoration: const InputDecoration(labelText: 'Synchronization Schedule'),
                items: const [
                  DropdownMenuItem(value: 'RealTime', child: Text('Real-Time')),
                  DropdownMenuItem(value: 'Every5Minutes', child: Text('Every 5 Minutes')),
                  DropdownMenuItem(value: 'Hourly', child: Text('Hourly')),
                  DropdownMenuItem(value: 'Daily', child: Text('Daily')),
                  DropdownMenuItem(value: 'Weekly', child: Text('Weekly')),
                  DropdownMenuItem(value: 'Manual', child: Text('Manual')),
                ],
                onChanged: (v) => setState(() => _schedule = v ?? 'Daily'),
              ),
              const SizedBox(height: 16),
              const Text('Default Promun mappings will be created for:'),
              const Text('• Payments, Suppliers, Budgets, Employees, Purchase Orders'),
              const Text('• Plus 21 additional Promun data modules'),
            ]),
          ),
          Step(
            title: const Text('Schema Discovery'),
            isActive: _step >= 2,
            content: _connectionId == null
                ? const Text('Complete previous step to discover schema.')
                : _SchemaDiscoveryPanel(connectionId: _connectionId!),
          ),
          Step(
            title: const Text('Complete'),
            isActive: _step >= 3,
            content: Column(crossAxisAlignment: CrossAxisAlignment.start, children: [
              const Text('Promun ERP connection configured successfully.'),
              if (_connectionId != null) Text('Connection ID: $_connectionId'),
              const SizedBox(height: 16),
              FilledButton.icon(
                icon: const Icon(Icons.monitor_heart),
                label: const Text('Open Monitoring Dashboard'),
                onPressed: _connectionId == null ? null : () {
                  Navigator.push(context, MaterialPageRoute(
                    builder: (_) => PromunMonitoringScreen(connectionId: _connectionId!),
                  ));
                },
              ),
            ]),
          ),
        ],
      ),
    );
  }
}

class _SchemaDiscoveryPanel extends ConsumerWidget {
  const _SchemaDiscoveryPanel({required this.connectionId});
  final String connectionId;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final future = ref.watch(_schemaProvider(connectionId));
    return future.when(
      loading: () => const CircularProgressIndicator(),
      error: (e, _) => Text('Discovery failed: $e'),
      data: (tables) => SizedBox(
        height: 300,
        child: ListView.builder(
          itemCount: tables.length,
          itemBuilder: (_, i) {
            final t = tables[i];
            return ListTile(
              dense: true,
              leading: const Icon(Icons.table_chart),
              title: Text('${t['schema']}.${t['name']}'),
              subtitle: Text(t['type'] ?? 'TABLE'),
            );
          },
        ),
      ),
    );
  }
}

final _schemaProvider = FutureProvider.family<List<Map<String, dynamic>>, String>((ref, connectionId) async {
  final tables = await ref.read(promunRepositoryProvider).discoverSchema(connectionId);
  return tables.cast<Map<String, dynamic>>();
});
