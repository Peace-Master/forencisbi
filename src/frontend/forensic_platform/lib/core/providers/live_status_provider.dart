import 'dart:async';

import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:forensic_platform/core/providers/auth_provider.dart';
import 'package:forensic_platform/core/providers/session_guard.dart';
import 'package:forensic_platform/features/erp/data/erp_repository.dart';

final liveStatusProvider = FutureProvider<LiveStatus>((ref) async {
  ensureAuthenticatedSession(ref.watch(authProvider));
  return ref.watch(erpRepositoryProvider).getLiveStatus();
});

final liveNotificationsProvider = StreamProvider<List<LiveNotificationItem>>((ref) async* {
  final status = await ref.watch(liveStatusProvider.future);
  if (!status.realTimeNotificationsEnabled) {
    yield const [];
    return;
  }

  while (true) {
    ensureAuthenticatedSession(ref.read(authProvider));
    yield await ref.read(erpRepositoryProvider).listLiveNotifications();
    await Future.delayed(const Duration(seconds: 15));
  }
});

final importTemplatesProvider = FutureProvider<List<Map<String, dynamic>>>((ref) async {
  ensureAuthenticatedSession(ref.watch(authProvider));
  return ref.watch(erpRepositoryProvider).listImportTemplates();
});
