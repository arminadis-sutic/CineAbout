import 'package:flutter/foundation.dart';
import 'package:jwt_decoder/jwt_decoder.dart';

import 'api_client.dart';
import 'push_service.dart';

enum RegistrationOutcome { signedIn, awaitingActivation, signInFailed }

class RegistrationResult {
  const RegistrationResult(this.outcome, {this.reason});

  final RegistrationOutcome outcome;
  final String? reason;
}

class AuthState extends ChangeNotifier {
  AuthState(this.tokens) {
    api = ApiClient(tokens, onSessionExpired: sessionExpired);
  }

  static const sessionEndedNotice =
      'Your session has ended, for example after a change of your password, role or account status. Please sign in again.';

  final TokenStore tokens;
  late final ApiClient api;

  bool _ready = false;
  bool _signedIn = false;
  int _userId = 0;
  String _username = '';
  String? _notice;

  bool get ready => _ready;
  bool get signedIn => _signedIn;
  int get userId => _userId;
  String get username => _username;

  /// Why the person was signed out against their will; the sign-in screen shows it until they sign in again.
  String? get notice => _notice;

  Future<void> restore() async {
    final jwt = await tokens.jwt;
    if (jwt != null && _apply(jwt)) {
      _signedIn = true;
      PushService.instance.register(api);
    } else {
      await tokens.clear();
    }
    _ready = true;
    notifyListeners();
  }

  Future<void> login(String username, String password) async {
    final data = await api.post('User/login',
        body: {'username': username, 'password': password}, anonymous: true);
    await _acceptTokens(data as Map);
  }

  Future<RegistrationResult> register({
    required String username,
    required String email,
    required String password,
    required String firstName,
    required String lastName,
    required int countryId,
  }) async {
    final account = await api.post('User/register',
        body: {
          'username': username,
          'email': email,
          'password': password,
          'passwordConfirmation': password,
          'firstName': firstName,
          'lastName': lastName,
          'countryId': countryId,
        },
        anonymous: true);
    if (account is Map && account['isActive'] == false) {
      return const RegistrationResult(RegistrationOutcome.awaitingActivation);
    }
    try {
      await login(username, password);
      return const RegistrationResult(RegistrationOutcome.signedIn);
    } on ApiException catch (e) {
      return RegistrationResult(RegistrationOutcome.signInFailed, reason: e.message);
    } catch (_) {
      return const RegistrationResult(RegistrationOutcome.signInFailed);
    }
  }

  Future<void> requestPasswordReset(String email) =>
      api.post('User/reset-password', body: {'email': email}, anonymous: true);

  Future<void> confirmPasswordReset(String code, String newPassword) => api.post(
      'User/reset-password/confirm',
      body: {'resetToken': code.trim().toLowerCase(), 'password': newPassword},
      anonymous: true);

  Future<void> logout() async {
    final jwt = await tokens.jwt;
    final refresh = await tokens.refresh;
    try {
      if (jwt != null) {
        await api.post('User/logout', body: {
          'jwtToken': jwt,
          'refreshToken': refresh ?? '',
          if (PushService.instance.token != null) 'deviceToken': PushService.instance.token,
        });
      }
    } catch (_) {
    }
    await PushService.instance.stop();
    await tokens.clear();
    _signedIn = false;
    _userId = 0;
    _username = '';
    _notice = null;
    notifyListeners();
  }

  /// Signs out on this device without asking the server, for example after the server has already ended the session.
  Future<void> signOutLocally() async {
    await PushService.instance.stop();
    await tokens.clear();
    _signedIn = false;
    _userId = 0;
    _username = '';
    _notice = null;
    notifyListeners();
  }

  Future<void> _acceptTokens(Map data) async {
    final jwt = data['jwtToken'] as String;
    await tokens.save(jwt, data['refreshToken'] as String);
    _apply(jwt);
    _signedIn = true;
    _notice = null;
    notifyListeners();
    PushService.instance.register(api);
  }

  /// Called when the server has ended the session (the old token and the refresh both failed).
  /// A request that was still running when the person signed out (or when there was no session at all) can come back unauthorised too;
  /// there is no session left to end then, so it leaves no notice.
  void sessionExpired() {
    if (!_signedIn) return;
    _signedIn = false;
    _userId = 0;
    _notice = sessionEndedNotice;
    notifyListeners();
  }

  bool _apply(String jwt) {
    try {
      final claims = JwtDecoder.decode(jwt);
      _userId = int.tryParse('${claims['sub']}') ?? 0;
      _username = (claims['Username'] ?? claims['unique_name'] ?? '').toString();
      return _userId > 0;
    } catch (_) {
      return false;
    }
  }
}
