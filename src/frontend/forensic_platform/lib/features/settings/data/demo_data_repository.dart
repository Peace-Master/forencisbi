import 'package:dio/dio.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:forensic_platform/core/providers/auth_provider.dart';

class DemoDataRepository {
  DemoDataRepository(this._dio);

  final Dio _dio;

  Future<Map<String, dynamic>> loadDemoData({bool force = false}) async {
    final res = await _dio.post('/api/v1/data/demo/load', queryParameters: {'force': force});
    return res.data['data'] as Map<String, dynamic>;
  }

  Future<Map<String, dynamic>> resetOperationalData() async {
    final res = await _dio.post('/api/v1/data/reset');
    return res.data['data'] as Map<String, dynamic>;
  }
}

final demoDataRepositoryProvider = Provider<DemoDataRepository>((ref) {
  return DemoDataRepository(ref.watch(dioProvider));
});
