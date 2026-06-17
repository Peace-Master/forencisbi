import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:forensic_platform/core/providers/auth_provider.dart';

const _erpManagerRoles = {
  'SuperAdministrator',
  'MunicipalityAdministrator',
  'MinistryAdministrator',
};

bool isErpManager(AuthState auth) {
  final roles = (auth.user?['roles'] as List<dynamic>?)?.cast<String>() ?? [];
  return roles.any(_erpManagerRoles.contains);
}

final isErpManagerProvider = Provider<bool>((ref) {
  return isErpManager(ref.watch(authProvider));
});
