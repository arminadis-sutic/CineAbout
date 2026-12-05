import 'package:cineabout_mobile/core/api_client.dart';
import 'package:cineabout_mobile/core/auth_state.dart';
import 'package:cineabout_mobile/core/repository.dart';
import 'package:cineabout_mobile/core/theme.dart';
import 'package:cineabout_mobile/features/profile/edit_profile_screen.dart';
import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:go_router/go_router.dart';
import 'package:provider/provider.dart';

const _wrongPassword = 'The current password is incorrect. Please confirm your identity.';
const _passwordChanged = 'Password changed. Please sign in with your new password.';
const _profileSavedOnly = 'Your profile was saved, but your password was not changed.';

/// Behaves like the server: a changed password ends the session, so later calls with the old token are refused.
class FakeApi implements ApiClient {
  final calls = <String>[];
  var sessionRevoked = false;
  var profileSaved = false;
  var genresSaved = false;

  @override
  dynamic noSuchMethod(Invocation invocation) => super.noSuchMethod(invocation);

  void _requireSession() {
    if (sessionRevoked) {
      throw ApiException.fromResponse(401, {
        'errors': {
          'unauthorized': ['Your session has expired or was ended. Please sign in again.']
        }
      });
    }
  }

  @override
  Future<dynamic> get(String path, {Map<String, dynamic>? query}) async {
    _requireSession();
    final page = {
      'dataItems': [
        {'id': 1, 'name': 'Drama'}
      ],
      'totalCount': 1,
      'currentPage': 1,
      'totalPages': 1,
    };
    return switch (path) {
      'UserProfile/me' => {'id': 1, 'username': 'ja', 'firstName': 'Ja', 'lastName': 'Test', 'bio': '', 'isProfilePublic': true},
      'User/me' => {'username': 'ja', 'email': 'ja@cineabout.test', 'firstName': 'Ja', 'lastName': 'Test', 'country': {'id': 1}},
      'UserProfile/me/genres' => {'genreIds': [1]},
      'Genre' || 'City' => page,
      _ => throw UnimplementedError(path),
    };
  }

  @override
  Future<dynamic> put(String path, {Object? body}) async {
    calls.add('PUT $path');
    _requireSession();
    if (path == 'User/me' && (body as Map).containsKey('password')) {
      if (body['currentPassword'] == 'pogresna') {
        throw ApiException.fromResponse(400, {
          'errors': {
            'currentPassword': [_wrongPassword]
          }
        });
      }
      sessionRevoked = true;
    }
    if (path == 'UserProfile/me/genres') genresSaved = true;
    return null;
  }

  @override
  Future<dynamic> putForm(String path, Map<String, dynamic> fields,
      {String? filePath, String fileField = 'file'}) async {
    calls.add('PUT $path');
    _requireSession();
    profileSaved = true;
    return null;
  }
}

class RecordingAuth extends AuthState {
  RecordingAuth() : super(TokenStore());

  var signedOutLocally = false;

  @override
  Future<void> signOutLocally() async => signedOutLocally = true;
}

Future<(FakeApi, RecordingAuth)> pumpEditScreen(WidgetTester tester) async {
  tester.view.physicalSize = const Size(800, 2600);
  tester.view.devicePixelRatio = 1;
  addTearDown(tester.view.reset);
  final api = FakeApi();
  final auth = RecordingAuth();
  final router = GoRouter(routes: [
    GoRoute(path: '/', builder: (_, __) => const Scaffold(body: Text('home'))),
    GoRoute(path: '/edit', builder: (_, __) => const EditProfileScreen()),
  ]);
  await tester.pumpWidget(MultiProvider(
    providers: [
      Provider<Repository>.value(value: Repository(api)),
      ChangeNotifierProvider<AuthState>.value(value: auth),
    ],
    child: MaterialApp.router(theme: buildTheme(), routerConfig: router),
  ));
  router.push('/edit');
  await tester.pumpAndSettle();
  return (api, auth);
}

Future<void> typeInto(WidgetTester tester, String label, String text) =>
    tester.enterText(find.widgetWithText(TextFormField, label), text);

Future<void> changePassword(WidgetTester tester, {required String current}) async {
  await tester.tap(find.text('Change password'));
  await tester.pumpAndSettle();
  await typeInto(tester, 'Bio', 'nova biografija');
  await typeInto(tester, 'Current password', current);
  await typeInto(tester, 'New password', 'Nova-Lozinka1!');
  await typeInto(tester, 'Confirm new password', 'Nova-Lozinka1!');
  await tester.tap(find.text('Save'));
  await tester.pumpAndSettle();
}

void main() {
  testWidgets('a password change saves the profile first, the password last, and signs out with its own message', (tester) async {
    final (api, auth) = await pumpEditScreen(tester);

    await changePassword(tester, current: 'stara');

    expect(api.calls, ['PUT UserProfile/me', 'PUT UserProfile/me/genres', 'PUT User/me']);
    expect(api.profileSaved, isTrue);
    expect(api.genresSaved, isTrue);
    expect(find.text(_passwordChanged), findsOneWidget);
    expect(find.textContaining('Your session has expired'), findsNothing);
    expect(auth.signedOutLocally, isTrue);
  });

  testWidgets('a wrong current password says the profile was saved and the password was not changed', (tester) async {
    final (api, auth) = await pumpEditScreen(tester);

    await changePassword(tester, current: 'pogresna');

    expect(api.calls, ['PUT UserProfile/me', 'PUT UserProfile/me/genres', 'PUT User/me']);
    expect(api.profileSaved, isTrue);
    expect(find.text(_wrongPassword), findsOneWidget);
    expect(find.text(_profileSavedOnly), findsOneWidget);
    expect(find.text(_passwordChanged), findsNothing);
    expect(auth.signedOutLocally, isFalse);
    expect(find.byType(EditProfileScreen), findsOneWidget);
  });

  testWidgets('without a password change the order stays account, profile, genres and the screen closes', (tester) async {
    final (api, auth) = await pumpEditScreen(tester);

    await typeInto(tester, 'Bio', 'nova biografija');
    await tester.tap(find.text('Save'));
    await tester.pumpAndSettle();

    expect(api.calls, ['PUT User/me', 'PUT UserProfile/me', 'PUT UserProfile/me/genres']);
    expect(find.text('Profile saved.'), findsOneWidget);
    expect(find.text('home'), findsOneWidget);
    expect(auth.signedOutLocally, isFalse);
  });
}
