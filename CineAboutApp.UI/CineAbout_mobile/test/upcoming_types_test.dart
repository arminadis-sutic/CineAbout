import 'package:cineabout_mobile/core/api_client.dart';
import 'package:cineabout_mobile/core/repository.dart';
import 'package:cineabout_mobile/features/home/home_screen.dart';
import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:provider/provider.dart';

class FakeUpcomingApi implements ApiClient {
  final List<String> types = [];
  Object? created;

  @override
  dynamic noSuchMethod(Invocation invocation) => super.noSuchMethod(invocation);

  @override
  Future<dynamic> get(String path, {Map<String, dynamic>? query}) async {
    types.add(query!['type'] as String);
    return [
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
  }

  @override
  Future<dynamic> post(String path, {Object? body, bool anonymous = false}) async {
    created = body;
    return {};
  }
}

void main() {
  testWidgets('the episodes tab shows season and episode and creates a reminder for that episode', (tester) async {
    final api = FakeUpcomingApi();
    await tester.pumpWidget(Provider<Repository>.value(
      value: Repository(api),
      child: const MaterialApp(home: Scaffold(body: SingleChildScrollView(child: UpcomingSection(movies: [])))),
    ));
    await tester.pumpAndSettle();

    expect(find.text('Nothing announced yet.'), findsOneWidget);
    expect(api.types, isEmpty);

    await tester.tap(find.text('Episodes'));
    await tester.pumpAndSettle();

    expect(api.types, ['Episode']);
    expect(find.text('S2E5 · Return'), findsOneWidget);

    await tester.tap(find.byTooltip('Remind me'));
    await tester.pumpAndSettle();

    expect(api.created, {'tmdbId': 7, 'mediaType': 'Episode', 'seasonNumber': 2, 'episodeNumber': 5});
    expect(find.byTooltip('Remove reminder'), findsOneWidget);
  });
}
