import 'dart:async';

import 'package:flutter/material.dart';
import 'package:go_router/go_router.dart';
import 'package:provider/provider.dart';

import '../../core/models.dart';
import '../../core/repository.dart';
import '../../core/theme.dart';
import '../../core/widgets.dart';

class QuizPlayScreen extends StatefulWidget {
  const QuizPlayScreen({super.key, required this.start, this.stopwatch});

  final QuizState start;
  final Stopwatch? stopwatch;

  @override
  State<QuizPlayScreen> createState() => _QuizPlayScreenState();
}

class _QuizPlayScreenState extends State<QuizPlayScreen> {
  static const _letters = ['A', 'B', 'C', 'D'];

  late final Stopwatch _watch = widget.stopwatch ?? Stopwatch();
  late QuizState _state;
  Timer? _ticker;
  int _left = 0;
  String? _selected;
  bool _sending = false;
  String? _error;
  String? _notice;

  @override
  void initState() {
    super.initState();
    _show(widget.start);
  }

  @override
  void dispose() {
    _ticker?.cancel();
    super.dispose();
  }

  void _show(QuizState state) {
    _ticker?.cancel();
    _state = state;
    _selected = null;
    _sending = false;
    _error = null;
    _notice = _noticeFor(state);
    _left = _secondsLeft(state.remainingSeconds);
    if (state.result != null) return;
    _watch
      ..reset()
      ..start();
    _ticker = Timer.periodic(const Duration(milliseconds: 250), (_) {
      if (!mounted) return;
      final remaining = _state.remainingSeconds - _watch.elapsedMilliseconds / 1000;
      final left = _secondsLeft(remaining);
      if (left != _left) setState(() => _left = left);
      if (remaining <= 0) _answer('');
    });
  }

  static int _secondsLeft(double seconds) => seconds <= 0 ? 0 : seconds.ceil();

  static String? _noticeFor(QuizState state) {
    if (state.expiredQuestionNumber != null) {
      return 'Time ran out for question ${state.expiredQuestionNumber}.';
    }
    if (state.resumed && state.question != null) {
      return 'Quiz resumed: ${_secondsLeft(state.remainingSeconds)} s left for this question.';
    }
    return null;
  }

  Future<void> _answer(String letter) async {
    if (_sending) return;
    _ticker?.cancel();
    final repo = context.read<Repository>();
    final question = _state.question!;
    setState(() {
      _sending = true;
      _selected = letter;
      _error = null;
    });
    try {
      final next = await repo.answerQuiz(_state.sessionId, question.id, letter);
      if (mounted) setState(() => _show(next));
    } catch (e) {
      if (mounted) {
        setState(() {
          _sending = false;
          _error = e.toString();
        });
      }
    }
  }

  @override
  Widget build(BuildContext context) {
    final result = _state.result;
    if (result != null) return _ResultView(result: result, notice: _notice);
    if (_error != null) {
      return Scaffold(
        appBar: AppBar(title: const Text('Quiz')),
        body: ErrorView(message: _error!, onRetry: () => _answer(_selected ?? '')),
      );
    }
    final q = _state.question!;
    final fraction = _left / _state.secondsPerQuestion;
    return Scaffold(
      appBar: AppBar(
        title: Text('Question ${_state.questionNumber}/${_state.questionCount}'),
        leading: IconButton(
          icon: const Icon(Icons.close),
          onPressed: () async {
            final yes = await confirm(context,
                title: 'Leave quiz',
                message: _state.mode == 'Daily'
                    ? 'You can resume the daily quiz later today. The time for the current question keeps running.'
                    : 'Your progress will be lost.',
                confirmLabel: 'Leave');
            if (yes && context.mounted) context.pop();
          },
        ),
      ),
      body: Padding(
        padding: const EdgeInsets.all(20),
        child: Column(crossAxisAlignment: CrossAxisAlignment.stretch, children: [
          if (_notice != null) ...[
            Text(_notice!, style: const TextStyle(color: AppColors.amber, fontWeight: FontWeight.w700)),
            const SizedBox(height: 12),
          ],
          ClipRRect(
            borderRadius: BorderRadius.circular(6),
            child: LinearProgressIndicator(
              value: fraction.clamp(0, 1),
              minHeight: 8,
              color: fraction < 0.25 ? AppColors.red : AppColors.gold,
              backgroundColor: AppColors.border,
            ),
          ),
          const SizedBox(height: 8),
          Align(
            alignment: Alignment.centerRight,
            child: Text('$_left s', style: const TextStyle(color: AppColors.muted)),
          ),
          const SizedBox(height: 12),
          Chip2(q.category, color: AppColors.red),
          const SizedBox(height: 12),
          Text(q.text, style: const TextStyle(fontSize: 22, fontWeight: FontWeight.w800, height: 1.3)),
          const SizedBox(height: 24),
          for (var i = 0; i < 4; i++)
            if (q.options[i].isNotEmpty)
              Padding(
                padding: const EdgeInsets.only(bottom: 12),
                child: OutlinedButton(
                  style: OutlinedButton.styleFrom(
                    minimumSize: const Size.fromHeight(56),
                    alignment: Alignment.centerLeft,
                    backgroundColor: _selected == _letters[i] ? AppColors.redDark : null,
                    side: BorderSide(
                        color: _selected == _letters[i] ? AppColors.red : AppColors.border),
                  ),
                  onPressed: _sending ? null : () => _answer(_letters[i]),
                  child: Row(children: [
                    Text('${_letters[i]}.  ',
                        style: const TextStyle(color: AppColors.red, fontWeight: FontWeight.w900)),
                    Expanded(child: Text(q.options[i], style: const TextStyle(fontSize: 16))),
                  ]),
                ),
              ),
        ]),
      ),
    );
  }
}

class _ResultView extends StatelessWidget {
  const _ResultView({required this.result, this.notice});

  final QuizResult result;
  final String? notice;

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(title: const Text('Results')),
      body: ListView(padding: const EdgeInsets.all(16), children: [
        if (notice != null) ...[
          Text(notice!, style: const TextStyle(color: AppColors.amber, fontWeight: FontWeight.w700)),
          const SizedBox(height: 12),
        ],
        Container(
          padding: const EdgeInsets.all(24),
          decoration: BoxDecoration(
            color: AppColors.surface,
            borderRadius: BorderRadius.circular(16),
            border: Border.all(color: AppColors.border),
          ),
          child: Column(children: [
            const Icon(Icons.check_circle, size: 56, color: AppColors.red),
            const SizedBox(height: 12),
            Text('${result.correctCount}/${result.questionCount}',
                style: const TextStyle(fontSize: 40, fontWeight: FontWeight.w900)),
            const Text('Correct answers', style: TextStyle(color: AppColors.muted)),
            const SizedBox(height: 14),
            Wrap(spacing: 8, children: [
              Chip2('+${result.score} points', color: AppColors.gold),
              if (result.streak > 0) Chip2('Streak: ${result.streak} days', color: AppColors.amber),
            ]),
          ]),
        ),
        const SectionTitle('Quiz review'),
        for (final a in result.answers)
          Builder(builder: (context) {
            final correct = a.isCorrect;
            final mine = a.selectedOption;
            String text(String letter) {
              final i = 'ABCD'.indexOf(letter);
              return i < 0 ? '—' : '$letter. ${a.options[i]}';
            }

            return Padding(
              padding: const EdgeInsets.only(bottom: 10),
              child: Card(
                child: Padding(
                  padding: const EdgeInsets.all(14),
                  child: Row(crossAxisAlignment: CrossAxisAlignment.start, children: [
                    Icon(correct ? Icons.check_circle : Icons.cancel,
                        color: correct ? AppColors.green : AppColors.red, size: 22),
                    const SizedBox(width: 12),
                    Expanded(
                      child: Column(crossAxisAlignment: CrossAxisAlignment.start, children: [
                        Text(a.text, style: const TextStyle(fontWeight: FontWeight.w700)),
                        const SizedBox(height: 6),
                        Text('Your answer: ${mine.isEmpty ? 'no answer' : text(mine)}',
                            style: const TextStyle(color: AppColors.muted, fontSize: 13)),
                        if (!correct)
                          Text('Correct answer: ${text(a.correctOption)}',
                              style: const TextStyle(color: AppColors.green, fontSize: 13)),
                      ]),
                    ),
                  ]),
                ),
              ),
            );
          }),
        const SizedBox(height: 8),
        FilledButton(
          onPressed: () => context.pushReplacement('/leaderboard'),
          child: const Text('View leaderboard'),
        ),
        const SizedBox(height: 10),
        OutlinedButton(onPressed: () => context.pop(), child: const Text('Back to quiz')),
      ]),
    );
  }
}
