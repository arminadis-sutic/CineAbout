import 'package:cineabout_mobile/core/api_client.dart';
import 'package:cineabout_mobile/core/repository.dart';
import 'package:cineabout_mobile/core/theme.dart';
import 'package:cineabout_mobile/features/home/home_screen.dart';
import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:provider/provider.dart';

class FakeUpcomingApi implements ApiClient {
  @override
  dynamic noSuchMethod(Invocation invocation) => super.noSuchMethod(invocation);

  @override
  Future<dynamic> get(String path, {Map<String, dynamic>? query}) async => [
        {
          'tmdbId': 7,
          'mediaType': 'Episode',
          'seasonNumber': 2,
          'episodeNumber': 5,
          'episodeTitle': 'Return',
          'title': 'Show',
          'releaseDate': '2031-06-02T00:00:00',
          'daysUntilRelease': 3,
          'hasReminder': false,
        }
      ];

  @override
  Future<dynamic> post(String path, {Object? body, bool anonymous = false}) async => {};
}

/// What the person sees on the button: the bell glyph, its colour and the colour behind it.
({IconData? glyph, Color? bell, Color? background}) bellButton(WidgetTester tester) {
  final button = find.byType(IconButton);
  final icon = tester.widget<Icon>(find.descendant(of: button, matching: find.byType(Icon)));
  final bell = tester
      .widget<RichText>(find.descendant(of: find.descendant(of: button, matching: find.byType(Icon)), matching: find.byType(RichText)))
      .text
      .style
      ?.color;
  final background = tester.widget<Material>(find.descendant(of: button, matching: find.byType(Material)).first).color;
  return (glyph: icon.icon, bell: bell, background: background);
}

void main() {
  testWidgets('the reminder bell is only an outline when off, a full bell when on, and is visible in both states', (tester) async {
    await tester.pumpWidget(Provider<Repository>.value(
      value: Repository(FakeUpcomingApi()),
      child: MaterialApp(
        theme: buildTheme(),
        home: const Scaffold(body: SingleChildScrollView(child: UpcomingSection(movies: []))),
      ),
    ));
    await tester.pumpAndSettle();
    await tester.tap(find.text('Episodes'));
    await tester.pumpAndSettle();

    final off = bellButton(tester);
    expect(off.glyph, Icons.notifications_none);
    expect(off.bell, isNot(off.background), reason: 'the outline bell must stand out from its button');

    await tester.tap(find.byTooltip('Remind me'));
    await tester.pumpAndSettle();

    final on = bellButton(tester);
    expect(on.glyph, Icons.notifications);
    expect(on.bell, isNot(on.background), reason: 'the full bell must stand out from its button');
    expect(find.byTooltip('Remove reminder'), findsOneWidget);
  });
}
