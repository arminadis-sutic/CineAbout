import 'package:cineabout_mobile/core/api_client.dart';
import 'package:cineabout_mobile/features/lists/lists_widgets.dart';
import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';

void main() {
  test('the link between a field and its message is kept', () {
    final error = ApiException.fromResponse(400, {
      'errors': {
        'username': ['Taken.'],
        'Email': ['Invalid.', 'Used.'],
        r'$.countryId': ['Not a number.'],
      }
    });

    expect(error.fieldErrors, {'username': 'Taken.', 'email': 'Invalid. Used.', 'countryid': 'Not a number.'});
    expect(error.generalMessage, isNull);
  });

  test('an error without a field stays general', () {
    final error = ApiException.fromResponse(400, {
      'errors': {
        'userError': ['Not allowed.']
      }
    });

    expect(error.fieldErrors, isEmpty);
    expect(error.generalMessage, 'Not allowed.');
    expect(error.toString(), 'Not allowed.');
  });

  testWidgets('a field error is shown under its input until the value changes', (tester) async {
    final saved = <String>[];
    await tester.pumpWidget(MaterialApp(
      home: Scaffold(
        body: Builder(
          builder: (context) => TextButton(
            onPressed: () => askListName(context, save: (name) async {
              if (name == 'Weekend') {
                throw ApiException.fromResponse(400, {
                  'errors': {
                    'name': ['This list already exists.']
                  }
                });
              }
              saved.add(name);
            }),
            child: const Text('Open'),
          ),
        ),
      ),
    ));
    await tester.tap(find.text('Open'));
    await tester.pumpAndSettle();
    await tester.enterText(find.byType(TextFormField), 'Weekend');
    await tester.tap(find.text('Save'));
    await tester.pumpAndSettle();

    expect(find.descendant(of: find.byType(TextFormField), matching: find.text('This list already exists.')),
        findsOneWidget);
    expect(find.byType(SnackBar), findsNothing);

    await tester.enterText(find.byType(TextFormField), 'Holiday');
    await tester.pumpAndSettle();
    expect(find.text('This list already exists.'), findsNothing);

    await tester.tap(find.text('Save'));
    await tester.pumpAndSettle();
    expect(saved, ['Holiday']);
    expect(find.byType(AlertDialog), findsNothing);
  });
}
