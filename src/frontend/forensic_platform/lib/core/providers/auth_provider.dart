import 'package:dio/dio.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:shared_preferences/shared_preferences.dart';

const apiBaseUrl = String.fromEnvironment('API_BASE_URL', defaultValue: 'http://localhost:5280');

class AuthState {
  final bool isInitialized;
  final bool isAuthenticated;
  final String? accessToken;
  final String? refreshToken;
  final Map<String, dynamic>? user;

  const AuthState({
    this.isInitialized = false,
    this.isAuthenticated = false,
    this.accessToken,
    this.refreshToken,
    this.user,
  });

  AuthState copyWith({
    bool? isInitialized,
    bool? isAuthenticated,
    String? accessToken,
    String? refreshToken,
    Map<String, dynamic>? user,
  }) =>
      AuthState(
        isInitialized: isInitialized ?? this.isInitialized,
        isAuthenticated: isAuthenticated ?? this.isAuthenticated,
        accessToken: accessToken ?? this.accessToken,
        refreshToken: refreshToken ?? this.refreshToken,
        user: user ?? this.user,
      );
}

class AuthNotifier extends StateNotifier<AuthState> {
  AuthNotifier() : super(const AuthState()) {
    _loadStoredAuth();
  }

  static Dio _plainDio() => Dio(BaseOptions(baseUrl: apiBaseUrl, connectTimeout: const Duration(seconds: 30)));

  Future<void> _loadStoredAuth() async {
    try {
      final prefs = await SharedPreferences.getInstance();
      final token = prefs.getString('access_token');
      final refresh = prefs.getString('refresh_token');

      if (refresh != null && refresh.isNotEmpty) {
        state = AuthState(
          isAuthenticated: true,
          accessToken: token,
          refreshToken: refresh,
        );
        if (!await refreshAccessToken()) {
          await logout();
        }
      } else if (token != null) {
        state = AuthState(isAuthenticated: true, accessToken: token);
      }

      state = state.copyWith(isInitialized: true);
    } catch (_) {
      state = const AuthState(isInitialized: true);
    }
  }

  Future<void> _persistSession(Map<String, dynamic> data) async {
    final prefs = await SharedPreferences.getInstance();
    await prefs.setString('access_token', data['accessToken'] as String);
    await prefs.setString('refresh_token', data['refreshToken'] as String);
    state = AuthState(
      isInitialized: true,
      isAuthenticated: true,
      accessToken: data['accessToken'] as String,
      refreshToken: data['refreshToken'] as String,
      user: data['user'] as Map<String, dynamic>?,
    );
  }

  Future<bool> login(String email, String password) async {
    try {
      final response = await _plainDio().post('/api/v1/auth/login', data: {'email': email, 'password': password});
      final data = response.data['data'];
      if (data == null) return false;
      await _persistSession(data as Map<String, dynamic>);
      return true;
    } catch (_) {
      return false;
    }
  }

  Future<bool> refreshAccessToken() async {
    final refreshToken = state.refreshToken;
    if (refreshToken == null || refreshToken.isEmpty) return false;

    try {
      final response = await _plainDio().post(
        '/api/v1/auth/refresh',
        data: {'refreshToken': refreshToken},
      );
      final data = response.data['data'];
      if (data == null) return false;
      await _persistSession(data as Map<String, dynamic>);
      return true;
    } catch (_) {
      return false;
    }
  }

  Future<void> logout() async {
    final prefs = await SharedPreferences.getInstance();
    await prefs.remove('access_token');
    await prefs.remove('refresh_token');
    state = const AuthState(isInitialized: true);
  }

  void updateUserProfile(Map<String, dynamic> profile) {
    if (state.user == null) return;
    state = state.copyWith(
      user: {
        ...state.user!,
        'firstName': profile['firstName'],
        'lastName': profile['lastName'],
        'email': profile['email'],
        'roles': profile['roles'],
      },
    );
  }
}

final authProvider = StateNotifierProvider<AuthNotifier, AuthState>((ref) => AuthNotifier());

final dioProvider = Provider<Dio>((ref) {
  final dio = Dio(BaseOptions(baseUrl: apiBaseUrl, connectTimeout: const Duration(seconds: 30)));

  dio.interceptors.add(InterceptorsWrapper(
    onRequest: (options, handler) {
      final token = ref.read(authProvider).accessToken;
      if (token != null && token.isNotEmpty) {
        options.headers['Authorization'] = 'Bearer $token';
      }
      handler.next(options);
    },
    onError: (error, handler) async {
      final statusCode = error.response?.statusCode;
      final alreadyRetried = error.requestOptions.extra['authRetried'] == true;

      if (statusCode == 401 && !alreadyRetried) {
        final refreshed = await ref.read(authProvider.notifier).refreshAccessToken();
        if (refreshed) {
          final request = error.requestOptions;
          request.extra['authRetried'] = true;
          request.headers['Authorization'] = 'Bearer ${ref.read(authProvider).accessToken}';
          try {
            final response = await dio.fetch(request);
            return handler.resolve(response);
          } catch (_) {
            // Fall through to logout below if retry still fails.
          }
        }
        await ref.read(authProvider.notifier).logout();
      }

      handler.next(error);
    },
  ));

  return dio;
});
