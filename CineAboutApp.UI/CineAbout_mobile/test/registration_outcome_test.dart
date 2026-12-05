import 'package:cineabout_mobile/core/api_client.dart';
import 'package:cineabout_mobile/core/auth_state.dart';
import 'package:flutter_test/flutter_test.dart';

class FakeRegistrationApi implements ApiClient {
  FakeRegistrationApi({required this.active, this.loginError});

  final bool active;
  final ApiException? loginError;
  final List<String> calls = [];

  @override
  dynamic noSuchMethod(Invocation invocation) => super.noSuchMethod(invocation);

  @override
  Future<dynamic> post(String path, {Object? body, bool anonymous = false}) async {
    calls.add(path);
    if (path == 'User/register') return {'id': 1, 'username': 'new', 'isActive': active};
    if (path == 'User/login' && loginError != null) throw loginError!;
    throw UnimplementedError(path);
  }
}

class FakeAuthState extends AuthState {
  FakeAuthState(this.fake) : super(TokenStore());

  final ApiClient fake;

  @override
  ApiClient get api => fake;
}

Future<RegistrationResult> register(AuthState auth) => auth.register(
    username: 'new',
    email: 'new@example.test',
    password: 'Test-only-1',
    firstName: 'New',
    lastName: 'User',
    countryId: 1);

void main() {
  test('an inactive new account is reported as awaiting activation without trying to sign in', () async {
    final api = FakeRegistrationApi(active: false);

    final result = await register(FakeAuthState(api));

    expect(result.outcome, RegistrationOutcome.awaitingActivation);
    expect(api.calls, ['User/register']);
  });

  test('a failed automatic sign-in of an active account keeps the reason sent by the server', () async {
    final api = FakeRegistrationApi(
        active: true, loginError: ApiException('Rate limit exceeded. Please try again later.', statusCode: 429));

    final result = await register(FakeAuthState(api));

    expect(result.outcome, RegistrationOutcome.signInFailed);
    expect(result.reason, 'Rate limit exceeded. Please try again later.');
  });
}
