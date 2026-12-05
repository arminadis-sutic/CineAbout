import 'package:flutter/material.dart';

import 'api_client.dart';
import 'widgets.dart';

class FormErrors {
  FormErrors(Iterable<String> inputs) : _inputs = {for (final input in inputs) input.toLowerCase()};

  final Set<String> _inputs;
  final Map<String, String> _messages = {};
  final Map<String, Object?> _rejected = {};

  AutovalidateMode get autovalidateMode =>
      _messages.isEmpty ? AutovalidateMode.disabled : AutovalidateMode.onUserInteraction;

  String? operator [](String field) => _messages[field.toLowerCase()];

  void clear() {
    _messages.clear();
    _rejected.clear();
  }

  void remove(String field) {
    _messages.remove(field.toLowerCase());
    _rejected.remove(field.toLowerCase());
  }

  String? take(Object error, {Set<String> hidden = const {}}) {
    clear();
    if (error is! ApiException || error.fieldErrors.isEmpty) return error.toString();
    final unplaced = {for (final input in hidden) input.toLowerCase()};
    final general = [if (error.generalMessage != null) error.generalMessage!];
    error.fieldErrors.forEach((field, message) {
      if (_inputs.contains(field) && !unplaced.contains(field)) {
        _messages[field] = message;
      } else {
        general.add(message);
      }
    });
    return general.isEmpty ? null : general.join(' ');
  }

  FormFieldValidator<T> check<T>(String field, [FormFieldValidator<T>? local]) {
    final key = field.toLowerCase();
    return (value) {
      final message = _messages[key];
      if (message != null) {
        if (_rejected.putIfAbsent(key, () => value) == value) return message;
        remove(key);
      }
      return local?.call(value);
    };
  }
}

class FieldErrorText extends StatelessWidget {
  const FieldErrorText(this.message, {super.key});

  final String? message;

  @override
  Widget build(BuildContext context) {
    if (message == null) return const SizedBox.shrink();
    return Padding(
      padding: const EdgeInsets.only(top: 6),
      child: Align(
        alignment: Alignment.centerLeft,
        child: Text(message!, style: TextStyle(color: Theme.of(context).colorScheme.error, fontSize: 12)),
      ),
    );
  }
}

Future<bool> submitForm(
  BuildContext context,
  GlobalKey<FormState> form,
  FormErrors errors,
  Future<void> Function() action, {
  String? success,
  Set<String> hidden = const {},
  void Function(String message)? onGeneralError,
}) async {
  try {
    await action();
    if (context.mounted && success != null) showMessage(context, success);
    return true;
  } catch (e) {
    if (!context.mounted) return false;
    final general = errors.take(e, hidden: hidden);
    final invalid = form.currentState?.validateGranularly();
    final first = invalid == null || invalid.isEmpty ? null : invalid.first;
    if (first != null && first.mounted) {
      Scrollable.ensureVisible(first.context, alignment: 0.2, duration: const Duration(milliseconds: 200));
    }
    if (general != null) {
      if (onGeneralError != null) {
        onGeneralError(general);
      } else {
        showMessage(context, general, error: true);
      }
    }
    return false;
  }
}
