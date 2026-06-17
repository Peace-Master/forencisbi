import 'package:dio/dio.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:forensic_platform/core/providers/auth_provider.dart';

class PromunRepository {
  PromunRepository(this._dio);
  final Dio _dio;

  Future<Map<String, dynamic>> createConnection(Map<String, dynamic> payload) async {
    final res = await _dio.post('/api/v1/promun/connections', data: payload);
    return res.data['data'] as Map<String, dynamic>;
  }

  Future<Map<String, dynamic>> testConnection(String connectionId) async {
    final res = await _dio.post('/api/v1/promun/connections/$connectionId/test');
    return res.data['data'] as Map<String, dynamic>;
  }

  Future<Map<String, dynamic>> testConnectionConfig(Map<String, dynamic> odbc) async {
    final res = await _dio.post('/api/v1/promun/test', data: odbc);
    return res.data['data'] as Map<String, dynamic>;
  }

  Future<List<dynamic>> discoverSchema(String connectionId) async {
    final res = await _dio.get('/api/v1/promun/connections/$connectionId/discover');
    return res.data['data'] as List<dynamic>;
  }

  Future<Map<String, dynamic>> previewTable(String connectionId, String schema, String table) async {
    final res = await _dio.get('/api/v1/promun/connections/$connectionId/tables/$schema/$table/preview');
    return res.data['data'] as Map<String, dynamic>;
  }

  Future<List<dynamic>> getMappings(String connectionId) async {
    final res = await _dio.get('/api/v1/promun/connections/$connectionId/mappings');
    return res.data['data'] as List<dynamic>;
  }

  Future<Map<String, dynamic>> runSync(String connectionId) async {
    final res = await _dio.post('/api/v1/promun/connections/$connectionId/sync');
    return res.data['data'] as Map<String, dynamic>;
  }

  Future<Map<String, dynamic>> getDashboard(String connectionId) async {
    final res = await _dio.get('/api/v1/promun/connections/$connectionId/dashboard');
    return res.data['data'] as Map<String, dynamic>;
  }
}

final promunRepositoryProvider = Provider<PromunRepository>((ref) => PromunRepository(ref.watch(dioProvider)));
