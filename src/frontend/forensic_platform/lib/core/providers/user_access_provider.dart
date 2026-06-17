import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:forensic_platform/core/constants/role_labels.dart';
import 'package:forensic_platform/core/providers/auth_provider.dart';

bool isUserAdmin(AuthState auth) {
  final roles = (auth.user?['roles'] as List<dynamic>?)?.cast<String>() ?? [];
  return roles.any(userAdminRoles.contains);
}

final isUserAdminProvider = Provider<bool>((ref) {
  return isUserAdmin(ref.watch(authProvider));
});
