import 'package:cineabout_mobile/core/api_client.dart';
import 'package:cineabout_mobile/core/auth_state.dart';
import 'package:cineabout_mobile/core/repository.dart';
import 'package:cineabout_mobile/features/movie/movie_details_screen.dart';
import 'package:cineabout_mobile/features/movie/review_tile.dart';
import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:provider/provider.dart';

class FakeMovieApi implements ApiClient {
  final List<Map<String, dynamic>> listQueries = [];

  @override
  dynamic noSuchMethod(Invocation invocation) => super.noSuchMethod(invocation);

  @override
  Future<dynamic> get(String path, {Map<String, dynamic>? query}) async {
    if (path == 'Movie/5') return {'id': 5, 'title': 'Film', 'releaseYear': 2020, 'type': 'Movie', 'cast': []};
    if (path == 'Review/summary/5') {
      return {'movieId': 5, 'averageRating': 7, 'reviewCount': 25, 'histogram': List.filled(11, 0)};
    }
    if (path == 'Review' && query!['UserId'] != null) return _page(const [], 1, 0);
    if (path == 'Review') {
      listQueries.add(query!);
      final page = query['PageNumber'] as int;
      final ids = page == 1 ? List.generate(20, (i) => i + 1) : List.generate(5, (i) => i + 21);
      return _page(ids, page, 2);
    }
    return _page(const [], 1, 0);
  }

  Map<String, dynamic> _page(List<int> ids, int page, int pages) => {
        'dataItems': [
          for (final id in ids)
            {'id': id, 'userId': 100 + id, 'username': 'u$id', 'movieId': 5, 'rating': 7, 'text': 'Review $id', 'createdAt': '2026-11-01T10:00:00'}
        ],
        'totalCount': 25,
        'currentPage': page,
        'totalPages': pages,
      };
}

class FakeAuthState extends AuthState {
  FakeAuthState() : super(TokenStore());

  @override
  int get userId => 7;
}

void main() {
  testWidgets('the next review page keeps the order, and a new order starts again from the first page', (tester) async {
    final api = FakeMovieApi();
    await tester.pumpWidget(MultiProvider(
      providers: [
        Provider<Repository>.value(value: Repository(api)),
        ChangeNotifierProvider<AuthState>(create: (_) => FakeAuthState()),
      ],
      child: const MaterialApp(home: MovieDetailsScreen(movieId: 5)),
    ));
    await tester.pumpAndSettle();
    await tester.ensureVisible(find.text('Reviews'));
    await tester.tap(find.text('Reviews'));
    await tester.pumpAndSettle();

    expect(find.byType(ReviewTile), findsNWidgets(20));

    await tester.ensureVisible(find.text('Load more reviews'));
    await tester.pumpAndSettle();
    await tester.tap(find.text('Load more reviews'));
    await tester.pumpAndSettle();

    expect(find.byType(ReviewTile), findsNWidgets(25));
    expect(find.text('Load more reviews'), findsNothing);
    expect(api.listQueries.last, containsPair('PageNumber', 2));
    expect(api.listQueries.last, containsPair('SortBy', 'Relevance'));
    expect(api.listQueries.last, containsPair('MovieId', 5));
    expect(api.listQueries.last, containsPair('VisibleOnly', true));

    await tester.ensureVisible(find.text('Newest'));
    await tester.pumpAndSettle();
    await tester.tap(find.text('Newest'));
    await tester.pumpAndSettle();

    expect(find.byType(ReviewTile), findsNWidgets(20));
    expect(api.listQueries.last, containsPair('PageNumber', 1));
    expect(api.listQueries.last, containsPair('SortBy', 'Date'));
  });
}
