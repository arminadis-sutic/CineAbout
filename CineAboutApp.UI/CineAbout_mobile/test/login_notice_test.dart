import 'dart:convert';

import 'package:cineabout_mobile/core/auth_state.dart';
import 'package:cineabout_mobile/core/api_client.dart';
import 'package:cineabout_mobile/core/theme.dart';
import 'package:cineabout_mobile/features/auth/login_screen.dart';
import 'package:flutter/material.dart';
import 'package:flutter_secure_storage/flutter_secure_storage.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:provider/provider.dart';

Future<void> pumpLogin(WidgetTester tester, AuthState auth) async {
  await tester.pumpWidget(ChangeNotifierProvider<AuthState>.value(
    value: auth,
    child: MaterialApp(theme: buildTheme(), home: const LoginScreen()),
  ));
  await tester.pumpAndSettle();
}

/// Signs the person in from a stored token, as the app does at start, so that there is a session to end.
Future<AuthState> signedIn() async {
  String part(Map<String, Object> map) => base64Url.encode(utf8.encode(jsonEncode(map))).replaceAll('=', '');
  FlutterSecureStorage.setMockInitialValues({'jwt': '${part({'alg': 'none'})}.${part({'sub': '7', 'Username': 'ana'})}.signature', 'refresh': 'r'});
  final auth = AuthState(TokenStore());
  await auth.restore();
  return auth;
}

void main() {
  setUp(() => FlutterSecureStorage.setMockInitialValues({}));

  testWidgets('a session ended by the server is explained on the sign-in screen', (tester) async {
    final auth = await signedIn()..sessionExpired();

    await pumpLogin(tester, auth);

    expect(auth.signedIn, isFalse);
    expect(find.text(AuthState.sessionEndedNotice), findsOneWidget);
  });

  testWidgets('several requests failing at once still leave one notice', (tester) async {
    final auth = await signedIn()
      ..sessionExpired()
      ..sessionExpired()
      ..sessionExpired();

    await pumpLogin(tester, auth);

    expect(find.text(AuthState.sessionEndedNotice), findsOneWidget);
  });

  testWidgets('a sign-out the person asked for shows no such notice', (tester) async {
    final auth = AuthState(TokenStore());
    await auth.signOutLocally();

    await pumpLogin(tester, auth);

    expect(find.text(AuthState.sessionEndedNotice), findsNothing);
    expect(find.text('Sign in'), findsOneWidget);
  });

  testWidgets('a local sign-out after a password change clears a notice that a late request may have set', (tester) async {
    final auth = await signedIn()..sessionExpired();
    await auth.signOutLocally();

    await pumpLogin(tester, auth);

    expect(auth.notice, isNull);
    expect(find.text(AuthState.sessionEndedNotice), findsNothing);
  });

  test('an unauthorised answer without a message still reads as an ended session', () {
    expect(ApiException.fromResponse(401, null).message, contains('session has expired'));
  });
}
