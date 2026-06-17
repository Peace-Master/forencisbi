import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:forensic_platform/core/constants/role_labels.dart';
import 'package:forensic_platform/core/providers/auth_provider.dart';
import 'package:forensic_platform/features/analytics/presentation/analytics_screen.dart';
import 'package:forensic_platform/features/dashboard/presentation/dashboard_screen.dart';
import 'package:forensic_platform/features/erp/data/erp_repository.dart';
import 'package:forensic_platform/features/investigations/data/investigation_repository.dart';
import 'package:forensic_platform/features/pos_fraud/data/pos_fraud_repository.dart';
import 'package:forensic_platform/features/settings/data/demo_data_repository.dart';
import 'package:forensic_platform/features/transactions/data/transaction_repository.dart';
import 'package:forensic_platform/features/audit_trail/data/audit_trail_repository.dart';
import 'package:forensic_platform/features/users/data/users_repository.dart';
import 'package:go_router/go_router.dart';

class SettingsScreen extends ConsumerStatefulWidget {
  const SettingsScreen({super.key});

  @override
  ConsumerState<SettingsScreen> createState() => _SettingsScreenState();
}

class _SettingsScreenState extends ConsumerState<SettingsScreen> {
  bool _loadingDemo = false;
  bool _resetting = false;
  bool _savingProfile = false;
  bool _changingPassword = false;
  bool _profileLoaded = false;

  final _emailCtrl = TextEditingController();
  final _firstCtrl = TextEditingController();
  final _lastCtrl = TextEditingController();
  final _phoneCtrl = TextEditingController();
  final _currentPasswordCtrl = TextEditingController();
  final _newPasswordCtrl = TextEditingController();

  @override
  void dispose() {
    _emailCtrl.dispose();
    _firstCtrl.dispose();
    _lastCtrl.dispose();
    _phoneCtrl.dispose();
    _currentPasswordCtrl.dispose();
    _newPasswordCtrl.dispose();
    super.dispose();
  }

  void _loadProfileFields(UserProfile profile) {
    if (_profileLoaded) return;
    _emailCtrl.text = profile.email;
    _firstCtrl.text = profile.firstName;
    _lastCtrl.text = profile.lastName;
    _phoneCtrl.text = profile.phoneNumber ?? '';
    _profileLoaded = true;
  }

  Future<void> _saveProfile() async {
    if (_emailCtrl.text.trim().isEmpty) {
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(content: Text('Email is required.')),
      );
      return;
    }

    setState(() => _savingProfile = true);
    final messenger = ScaffoldMessenger.of(context);
    final previousEmail = ref.read(authProvider).user?['email'] as String?;
    try {
      final profile = await ref.read(usersRepositoryProvider).updateProfile(
            email: _emailCtrl.text.trim(),
            firstName: _firstCtrl.text.trim(),
            lastName: _lastCtrl.text.trim(),
            phoneNumber: _phoneCtrl.text.trim().isEmpty ? null : _phoneCtrl.text.trim(),
          );
      ref.read(authProvider.notifier).updateUserProfile({
        'firstName': profile.firstName,
        'lastName': profile.lastName,
        'email': profile.email,
        'roles': profile.roles,
      });
      ref.invalidate(userProfileProvider);
      if (!mounted) return;
      messenger.showSnackBar(
        SnackBar(
          content: Text(
            profile.email != previousEmail
                ? 'Profile updated. Sign in with ${profile.email} next time.'
                : 'Profile updated.',
          ),
        ),
      );
    } catch (e) {
      messenger.showSnackBar(SnackBar(content: Text('Failed to update profile: $e')));
    } finally {
      if (mounted) setState(() => _savingProfile = false);
    }
  }

  Future<void> _changePassword() async {
    if (_currentPasswordCtrl.text.isEmpty || _newPasswordCtrl.text.length < 8) {
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(content: Text('Enter current password and a new password (8+ characters).')),
      );
      return;
    }

    setState(() => _changingPassword = true);
    final messenger = ScaffoldMessenger.of(context);
    try {
      await ref.read(usersRepositoryProvider).changePassword(
            currentPassword: _currentPasswordCtrl.text,
            newPassword: _newPasswordCtrl.text,
          );
      _currentPasswordCtrl.clear();
      _newPasswordCtrl.clear();
      if (!mounted) return;
      messenger.showSnackBar(const SnackBar(content: Text('Password changed.')));
    } catch (e) {
      messenger.showSnackBar(SnackBar(content: Text('Failed to change password: $e')));
    } finally {
      if (mounted) setState(() => _changingPassword = false);
    }
  }

  Future<void> _loadDemoData({bool force = false}) async {
    setState(() => _loadingDemo = true);
    final messenger = ScaffoldMessenger.of(context);

    try {
      final result = await ref.read(demoDataRepositoryProvider).loadDemoData(force: force);
      ref.invalidate(dashboardProvider);
      ref.invalidate(erpConnectionsProvider);
      ref.invalidate(investigationCasesProvider);
      ref.invalidate(allTransactionsProvider(true));
      ref.invalidate(allTransactionsProvider(false));
      ref.invalidate(auditTrailProvider);
      ref.invalidate(auditTrailSummaryProvider);
      ref.invalidate(analyticsEnginesProvider);

      if (!mounted) return;
      messenger.showSnackBar(
        SnackBar(
          content: Text(
            '${result['message']} '
            '(${result['payments'] ?? 0} payments, ${result['autoAnalytics']?['totalFindings'] ?? 0} findings)',
          ),
        ),
      );
    } catch (e) {
      messenger.showSnackBar(SnackBar(content: Text('Failed to load demo data: $e')));
    } finally {
      if (mounted) setState(() => _loadingDemo = false);
    }
  }

  Future<void> _confirmReloadDemo() async {
    final confirmed = await showDialog<bool>(
      context: context,
      builder: (_) => AlertDialog(
        title: const Text('Reload demo data?'),
        content: const Text(
          'This replaces current expenditure data, alerts, ERP connections, and investigations with the Ruwa Local Board thesis demo dataset.',
        ),
        actions: [
          TextButton(onPressed: () => Navigator.pop(context, false), child: const Text('Cancel')),
          FilledButton(onPressed: () => Navigator.pop(context, true), child: const Text('Reload')),
        ],
      ),
    );
    if (confirmed == true) await _loadDemoData(force: true);
  }

  Future<void> _confirmResetData() async {
    final confirmed = await showDialog<bool>(
      context: context,
      builder: (_) => AlertDialog(
        title: const Text('Clear all data?'),
        content: const Text(
          'This removes all transactions, alerts, investigations, ERP connections, POS data, and audit logs. Default user accounts are kept.',
        ),
        actions: [
          TextButton(onPressed: () => Navigator.pop(context, false), child: const Text('Cancel')),
          FilledButton(
            style: FilledButton.styleFrom(backgroundColor: Colors.red),
            onPressed: () => Navigator.pop(context, true),
            child: const Text('Clear all data'),
          ),
        ],
      ),
    );
    if (confirmed != true) return;

    setState(() => _resetting = true);
    final messenger = ScaffoldMessenger.of(context);
    try {
      final result = await ref.read(demoDataRepositoryProvider).resetOperationalData();
      ref.invalidate(dashboardProvider);
      ref.invalidate(erpConnectionsProvider);
      ref.invalidate(investigationCasesProvider);
      ref.invalidate(allTransactionsProvider(true));
      ref.invalidate(allTransactionsProvider(false));
      ref.invalidate(auditTrailProvider);
      ref.invalidate(auditTrailSummaryProvider);
      ref.invalidate(analyticsEnginesProvider);
      ref.invalidate(posFraudSummaryProvider);
      ref.invalidate(posFraudAlertsProvider);

      if (!mounted) return;
      messenger.showSnackBar(SnackBar(content: Text('${result['message']}')));
    } catch (e) {
      messenger.showSnackBar(SnackBar(content: Text('Failed to clear data: $e')));
    } finally {
      if (mounted) setState(() => _resetting = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    final auth = ref.watch(authProvider);
    final profileAsync = ref.watch(userProfileProvider);

    return Scaffold(
      appBar: AppBar(title: const Text('Settings')),
      body: ListView(
        padding: const EdgeInsets.all(24),
        children: [
          profileAsync.when(
            loading: () => const Card(
              child: ListTile(
                leading: CircularProgressIndicator(),
                title: Text('Loading profile…'),
              ),
            ),
            error: (e, _) => Card(
              child: ListTile(
                leading: const Icon(Icons.error_outline),
                title: Text(auth.user?['email'] ?? 'User'),
                subtitle: Text('Could not load profile: $e'),
              ),
            ),
            data: (profile) {
              _loadProfileFields(profile);
              return Card(
                child: Padding(
                  padding: const EdgeInsets.all(16),
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Text('My Profile', style: Theme.of(context).textTheme.titleMedium),
                      const SizedBox(height: 8),
                      Wrap(
                        spacing: 6,
                        children: profile.roles.map((r) => Chip(label: Text(displayRoleName(r)))).toList(),
                      ),
                      const SizedBox(height: 16),
                      TextField(
                        controller: _emailCtrl,
                        keyboardType: TextInputType.emailAddress,
                        autofillHints: const [AutofillHints.email],
                        decoration: const InputDecoration(labelText: 'Email'),
                      ),
                      const SizedBox(height: 12),
                      TextField(controller: _firstCtrl, decoration: const InputDecoration(labelText: 'First name')),
                      const SizedBox(height: 12),
                      TextField(controller: _lastCtrl, decoration: const InputDecoration(labelText: 'Last name')),
                      const SizedBox(height: 12),
                      TextField(controller: _phoneCtrl, decoration: const InputDecoration(labelText: 'Phone')),
                      const SizedBox(height: 16),
                      FilledButton.icon(
                        onPressed: _savingProfile ? null : _saveProfile,
                        icon: _savingProfile
                            ? const SizedBox(width: 16, height: 16, child: CircularProgressIndicator(strokeWidth: 2))
                            : const Icon(Icons.save),
                        label: Text(_savingProfile ? 'Saving…' : 'Save profile'),
                      ),
                    ],
                  ),
                ),
              );
            },
          ),
          const SizedBox(height: 16),
          Card(
            child: Padding(
              padding: const EdgeInsets.all(16),
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Text('Change password', style: Theme.of(context).textTheme.titleMedium),
                  const SizedBox(height: 12),
                  TextField(
                    controller: _currentPasswordCtrl,
                    obscureText: true,
                    decoration: const InputDecoration(labelText: 'Current password'),
                  ),
                  const SizedBox(height: 12),
                  TextField(
                    controller: _newPasswordCtrl,
                    obscureText: true,
                    decoration: const InputDecoration(labelText: 'New password (min 8 characters)'),
                  ),
                  const SizedBox(height: 16),
                  OutlinedButton.icon(
                    onPressed: _changingPassword ? null : _changePassword,
                    icon: _changingPassword
                        ? const SizedBox(width: 16, height: 16, child: CircularProgressIndicator(strokeWidth: 2))
                        : const Icon(Icons.lock_reset),
                    label: Text(_changingPassword ? 'Changing…' : 'Change password'),
                  ),
                ],
              ),
            ),
          ),
          const SizedBox(height: 16),
          Card(
            child: Padding(
              padding: const EdgeInsets.all(16),
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Text('Demo Data', style: Theme.of(context).textTheme.titleMedium),
                  const SizedBox(height: 8),
                  Text(
                    'Load the Ruwa Local Board thesis pilot dataset (301 payments, fraud patterns, ERP connections, and investigation cases).',
                    style: Theme.of(context).textTheme.bodySmall,
                  ),
                  const SizedBox(height: 16),
                  Wrap(
                    spacing: 8,
                    runSpacing: 8,
                    children: [
                      FilledButton.icon(
                        onPressed: _loadingDemo ? null : () => _loadDemoData(),
                        icon: _loadingDemo
                            ? const SizedBox(width: 16, height: 16, child: CircularProgressIndicator(strokeWidth: 2))
                            : const Icon(Icons.dataset),
                        label: Text(_loadingDemo ? 'Loading…' : 'Load Demo Data'),
                      ),
                      OutlinedButton.icon(
                        onPressed: _loadingDemo ? null : _confirmReloadDemo,
                        icon: const Icon(Icons.refresh),
                        label: const Text('Reload Demo Data'),
                      ),
                    ],
                  ),
                ],
              ),
            ),
          ),
          const SizedBox(height: 16),
          Card(
            child: Padding(
              padding: const EdgeInsets.all(16),
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Text('System Data', style: Theme.of(context).textTheme.titleMedium),
                  const SizedBox(height: 8),
                  Text(
                    'Remove all operational data and start fresh. User accounts and roles are preserved.',
                    style: Theme.of(context).textTheme.bodySmall,
                  ),
                  const SizedBox(height: 16),
                  OutlinedButton.icon(
                    onPressed: (_loadingDemo || _resetting) ? null : _confirmResetData,
                    icon: _resetting
                        ? const SizedBox(width: 16, height: 16, child: CircularProgressIndicator(strokeWidth: 2))
                        : const Icon(Icons.delete_sweep),
                    label: Text(_resetting ? 'Clearing…' : 'Clear All Data'),
                  ),
                ],
              ),
            ),
          ),
          const SizedBox(height: 16),
          Card(
            child: Column(
              children: [
                SwitchListTile(
                  title: const Text('Multi-Factor Authentication'),
                  subtitle: const Text('Enable TOTP-based MFA'),
                  value: false,
                  onChanged: (_) {},
                ),
                SwitchListTile(title: const Text('Email Alerts'), value: true, onChanged: (_) {}),
                SwitchListTile(title: const Text('SMS Alerts'), value: false, onChanged: (_) {}),
              ],
            ),
          ),
          const SizedBox(height: 16),
          Card(
            child: ListTile(
              leading: const Icon(Icons.logout, color: Colors.red),
              title: const Text('Sign Out'),
              onTap: () async {
                await ref.read(authProvider.notifier).logout();
                if (context.mounted) context.go('/login');
              },
            ),
          ),
        ],
      ),
    );
  }
}
