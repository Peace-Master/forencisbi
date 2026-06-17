import 'package:flutter/material.dart';
import 'package:forensic_platform/core/constants/app_assets.dart';

class AppLogo extends StatelessWidget {
  const AppLogo({
    super.key,
    this.height = 80,
    this.width,
    this.semanticsLabel = 'National coat of arms',
  });

  final double height;
  final double? width;
  final String semanticsLabel;

  @override
  Widget build(BuildContext context) {
    return Semantics(
      label: semanticsLabel,
      image: true,
      child: Image.asset(
        AppAssets.logo,
        height: height,
        width: width,
        fit: BoxFit.contain,
        filterQuality: FilterQuality.high,
        errorBuilder: (context, error, stackTrace) => Icon(
          Icons.account_balance,
          size: height * 0.65,
          color: Theme.of(context).colorScheme.primary,
        ),
      ),
    );
  }
}
