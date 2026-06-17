import 'package:dio/dio.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:forensic_platform/core/providers/auth_provider.dart';
import 'package:forensic_platform/core/providers/session_guard.dart';

class LiveNotificationItem {
  LiveNotificationItem({
    required this.type,
    required this.title,
    required this.message,
    required this.severity,
    required this.timestamp,
  });

  final String type;
  final String title;
  final String message;
  final String severity;
  final DateTime timestamp;

  factory LiveNotificationItem.fromJson(Map<String, dynamic> json) {
    return LiveNotificationItem(
      type: json['type'] as String? ?? 'Info',
      title: json['title'] as String? ?? '',
      message: json['message'] as String? ?? '',
      severity: json['severity'] as String? ?? 'Info',
      timestamp: DateTime.tryParse(json['timestamp']?.toString() ?? '') ?? DateTime.now(),
    );
  }
}

class LiveStatus {
  LiveStatus({
    required this.hasLiveConnections,
    required this.hasConfiguredLiveConnections,
    required this.realTimeNotificationsEnabled,
    required this.dataSourceModes,
    required this.connections,
    this.databaseMode = 'Offline',
    this.isCloudConnected = false,
    this.isRemoteConfigured = false,
    this.activeStore = 'SQLite',
    this.databaseConnectionError,
  });

  final bool hasLiveConnections;
  final bool hasConfiguredLiveConnections;
  final bool realTimeNotificationsEnabled;
  final List<Map<String, dynamic>> dataSourceModes;
  final List<Map<String, dynamic>> connections;
  final String databaseMode;
  final bool isCloudConnected;
  final bool isRemoteConfigured;
  final String activeStore;
  final String? databaseConnectionError;

  factory LiveStatus.fromJson(Map<String, dynamic> json) {
    return LiveStatus(
      hasLiveConnections: json['hasLiveConnections'] as bool? ?? false,
      hasConfiguredLiveConnections: json['hasConfiguredLiveConnections'] as bool? ?? false,
      realTimeNotificationsEnabled: json['realTimeNotificationsEnabled'] as bool? ?? false,
      dataSourceModes: (json['dataSourceModes'] as List<dynamic>? ?? [])
          .map((e) => Map<String, dynamic>.from(e as Map))
          .toList(),
      connections: (json['connections'] as List<dynamic>? ?? [])
          .map((e) => Map<String, dynamic>.from(e as Map))
          .toList(),
      databaseMode: json['databaseMode'] as String? ?? 'Offline',
      isCloudConnected: json['isCloudConnected'] as bool? ?? false,
      isRemoteConfigured: json['isRemoteConfigured'] as bool? ?? false,
      activeStore: json['activeStore'] as String? ?? 'SQLite',
      databaseConnectionError: json['databaseConnectionError'] as String?,
    );
  }
}

class ErpConnectorDefinition {
  ErpConnectorDefinition({
    required this.connectorType,
    required this.name,
    required this.description,
    required this.defaultMethod,
    this.isSharedDataFolder = false,
  });

  final String connectorType;
  final String name;
  final String description;
  final String defaultMethod;
  final bool isSharedDataFolder;

  factory ErpConnectorDefinition.fromJson(Map<String, dynamic> json) {
    return ErpConnectorDefinition(
      connectorType: json['connectorType'] as String,
      name: json['name'] as String,
      description: json['description'] as String,
      defaultMethod: json['defaultMethod'] as String,
      isSharedDataFolder: json['isSharedDataFolder'] as bool? ?? false,
    );
  }

  bool get usesDatabase => defaultMethod == 'DirectDatabase';
  bool get usesRestApi => defaultMethod == 'RestApi';
  bool get usesFileImport => defaultMethod == 'FileImport';
}

class ErpRepository {
  ErpRepository(this._dio);

  final Dio _dio;

  Future<List<ErpConnectorDefinition>> listConnectors() async {
    final res = await _dio.get('/api/v1/erpconnections/connectors');
    final data = res.data['data'] as List<dynamic>;
    return data.map((e) => ErpConnectorDefinition.fromJson(e as Map<String, dynamic>)).toList();
  }

  Future<List<dynamic>> listConnections() async {
    final res = await _dio.get('/api/v1/erpconnections');
    return res.data['data'] as List<dynamic>;
  }

  Future<Map<String, dynamic>> createConnection(Map<String, dynamic> payload) async {
    final res = await _dio.post('/api/v1/erpconnections', data: payload);
    return res.data['data'] as Map<String, dynamic>;
  }

  Future<Map<String, dynamic>> syncConnection(String id) async {
    final res = await _dio.post('/api/v1/erpconnections/$id/sync');
    return res.data['data'] as Map<String, dynamic>;
  }

  Future<void> deleteConnection(String id) async {
    await _dio.delete('/api/v1/erpconnections/$id');
  }

  Future<Map<String, dynamic>> getSharedFolder() async {
    final res = await _dio.get('/api/v1/erpconnections/shared-folder');
    return res.data['data'] as Map<String, dynamic>;
  }

  Future<Map<String, dynamic>> createSharedFolderConnection({
    required String name,
    required String folderPath,
    String schedule = 'Hourly',
  }) async {
    final res = await _dio.post('/api/v1/erpconnections', data: {
      'name': name,
      'connectorType': 'Custom',
      'schedule': schedule,
      'folderPath': folderPath,
      'filePattern': '*.csv',
      'fileFormat': 'CSV',
      'watchFolder': true,
      'isSharedDataFolder': true,
    });
    return res.data['data'] as Map<String, dynamic>;
  }

  Future<LiveStatus> getLiveStatus() async {
    final res = await _dio.get('/api/v1/erpconnections/live-status');
    return LiveStatus.fromJson(res.data['data'] as Map<String, dynamic>);
  }

  Future<List<LiveNotificationItem>> listLiveNotifications() async {
    final res = await _dio.get('/api/v1/live/notifications');
    final data = res.data['data'] as List<dynamic>? ?? [];
    return data
        .map((e) => LiveNotificationItem.fromJson(e as Map<String, dynamic>))
        .toList();
  }

  Future<List<Map<String, dynamic>>> listImportTemplates() async {
    final res = await _dio.get('/api/v1/data/templates');
    final data = res.data['data'] as Map<String, dynamic>;
    return (data['items'] as List<dynamic>)
        .map((e) => Map<String, dynamic>.from(e as Map))
        .toList();
  }

  String templateDownloadUrl(String fileName) => '$apiBaseUrl/api/v1/data/templates/$fileName';

  String templatesZipUrl() => '$apiBaseUrl/api/v1/data/templates/download-zip';

  Future<List<int>> downloadTemplateBytes(String fileName) async {
    final res = await _dio.get<List<int>>(
      '/api/v1/data/templates/$fileName',
      options: Options(responseType: ResponseType.bytes),
    );
    return res.data ?? [];
  }

  Future<List<int>> downloadTemplatesZipBytes() async {
    final res = await _dio.get<List<int>>(
      '/api/v1/data/templates/download-zip',
      options: Options(responseType: ResponseType.bytes),
    );
    return res.data ?? [];
  }
}

final erpRepositoryProvider = Provider<ErpRepository>((ref) {
  return ErpRepository(ref.watch(dioProvider));
});

final erpConnectorsCatalogProvider = FutureProvider<List<ErpConnectorDefinition>>((ref) async {
  ensureAuthenticatedSession(ref.watch(authProvider));
  return ref.watch(erpRepositoryProvider).listConnectors();
});

final erpConnectionsProvider = FutureProvider<List<dynamic>>((ref) async {
  ensureAuthenticatedSession(ref.watch(authProvider));
  return ref.watch(erpRepositoryProvider).listConnections();
});

final sharedFolderProvider = FutureProvider<Map<String, dynamic>>((ref) async {
  ensureAuthenticatedSession(ref.watch(authProvider));
  return ref.watch(erpRepositoryProvider).getSharedFolder();
});
