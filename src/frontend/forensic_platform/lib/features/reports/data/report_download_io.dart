import 'dart:io';
import 'dart:typed_data';

Future<String> saveReportFile(Uint8List bytes, String filename, String contentType) async {
  final safeName = filename.replaceAll(RegExp(r'[<>:"/\\|?*]'), '_');
  final directory = _resolveDownloadDirectory();
  if (!directory.existsSync()) {
    directory.createSync(recursive: true);
  }

  final file = File('${directory.path}${Platform.pathSeparator}$safeName');
  await file.writeAsBytes(bytes, flush: true);

  try {
    if (Platform.isWindows) {
      await Process.run('explorer', ['/select,${file.path}']);
    } else if (Platform.isMacOS) {
      await Process.run('open', ['-R', file.path]);
    } else if (Platform.isLinux) {
      await Process.run('xdg-open', [directory.path]);
    }
  } catch (_) {
    // File is saved even if the shell reveal fails.
  }

  return file.path;
}

Directory _resolveDownloadDirectory() {
  if (Platform.isWindows) {
    final userProfile = Platform.environment['USERPROFILE'];
    if (userProfile != null && userProfile.isNotEmpty) {
      return Directory('$userProfile${Platform.pathSeparator}Downloads');
    }
  }

  if (Platform.isMacOS || Platform.isLinux) {
    final home = Platform.environment['HOME'];
    if (home != null && home.isNotEmpty) {
      return Directory('$home${Platform.pathSeparator}Downloads');
    }
  }

  return Directory.systemTemp;
}
