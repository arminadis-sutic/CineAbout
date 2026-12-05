import 'package:flutter/material.dart';
import 'package:provider/provider.dart';

import '../../core/form_errors.dart';
import '../../core/repository.dart';
import '../../core/widgets.dart';

Future<void> showReportDialog(BuildContext context,
    {required String targetType, required int targetId}) async {
  final repo = context.read<Repository>();
  final sent = await showDialog<bool>(
    context: context,
    builder: (_) => _ReportDialog(
      targetType: targetType,
      send: (reason) => repo.report(targetType, targetId, reason),
    ),
  );
  if (sent == true && context.mounted) showMessage(context, 'Thanks, our moderators will take a look.');
}

class _ReportDialog extends StatefulWidget {
  const _ReportDialog({required this.targetType, required this.send});

  final String targetType;
  final Future<void> Function(String reason) send;

  @override
  State<_ReportDialog> createState() => _ReportDialogState();
}

class _ReportDialogState extends State<_ReportDialog> {
  final _reason = TextEditingController();
  final _form = GlobalKey<FormState>();
  final _errors = FormErrors(['reason']);
  bool _busy = false;

  @override
  void dispose() {
    _reason.dispose();
    super.dispose();
  }

  Future<void> _submit() async {
    _errors.clear();
    if (!_form.currentState!.validate()) return;
    setState(() => _busy = true);
    final ok = await submitForm(context, _form, _errors, () => widget.send(_reason.text.trim()));
    if (!mounted) return;
    if (ok) {
      Navigator.pop(context, true);
    } else {
      setState(() => _busy = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    return AlertDialog(
      title: Text('Report ${widget.targetType.toLowerCase()}'),
      content: Form(
        key: _form,
        autovalidateMode: _errors.autovalidateMode,
        child: TextFormField(
          controller: _reason,
          maxLength: 500,
          minLines: 2,
          maxLines: 4,
          autofocus: true,
          decoration: const InputDecoration(hintText: 'What is wrong with this content?'),
          validator: _errors.check(
              'reason', (v) => (v == null || v.trim().length < 3) ? 'Please describe the problem' : null),
        ),
      ),
      actions: [
        TextButton(onPressed: () => Navigator.pop(context, false), child: const Text('Cancel')),
        TextButton(onPressed: _busy ? null : _submit, child: const Text('Report')),
      ],
    );
  }
}
