import 'package:forensic_platform/core/providers/auth_provider.dart';

class SessionNotReadyException implements Exception {
  @override
  String toString() => 'Loading session...';
}

class SessionExpiredException implements Exception {
  @override
  String toString() => 'Session expired. Please sign in again.';
}

void ensureAuthenticatedSession(AuthState auth) {
  if (!auth.isInitialized) throw SessionNotReadyException();
  if (!auth.isAuthenticated || auth.accessToken == null || auth.accessToken!.isEmpty) {
    throw SessionExpiredException();
  }
}

String friendlyApiError(Object error) {
  final message = error.toString();
  if (message.contains('401') || error is SessionExpiredException) {
    return 'Your session expired. Sign in again, then tap Retry.';
  }
  if (message.contains('Loading session') || error is SessionNotReadyException) {
    return 'Loading your session. Tap Retry in a moment.';
  }
  if (message.contains('Connection refused') || message.contains('Failed host lookup')) {
    return 'Cannot reach the API. Confirm it is running on http://localhost:5280.';
  }
  return 'Request failed. Check your connection and tap Retry.';
}
