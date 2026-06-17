import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:forensic_platform/core/providers/auth_provider.dart';
import 'package:forensic_platform/core/providers/user_access_provider.dart';
import 'package:forensic_platform/features/auth/presentation/login_screen.dart';
import 'package:forensic_platform/features/dashboard/presentation/dashboard_screen.dart';
import 'package:forensic_platform/features/analytics/presentation/analytics_screen.dart';
import 'package:forensic_platform/features/investigations/presentation/investigations_screen.dart';
import 'package:forensic_platform/features/reports/presentation/reports_screen.dart';
import 'package:forensic_platform/features/users/presentation/users_screen.dart';
import 'package:forensic_platform/features/erp/presentation/erp_connections_screen.dart';
import 'package:forensic_platform/features/transactions/presentation/transactions_screen.dart';
import 'package:forensic_platform/features/audit_trail/presentation/audit_trail_screen.dart';
import 'package:forensic_platform/features/pos_fraud/presentation/pos_fraud_dashboard_screen.dart';
import 'package:forensic_platform/features/settings/presentation/settings_screen.dart';
import 'package:forensic_platform/shared/widgets/app_shell.dart';

final appRouterProvider = Provider<GoRouter>((ref) {
  final authState = ref.watch(authProvider);

  return GoRouter(
    initialLocation: '/login',
    redirect: (context, state) {
      if (!authState.isInitialized) return null;

      final isLoggedIn = authState.isAuthenticated && authState.accessToken != null;
      final isLogin = state.matchedLocation == '/login';
      if (!isLoggedIn && !isLogin) return '/login';
      if (isLoggedIn && isLogin) return '/dashboard';
      if (isLoggedIn && state.matchedLocation == '/users' && !isUserAdmin(authState)) {
        return '/dashboard';
      }
      return null;
    },
    routes: [
      GoRoute(path: '/login', builder: (_, _) => const LoginScreen()),
      ShellRoute(
        builder: (context, state, child) => AppShell(child: child),
        routes: [
          GoRoute(path: '/dashboard', builder: (_, _) => const DashboardScreen()),
          GoRoute(path: '/analytics', builder: (_, _) => const AnalyticsScreen()),
          GoRoute(path: '/investigations', builder: (_, _) => const InvestigationsScreen()),
          GoRoute(path: '/transactions', builder: (_, _) => const TransactionsScreen()),
          GoRoute(path: '/pos-fraud', builder: (_, _) => const PosFraudDashboardScreen()),
          GoRoute(path: '/audit-trail', builder: (_, _) => const AuditTrailScreen()),
          GoRoute(path: '/reports', builder: (_, _) => const ReportsScreen()),
          GoRoute(path: '/users', builder: (_, _) => const UsersScreen()),
          GoRoute(path: '/erp', builder: (_, _) => const ErpConnectionsScreen()),
          GoRoute(path: '/settings', builder: (_, _) => const SettingsScreen()),
        ],
      ),
    ],
  );
});
