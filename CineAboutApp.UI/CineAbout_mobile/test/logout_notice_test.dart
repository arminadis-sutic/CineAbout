import 'dart:convert';

import 'package:cineabout_mobile/core/api_client.dart';
import 'package:cineabout_mobile/core/auth_state.dart';
import 'package:flutter_secure_storage/flutter_secure_storage.dart';
import 'package:flutter_test/flutter_test.dart';

/// A token the app can read: only the claims it uses are present.
String fakeJwt() {
  String part(Map<String, Object> map) => base64Url.encode(utf8.encode(jsonEncode(map))).replaceAll('=', '');
  return '${part({'alg': 'none'})}.${part({'sub': '7', 'Username': 'ana'})}.signature';
}

Future<AuthState> signedIn() async {
  FlutterSecureStorage.setMockInitialValues({'jwt': fakeJwt(), 'refresh': 'refresh-token'});
  final auth = AuthState(TokenStore());
  await auth.restore();
  expect(auth.signedIn, isTrue);
  return auth;
}

void main() {
  test('a session that the server really ended leaves the notice', () async {
    final auth = await signedIn();

    auth.sessionExpired();

    expect(auth.signedIn, isFalse);
    expect(auth.notice, AuthState.sessionEndedNotice);
  });

  test('an unauthorised answer that arrives after the person signed out must not leave the notice', () async {
    final auth = await signedIn();

    await auth.signOutLocally();
    auth.sessionExpired(); // a request that was still running when the person pressed "Sign out"

    expect(auth.signedIn, isFalse);
    expect(auth.notice, isNull);
  });

  test('a late answer must not leave the notice either when it arrives several times', () async {
    final auth = await signedIn();

    await auth.signOutLocally();
    auth..sessionExpired()..sessionExpired();

    expect(auth.notice, isNull);
  });

  test('a person who is not signed in has no session to end', () {
    FlutterSecureStorage.setMockInitialValues({});
    final auth = AuthState(TokenStore())..sessionExpired();

    expect(auth.notice, isNull);
  });

  test('after signing in again a really ended session leaves the notice again', () async {
    final auth = await signedIn();
    await auth.signOutLocally();
    auth.sessionExpired();
    expect(auth.notice, isNull);

    FlutterSecureStorage.setMockInitialValues({'jwt': fakeJwt(), 'refresh': 'refresh-token'});
    await auth.restore();
    expect(auth.signedIn, isTrue);
    auth.sessionExpired();

    expect(auth.notice, AuthState.sessionEndedNotice);
  });
}
