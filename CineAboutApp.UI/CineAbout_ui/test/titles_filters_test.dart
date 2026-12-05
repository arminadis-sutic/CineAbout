import 'package:cineabout_desktop/core/models.dart';
import 'package:cineabout_desktop/core/repository.dart';
import 'package:cineabout_desktop/core/theme.dart';
import 'package:cineabout_desktop/features/titles/titles_screen.dart';
import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:provider/provider.dart';

class _FakeRepository implements Repository {
  final calls = <(int?, int?, int)>[];

  @override
  Future<List<Named>> reference(String controller, {String? search}) async => [Named(4, 'Drama')];

  @override
  Future<Paged<MovieSummary>> movies(
      {String? search, String? type, int? genreId, int? releaseYear, int page = 1, int pageSize = 15}) async {
    calls.add((genreId, releaseYear, page));
    return Paged(<MovieSummary>[], 0, 1, 1);
  }

  @override
  dynamic noSuchMethod(Invocation invocation) => super.noSuchMethod(invocation);
}

void main() {
  testWidgets('genre and year filters are sent to the movie list', (tester) async {
    tester.view.physicalSize = const Size(1400, 900);
    tester.view.devicePixelRatio = 1;
    addTearDown(tester.view.reset);
    final repo = _FakeRepository();
    await tester.pumpWidget(Provider<Repository>.value(
      value: repo,
      child: MaterialApp(theme: buildTheme(), home: const Scaffold(body: TitlesScreen())),
    ));
    await tester.pumpAndSettle();
    expect(repo.calls.last, (null, null, 1));

    await tester.tap(find.text('Genre'));
    await tester.pumpAndSettle();
    await tester.tap(find.text('Drama').last);
    await tester.pumpAndSettle();
    expect(repo.calls.last, (4, null, 1));

    await tester.tap(find.text('Year'));
    await tester.pumpAndSettle();
    final year = '${DateTime.now().year}';
    await tester.tap(find.text(year).last);
    await tester.pumpAndSettle();
    expect(repo.calls.last, (4, DateTime.now().year, 1));
  });
}
