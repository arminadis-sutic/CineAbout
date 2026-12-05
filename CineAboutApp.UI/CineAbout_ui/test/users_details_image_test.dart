import 'package:cineabout_desktop/core/models.dart';
import 'package:cineabout_desktop/core/repository.dart';
import 'package:cineabout_desktop/core/theme.dart';
import 'package:cineabout_desktop/features/users/users_screen.dart';
import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:provider/provider.dart';

Map<String, dynamic> _user(int id, String username, String? image) => {
      'id': id,
      'username': username,
      'firstName': 'Ana',
      'lastName': username,
      'email': '$username@example.test',
      'isActive': true,
      'registrationDate': '2026-11-01T10:00:00',
      'profileImageUrl': image,
      'country': {'id': 1, 'name': 'Bosna'},
      'roles': [
        {'id': 2, 'name': 'User'}
      ],
    };

class _FakeRepository implements Repository {
  _FakeRepository(this.items);

  final List<AppUser> items;

  @override
  Future<Paged<AppUser>> users(
          {String? search, int? roleId, bool? isActive, int page = 1, int pageSize = 15}) async =>
      Paged(items, items.length, 1, 1);

  @override
  Future<List<RoleInfo>> roles() async => const [];

  @override
  Future<UserActivity> userActivity(int id) async => UserActivity({});

  @override
  dynamic noSuchMethod(Invocation invocation) => super.noSuchMethod(invocation);
}

/// Addresses of the network images drawn inside [scope].
List<String> _images(WidgetTester tester, Finder scope) => tester
    .widgetList<Image>(find.descendant(of: scope, matching: find.byType(Image)))
    .map((i) => (i.image as NetworkImage).url)
    .toList();

Future<void> _pump(WidgetTester tester, List<Map<String, dynamic>> users) async {
  tester.view.physicalSize = const Size(1400, 1000);
  tester.view.devicePixelRatio = 1;
  addTearDown(tester.view.reset);
  await tester.pumpWidget(Provider<Repository>.value(
    value: _FakeRepository([for (final u in users) AppUser(u)]),
    child: MaterialApp(theme: buildTheme(), home: const Scaffold(body: UsersScreen())),
  ));
  await tester.pumpAndSettle();
}

void main() {
  testWidgets('User details shows the same picture as the table', (tester) async {
    await _pump(tester, [_user(1, 'slikar', '/api/UserProfile/1/image/a.png')]);
    final inTable = _images(tester, find.byType(UsersScreen));
    expect(inTable, hasLength(1));

    await tester.tap(find.textContaining('@slikar'));
    await tester.pumpAndSettle();

    final dialog = find.byType(Dialog);
    expect(find.text('User details'), findsOneWidget);
    expect(_images(tester, dialog), inTable, reason: 'the details show the picture that the table shows');
  });

  testWidgets('User details of a person without a picture shows the placeholder with the initial', (tester) async {
    await _pump(tester, [_user(2, 'bezslike', null)]);
    expect(_images(tester, find.byType(UsersScreen)), isEmpty);

    await tester.tap(find.textContaining('@bezslike'));
    await tester.pumpAndSettle();

    final dialog = find.byType(Dialog);
    expect(_images(tester, dialog), isEmpty);
    expect(find.descendant(of: dialog, matching: find.text('A')), findsOneWidget, reason: 'the initial of the name, as in the table');
  });
}
