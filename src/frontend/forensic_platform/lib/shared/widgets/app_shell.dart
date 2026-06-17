import 'package:flutter/material.dart';
import 'package:go_router/go_router.dart';
import 'package:forensic_platform/core/constants/app_assets.dart';
import 'package:forensic_platform/core/providers/auth_provider.dart';
import 'package:forensic_platform/core/providers/user_access_provider.dart';
import 'package:forensic_platform/shared/widgets/app_logo.dart';
import 'package:forensic_platform/shared/widgets/live_status_banner.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
class AppShell extends ConsumerWidget {
  const AppShell({super.key, required this.child});
  final Widget child;

  static const _allNavItems = [
    (Icons.dashboard, 'Dashboard', '/dashboard'),
    (Icons.analytics, 'Analytics', '/analytics'),
    (Icons.receipt_long, 'Transactions', '/transactions'),
    (Icons.shield, 'POS Fraud', '/pos-fraud'),
    (Icons.folder_open, 'Investigations', '/investigations'),
    (Icons.history, 'Audit Trail', '/audit-trail'),
    (Icons.description, 'Reports', '/reports'),
    (Icons.people, 'Users', '/users'),
    (Icons.sync, 'ERP', '/erp'),
    (Icons.settings, 'Settings', '/settings'),
  ];

  List<(IconData, String, String)> _navItems(bool isAdmin) {
    if (isAdmin) return _allNavItems;
    return _allNavItems.where((item) => item.$3 != '/users').toList();
  }

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final location = GoRouterState.of(context).matchedLocation;
    final isWide = MediaQuery.sizeOf(context).width >= 900;
    final navItems = _navItems(ref.watch(isUserAdminProvider));

    if (isWide) {
      return Scaffold(
        body: Row(
          children: [
            NavigationRail(
              extended: MediaQuery.sizeOf(context).width >= 1200,
              selectedIndex: _selectedIndex(location, navItems),
              onDestinationSelected: (i) => context.go(navItems[i].$3),
              labelType: NavigationRailLabelType.none,
              leading: Padding(
                padding: const EdgeInsets.symmetric(vertical: 16),
                child: Column(
                  children: [
                    const AppLogo(height: 56),
                    if (MediaQuery.sizeOf(context).width >= 1200) ...[
                      const SizedBox(height: 8),
                      Text(
                        AppBranding.appName,
                        style: Theme.of(context).textTheme.labelSmall,
                        textAlign: TextAlign.center,
                      ),
                    ],
                  ],
                ),
              ),
              destinations: navItems.map((n) => NavigationRailDestination(                icon: Icon(n.$1), label: Text(n.$2),
              )).toList(),
              trailing: Expanded(
                child: Align(
                  alignment: Alignment.bottomCenter,
                  child: IconButton(
                    icon: const Icon(Icons.logout),
                    onPressed: () async {
                      await ref.read(authProvider.notifier).logout();
                      if (context.mounted) context.go('/login');
                    },
                  ),
                ),
              ),
            ),
            const VerticalDivider(width: 1),
            Expanded(
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.stretch,
                children: [
                  const LiveStatusBanner(),
                  Expanded(child: child),
                ],
              ),
            ),
          ],
        ),
      );
    }

    return Scaffold(
      appBar: AppBar(
        title: Row(
          mainAxisSize: MainAxisSize.min,
          children: [
            const AppLogo(height: 36),
            const SizedBox(width: 12),
            Text(AppBranding.appName, style: Theme.of(context).textTheme.titleMedium),
          ],
        ),
        centerTitle: false,
      ),
      body: Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          const LiveStatusBanner(),
          Expanded(child: child),
        ],
      ),      bottomNavigationBar: NavigationBar(
        selectedIndex: _selectedIndex(location, navItems),
        onDestinationSelected: (i) => context.go(navItems[i].$3),
        destinations: navItems.map((n) => NavigationDestination(icon: Icon(n.$1), label: n.$2)).toList(),
      ),
    );
  }

  int _selectedIndex(String location, List<(IconData, String, String)> navItems) {
    for (var i = 0; i < navItems.length; i++) {
      if (location.startsWith(navItems[i].$3)) return i;
    }
    return 0;
  }
}
