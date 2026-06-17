import 'package:dio/dio.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:forensic_platform/core/providers/auth_provider.dart';
import 'package:forensic_platform/core/providers/session_guard.dart';

class ManagedUser {
  ManagedUser({
    required this.id,
    required this.email,
    required this.firstName,
    required this.lastName,
    this.phoneNumber,
    required this.isActive,
    required this.roles,
    this.lastLoginAt,
  });

  final String id;
  final String email;
  final String firstName;
  final String lastName;
  final String? phoneNumber;
  final bool isActive;
  final List<String> roles;
  final DateTime? lastLoginAt;

  String get fullName => '$firstName $lastName'.trim();

  factory ManagedUser.fromJson(Map<String, dynamic> json) {
    return ManagedUser(
      id: json['id']?.toString() ?? '',
      email: json['email'] as String? ?? '',
      firstName: json['firstName'] as String? ?? '',
      lastName: json['lastName'] as String? ?? '',
      phoneNumber: json['phoneNumber'] as String?,
      isActive: json['isActive'] as bool? ?? true,
      roles: (json['roles'] as List<dynamic>? ?? []).cast<String>(),
      lastLoginAt: DateTime.tryParse(json['lastLoginAt']?.toString() ?? ''),
    );
  }
}

class RoleOption {
  RoleOption({required this.name, required this.displayName, required this.description});

  final String name;
  final String displayName;
  final String description;

  factory RoleOption.fromJson(Map<String, dynamic> json) {
    return RoleOption(
      name: json['name'] as String? ?? '',
      displayName: json['displayName'] as String? ?? '',
      description: json['description'] as String? ?? '',
    );
  }
}

class UserProfile {
  UserProfile({
    required this.id,
    required this.email,
    required this.firstName,
    required this.lastName,
    this.phoneNumber,
    required this.roles,
  });

  final String id;
  final String email;
  final String firstName;
  final String lastName;
  final String? phoneNumber;
  final List<String> roles;

  factory UserProfile.fromJson(Map<String, dynamic> json) {
    return UserProfile(
      id: json['id']?.toString() ?? '',
      email: json['email'] as String? ?? '',
      firstName: json['firstName'] as String? ?? '',
      lastName: json['lastName'] as String? ?? '',
      phoneNumber: json['phoneNumber'] as String?,
      roles: (json['roles'] as List<dynamic>? ?? []).cast<String>(),
    );
  }
}

class UsersRepository {
  UsersRepository(this._dio);

  final Dio _dio;

  Future<List<ManagedUser>> listUsers() async {
    final res = await _dio.get('/api/v1/users');
    final data = res.data['data'] as List<dynamic>;
    return data.map((e) => ManagedUser.fromJson(e as Map<String, dynamic>)).toList();
  }

  Future<List<RoleOption>> listRoles() async {
    final res = await _dio.get('/api/v1/users/roles');
    final data = res.data['data'] as List<dynamic>;
    return data.map((e) => RoleOption.fromJson(e as Map<String, dynamic>)).toList();
  }

  Future<ManagedUser> createUser({
    required String email,
    required String password,
    required String firstName,
    required String lastName,
    String? phoneNumber,
    required List<String> roles,
  }) async {
    final res = await _dio.post('/api/v1/users', data: {
      'email': email,
      'password': password,
      'firstName': firstName,
      'lastName': lastName,
      'phoneNumber': phoneNumber,
      'roles': roles,
    });
    return ManagedUser.fromJson(res.data['data'] as Map<String, dynamic>);
  }

  Future<ManagedUser> updateUser({
    required String id,
    required String email,
    required String firstName,
    required String lastName,
    String? phoneNumber,
    required bool isActive,
  }) async {
    final res = await _dio.put('/api/v1/users/$id', data: {
      'email': email.trim(),
      'firstName': firstName,
      'lastName': lastName,
      'phoneNumber': phoneNumber,
      'isActive': isActive,
    });
    return ManagedUser.fromJson(res.data['data'] as Map<String, dynamic>);
  }

  Future<ManagedUser> assignRoles({required String id, required List<String> roles}) async {
    final res = await _dio.put('/api/v1/users/$id/roles', data: {'roles': roles});
    return ManagedUser.fromJson(res.data['data'] as Map<String, dynamic>);
  }

  Future<void> deactivateUser(String id) async {
    await _dio.post('/api/v1/users/$id/deactivate');
  }

  Future<UserProfile> getProfile() async {
    final res = await _dio.get('/api/v1/profile');
    return UserProfile.fromJson(res.data['data'] as Map<String, dynamic>);
  }

  Future<UserProfile> updateProfile({
    required String email,
    required String firstName,
    required String lastName,
    String? phoneNumber,
  }) async {
    final res = await _dio.put('/api/v1/profile', data: {
      'email': email.trim(),
      'firstName': firstName,
      'lastName': lastName,
      'phoneNumber': phoneNumber,
    });
    return UserProfile.fromJson(res.data['data'] as Map<String, dynamic>);
  }

  Future<void> changePassword({
    required String currentPassword,
    required String newPassword,
  }) async {
    await _dio.post('/api/v1/profile/change-password', data: {
      'currentPassword': currentPassword,
      'newPassword': newPassword,
    });
  }
}

final usersRepositoryProvider = Provider<UsersRepository>((ref) {
  return UsersRepository(ref.watch(dioProvider));
});

final managedUsersProvider = FutureProvider<List<ManagedUser>>((ref) async {
  ensureAuthenticatedSession(ref.watch(authProvider));
  return ref.watch(usersRepositoryProvider).listUsers();
});

final roleOptionsProvider = FutureProvider<List<RoleOption>>((ref) async {
  ensureAuthenticatedSession(ref.watch(authProvider));
  return ref.watch(usersRepositoryProvider).listRoles();
});

final userProfileProvider = FutureProvider<UserProfile>((ref) async {
  ensureAuthenticatedSession(ref.watch(authProvider));
  return ref.watch(usersRepositoryProvider).getProfile();
});
