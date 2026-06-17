import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:forensic_platform/core/constants/role_labels.dart';
import 'package:forensic_platform/core/providers/user_access_provider.dart';
import 'package:forensic_platform/features/users/data/users_repository.dart';
import 'package:go_router/go_router.dart';

class UsersScreen extends ConsumerWidget {
  const UsersScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    if (!ref.watch(isUserAdminProvider)) {
      return Scaffold(
        appBar: AppBar(title: const Text('User Management')),
        body: Center(
          child: Column(
            mainAxisSize: MainAxisSize.min,
            children: [
              Icon(Icons.lock, size: 48, color: Theme.of(context).colorScheme.error),
              const SizedBox(height: 16),
              const Text('Only administrators can manage users and roles.'),
              const SizedBox(height: 16),
              FilledButton(onPressed: () => context.go('/dashboard'), child: const Text('Back to Dashboard')),
            ],
          ),
        ),
      );
    }

    return const _UsersAdminView();
  }
}

class _UsersAdminView extends ConsumerStatefulWidget {
  const _UsersAdminView();

  @override
  ConsumerState<_UsersAdminView> createState() => _UsersAdminViewState();
}

class _UsersAdminViewState extends ConsumerState<_UsersAdminView> {
  ManagedUser? _selected;
  bool _saving = false;

  Future<void> _showCreateDialog() async {
    final rolesAsync = ref.read(roleOptionsProvider);
    final roles = rolesAsync.maybeWhen(data: (r) => r, orElse: () => <RoleOption>[]);
    if (roles.isEmpty) {
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(const SnackBar(content: Text('Could not load roles.')));
      return;
    }

    final emailCtrl = TextEditingController();
    final passwordCtrl = TextEditingController();
    final firstCtrl = TextEditingController();
    final lastCtrl = TextEditingController();
    final phoneCtrl = TextEditingController();
    final selectedRoles = <String>{'ReadOnlyUser'};

    final created = await showDialog<bool>(
      context: context,
      builder: (ctx) => StatefulBuilder(
        builder: (ctx, setDialogState) => AlertDialog(
          title: const Text('Create user'),
          content: SizedBox(
            width: 420,
            child: SingleChildScrollView(
              child: Column(
                mainAxisSize: MainAxisSize.min,
                children: [
                  TextField(controller: emailCtrl, decoration: const InputDecoration(labelText: 'Email')),
                  TextField(controller: passwordCtrl, obscureText: true, decoration: const InputDecoration(labelText: 'Password')),
                  TextField(controller: firstCtrl, decoration: const InputDecoration(labelText: 'First name')),
                  TextField(controller: lastCtrl, decoration: const InputDecoration(labelText: 'Last name')),
                  TextField(controller: phoneCtrl, decoration: const InputDecoration(labelText: 'Phone (optional)')),
                  const SizedBox(height: 12),
                  Align(
                    alignment: Alignment.centerLeft,
                    child: Text('Roles', style: Theme.of(ctx).textTheme.titleSmall),
                  ),
                  ...roles.map((role) => CheckboxListTile(
                        dense: true,
                        title: Text(role.displayName),
                        subtitle: Text(role.description, maxLines: 1, overflow: TextOverflow.ellipsis),
                        value: selectedRoles.contains(role.name),
                        onChanged: (v) => setDialogState(() {
                          if (v == true) {
                            selectedRoles.add(role.name);
                          } else if (selectedRoles.length > 1) {
                            selectedRoles.remove(role.name);
                          }
                        }),
                      )),
                ],
              ),
            ),
          ),
          actions: [
            TextButton(onPressed: () => Navigator.pop(ctx, false), child: const Text('Cancel')),
            FilledButton(
              onPressed: () async {
                if (emailCtrl.text.trim().isEmpty ||
                    passwordCtrl.text.length < 8 ||
                    firstCtrl.text.trim().isEmpty ||
                    lastCtrl.text.trim().isEmpty ||
                    selectedRoles.isEmpty) {
                  ScaffoldMessenger.of(ctx).showSnackBar(
                    const SnackBar(content: Text('Fill all required fields. Password must be 8+ characters.')),
                  );
                  return;
                }
                Navigator.pop(ctx, true);
              },
              child: const Text('Create'),
            ),
          ],
        ),
      ),
    );

    if (created != true || !mounted) return;

    setState(() => _saving = true);
    try {
      final user = await ref.read(usersRepositoryProvider).createUser(
            email: emailCtrl.text.trim(),
            password: passwordCtrl.text,
            firstName: firstCtrl.text.trim(),
            lastName: lastCtrl.text.trim(),
            phoneNumber: phoneCtrl.text.trim().isEmpty ? null : phoneCtrl.text.trim(),
            roles: selectedRoles.toList(),
          );
      ref.invalidate(managedUsersProvider);
      setState(() => _selected = user);
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text('User ${user.email} created.')));
    } catch (e) {
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text('Failed to create user: $e')));
    } finally {
      if (mounted) setState(() => _saving = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    final usersAsync = ref.watch(managedUsersProvider);
    final rolesAsync = ref.watch(roleOptionsProvider);

    return Scaffold(
      appBar: AppBar(
        title: const Text('User Management'),
        actions: [
          IconButton(
            icon: const Icon(Icons.refresh),
            onPressed: () {
              ref.invalidate(managedUsersProvider);
              ref.invalidate(roleOptionsProvider);
            },
          ),
          IconButton(
            icon: const Icon(Icons.person_add),
            onPressed: _saving ? null : _showCreateDialog,
          ),
        ],
      ),
      body: usersAsync.when(
        loading: () => const Center(child: CircularProgressIndicator()),
        error: (e, _) => Center(child: Text('Failed to load users: $e')),
        data: (users) {
          if (users.isEmpty) {
            return const Center(child: Text('No users found.'));
          }

          _selected ??= users.first;
          final selected = users.firstWhere((u) => u.id == _selected!.id, orElse: () => users.first);

          return Row(
            children: [
              Expanded(
                flex: 2,
                child: ListView.builder(
                  padding: const EdgeInsets.all(16),
                  itemCount: users.length,
                  itemBuilder: (_, i) {
                    final user = users[i];
                    final isSelected = user.id == selected.id;
                    return Card(
                      color: isSelected ? Theme.of(context).colorScheme.primaryContainer.withValues(alpha: 0.35) : null,
                      child: ListTile(
                        selected: isSelected,
                        leading: CircleAvatar(
                          child: Text(user.firstName.isNotEmpty ? user.firstName[0].toUpperCase() : '?'),
                        ),
                        title: Text(user.fullName),
                        subtitle: Text(user.email),
                        trailing: user.isActive
                            ? null
                            : Chip(label: Text('Inactive', style: TextStyle(color: Theme.of(context).colorScheme.error))),
                        onTap: () => setState(() => _selected = user),
                      ),
                    );
                  },
                ),
              ),
              Expanded(
                flex: 3,
                child: rolesAsync.when(
                  loading: () => const Center(child: CircularProgressIndicator()),
                  error: (e, _) => Center(child: Text('Failed to load roles: $e')),
                  data: (roles) => _UserDetailPanel(
                    user: selected,
                    roles: roles,
                    saving: _saving,
                    onSave: (email, first, last, phone, active, roleNames) async {
                      setState(() => _saving = true);
                      try {
                        var updated = await ref.read(usersRepositoryProvider).updateUser(
                              id: selected.id,
                              email: email,
                              firstName: first,
                              lastName: last,
                              phoneNumber: phone,
                              isActive: active,
                            );
                        updated = await ref.read(usersRepositoryProvider).assignRoles(
                              id: selected.id,
                              roles: roleNames,
                            );
                        ref.invalidate(managedUsersProvider);
                        setState(() => _selected = updated);
                        if (!mounted) return;
                        ScaffoldMessenger.of(context).showSnackBar(const SnackBar(content: Text('User saved.')));
                      } catch (e) {
                        if (!mounted) return;
                        ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text('Save failed: $e')));
                      } finally {
                        if (mounted) setState(() => _saving = false);
                      }
                    },
                    onDeactivate: () async {
                      final confirmed = await showDialog<bool>(
                        context: context,
                        builder: (_) => AlertDialog(
                          title: const Text('Deactivate user?'),
                          content: Text('${selected.fullName} will no longer be able to sign in.'),
                          actions: [
                            TextButton(onPressed: () => Navigator.pop(context, false), child: const Text('Cancel')),
                            FilledButton(onPressed: () => Navigator.pop(context, true), child: const Text('Deactivate')),
                          ],
                        ),
                      );
                      if (confirmed != true) return;

                      setState(() => _saving = true);
                      try {
                        await ref.read(usersRepositoryProvider).deactivateUser(selected.id);
                        ref.invalidate(managedUsersProvider);
                        if (!mounted) return;
                        ScaffoldMessenger.of(context).showSnackBar(const SnackBar(content: Text('User deactivated.')));
                      } catch (e) {
                        if (!mounted) return;
                        ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text('Deactivate failed: $e')));
                      } finally {
                        if (mounted) setState(() => _saving = false);
                      }
                    },
                  ),
                ),
              ),
            ],
          );
        },
      ),
    );
  }
}

class _UserDetailPanel extends StatefulWidget {
  const _UserDetailPanel({
    required this.user,
    required this.roles,
    required this.saving,
    required this.onSave,
    required this.onDeactivate,
  });

  final ManagedUser user;
  final List<RoleOption> roles;
  final bool saving;
  final Future<void> Function(
    String email,
    String first,
    String last,
    String? phone,
    bool active,
    List<String> roles,
  ) onSave;
  final Future<void> Function() onDeactivate;

  @override
  State<_UserDetailPanel> createState() => _UserDetailPanelState();
}

class _UserDetailPanelState extends State<_UserDetailPanel> {
  late TextEditingController _emailCtrl;
  late TextEditingController _firstCtrl;
  late TextEditingController _lastCtrl;
  late TextEditingController _phoneCtrl;
  late bool _active;
  late Set<String> _selectedRoles;

  @override
  void initState() {
    super.initState();
    _syncFromUser(widget.user);
  }

  @override
  void didUpdateWidget(covariant _UserDetailPanel oldWidget) {
    super.didUpdateWidget(oldWidget);
    if (oldWidget.user.id != widget.user.id) {
      _syncFromUser(widget.user);
    }
  }

  void _syncFromUser(ManagedUser user) {
    _emailCtrl = TextEditingController(text: user.email);
    _firstCtrl = TextEditingController(text: user.firstName);
    _lastCtrl = TextEditingController(text: user.lastName);
    _phoneCtrl = TextEditingController(text: user.phoneNumber ?? '');
    _active = user.isActive;
    _selectedRoles = user.roles.toSet();
  }

  @override
  void dispose() {
    _emailCtrl.dispose();
    _firstCtrl.dispose();
    _lastCtrl.dispose();
    _phoneCtrl.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    return Card(
      margin: const EdgeInsets.all(16),
      child: Padding(
        padding: const EdgeInsets.all(20),
        child: SingleChildScrollView(
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Text('Edit user', style: Theme.of(context).textTheme.titleLarge),
              const SizedBox(height: 16),
              TextField(
                controller: _emailCtrl,
                keyboardType: TextInputType.emailAddress,
                decoration: const InputDecoration(labelText: 'Email'),
              ),
              const SizedBox(height: 12),
              TextField(controller: _firstCtrl, decoration: const InputDecoration(labelText: 'First name')),
              const SizedBox(height: 12),
              TextField(controller: _lastCtrl, decoration: const InputDecoration(labelText: 'Last name')),
              const SizedBox(height: 12),
              TextField(controller: _phoneCtrl, decoration: const InputDecoration(labelText: 'Phone')),
              const SizedBox(height: 12),
              SwitchListTile(
                contentPadding: EdgeInsets.zero,
                title: const Text('Active account'),
                value: _active,
                onChanged: (v) => setState(() => _active = v),
              ),
              const SizedBox(height: 16),
              Text('Roles & access', style: Theme.of(context).textTheme.titleMedium),
              const SizedBox(height: 8),
              ...widget.roles.map((role) => CheckboxListTile(
                    dense: true,
                    title: Text(role.displayName),
                    subtitle: Text(role.description, maxLines: 2, overflow: TextOverflow.ellipsis),
                    value: _selectedRoles.contains(role.name),
                    onChanged: (v) => setState(() {
                      if (v == true) {
                        _selectedRoles.add(role.name);
                      } else if (_selectedRoles.length > 1) {
                        _selectedRoles.remove(role.name);
                      }
                    }),
                  )),
              const SizedBox(height: 16),
              Wrap(
                spacing: 8,
                runSpacing: 8,
                children: [
                  FilledButton.icon(
                    onPressed: widget.saving
                        ? null
                        : () => widget.onSave(
                              _emailCtrl.text.trim(),
                              _firstCtrl.text.trim(),
                              _lastCtrl.text.trim(),
                              _phoneCtrl.text.trim().isEmpty ? null : _phoneCtrl.text.trim(),
                              _active,
                              _selectedRoles.toList(),
                            ),
                    icon: widget.saving
                        ? const SizedBox(width: 16, height: 16, child: CircularProgressIndicator(strokeWidth: 2))
                        : const Icon(Icons.save),
                    label: const Text('Save changes'),
                  ),
                  if (widget.user.isActive)
                    OutlinedButton.icon(
                      onPressed: widget.saving ? null : widget.onDeactivate,
                      icon: const Icon(Icons.person_off),
                      label: const Text('Deactivate'),
                    ),
                ],
              ),
              const SizedBox(height: 24),
              Text('Assigned roles', style: Theme.of(context).textTheme.titleSmall),
              const SizedBox(height: 8),
              Wrap(
                spacing: 6,
                runSpacing: 6,
                children: widget.user.roles
                    .map((r) => Chip(label: Text(displayRoleName(r))))
                    .toList(),
              ),
            ],
          ),
        ),
      ),
    );
  }
}
