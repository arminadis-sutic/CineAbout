import 'package:cineabout_mobile/core/theme.dart';
import 'package:flutter/material.dart';
import 'package:flutter/rendering.dart';
import 'package:flutter_test/flutter_test.dart';

const _message = 'The current password is incorrect. Please confirm your identity.';

Future<RenderParagraph> _errorText(WidgetTester tester, Widget field) async {
  tester.view.physicalSize = const Size(360, 800);
  tester.view.devicePixelRatio = 1;
  addTearDown(tester.view.reset);
  await tester.pumpWidget(MaterialApp(
    theme: buildTheme(),
    home: Scaffold(body: Padding(padding: const EdgeInsets.all(16), child: field)),
  ));
  await tester.pumpAndSettle();
  return tester.renderObject<RenderParagraph>(find.descendant(of: find.text(_message), matching: find.byType(RichText)));
}

void main() {
  testWidgets('a long message under a text field is shown in full, not cut to one line', (tester) async {
    final paragraph = await _errorText(
        tester, const TextField(decoration: InputDecoration(labelText: 'Current password', errorText: _message)));

    expect(paragraph.didExceedMaxLines, isFalse);
    expect(paragraph.size.height, greaterThan(20));
  });

  testWidgets('the same holds under a dropdown', (tester) async {
    final paragraph = await _errorText(
        tester,
        DropdownButtonFormField<int>(
          items: const [],
          onChanged: null,
          decoration: const InputDecoration(labelText: 'City', errorText: _message),
        ));

    expect(paragraph.didExceedMaxLines, isFalse);
  });
}
