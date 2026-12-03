import { Component, input } from '@angular/core';
import { AbstractControl, FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';

export function createLeaveForm(builder: FormBuilder) {
  return builder.nonNullable.group({
    startDate: ['', Validators.required],
    endDate: ['', Validators.required],
    reason: ['', validateReason],
  });
}

@Component({
  selector: 'app-leave-form-fields',
  host: { class: 'block space-y-4' },
  imports: [ReactiveFormsModule],
  templateUrl: './leave-form-fields.html',
})
export class LeaveFormFields {
  readonly form = input.required<ReturnType<typeof createLeaveForm>>();
  readonly showReasonCount = input(false);
}

function validateReason(control: AbstractControl<string>) {
  const length = control.value.trim().length;
  return length >= 1 && length <= 500 ? null : { invalidReason: true };
}
