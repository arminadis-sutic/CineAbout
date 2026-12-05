import 'package:cineabout_mobile/core/models.dart';
import 'package:cineabout_mobile/core/repository.dart';
import 'package:cineabout_mobile/features/quiz/quiz_play_screen.dart';
import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:provider/provider.dart';

Map<String, dynamic> questionState(int number, double remaining, {bool resumed = false, int? expired}) => {
      'sessionId': 9,
      'mode': 'Daily',
      'secondsPerQuestion': 20,
      'questionCount': 2,
      'questionNumber': number,
      'question': {'questionId': 100 + number, 'text': 'Question $number?', 'optionA': 'a', 'optionB': 'b', 'optionC': 'c', 'optionD': 'd'},
      'remainingSeconds': remaining,
      'resumed': resumed,
      'expiredQuestionNumber': expired,
    };

final Map<String, dynamic> finishedState = {
  'sessionId': 9,
  'mode': 'Daily',
  'secondsPerQuestion': 20,
  'questionCount': 2,
  'questionNumber': 2,
  'result': {
    'score': 120,
    'correctCount': 1,
    'questionCount': 2,
    'currentStreak': 1,
    'answers': [
      {'questionId': 102, 'text': 'Question 2?', 'optionA': 'a', 'optionB': 'b', 'optionC': 'c', 'optionD': 'd', 'selectedOption': 'B', 'isCorrect': true, 'correctOption': 'B', 'points': 120}
    ],
  },
};

class FakeQuizRepository implements Repository {
  final List<String> answers = [];

  @override
  Future<QuizState> answerQuiz(int sessionId, int questionId, String option) async {
    answers.add('$sessionId/$questionId/$option');
    return QuizState(questionId == 101 ? questionState(2, 20) : finishedState);
  }

  @override
  dynamic noSuchMethod(Invocation invocation) => super.noSuchMethod(invocation);
}

Future<FakeQuizRepository> open(WidgetTester tester, Map<String, dynamic> start) async {
  final repo = FakeQuizRepository();
  await tester.pumpWidget(Provider<Repository>.value(
    value: repo,
    child: MaterialApp(
      home: QuizPlayScreen(start: QuizState(start), stopwatch: tester.binding.clock.stopwatch()),
    ),
  ));
  return repo;
}

void main() {
  testWidgets('a resumed quiz counts down the time left on the server and then moves on', (tester) async {
    final repo = await open(tester, questionState(1, 7.4, resumed: true));

    expect(find.text('Quiz resumed: 8 s left for this question.'), findsOneWidget);
    expect(find.text('8 s'), findsOneWidget);

    await tester.pump(const Duration(seconds: 3));
    expect(find.text('5 s'), findsOneWidget);
    expect(repo.answers, isEmpty);

    await tester.pump(const Duration(seconds: 5));
    await tester.pump();

    expect(repo.answers, ['9/101/']);
    expect(find.text('Question 2/2'), findsOneWidget);
    expect(find.text('20 s'), findsOneWidget);

    await tester.tap(find.text('b'));
    await tester.pump();
    await tester.pump();

    expect(repo.answers, ['9/101/', '9/102/B']);
    expect(find.text('1/2'), findsOneWidget);
    expect(find.text('Your answer: B. b'), findsOneWidget);
  });

  testWidgets('an expired deadline is announced when the quiz is resumed', (tester) async {
    await open(tester, questionState(2, 20, resumed: true, expired: 1));

    expect(find.text('Time ran out for question 1.'), findsOneWidget);
    expect(find.text('Question 2/2'), findsOneWidget);

    await tester.pumpWidget(const SizedBox());
  });
}
