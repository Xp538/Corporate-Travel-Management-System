import { Pipe, PipeTransform } from '@angular/core';

@Pipe({
  name: 'appDate',
  standalone: true
})
export class AppDatePipe implements PipeTransform {
  transform(
    value: string | Date | null | undefined,
    formatOrIncludeTime: boolean | 'date' | 'datetime' | 'utc' | 'utc-date' | 'medium' | string = false
  ): string {
    if (!value) return '—';

    const isUtc = formatOrIncludeTime === 'utc' || formatOrIncludeTime === 'utc-date';
    let normalized: string | Date = value;
    if (
      isUtc &&
      typeof value === 'string' &&
      /[Tt]/.test(value) &&
      !/(Z|[+-]\d{2}:?\d{2})$/.test(value)
    ) {
      normalized = `${value}Z`;
    }

    const date = new Date(normalized);
    if (isNaN(date.getTime())) return String(value);

    const includeTime =
      typeof formatOrIncludeTime === 'boolean'
        ? formatOrIncludeTime
        : formatOrIncludeTime === 'datetime' || formatOrIncludeTime === 'utc';

    const options: Intl.DateTimeFormatOptions = {
      day: '2-digit',
      month: 'short',
      year: 'numeric',
      ...(includeTime ? { hour: '2-digit', minute: '2-digit' } : {}),
      ...(isUtc ? { timeZone: 'Asia/Kolkata' } : {})
    };

    return new Intl.DateTimeFormat('en-IN', options).format(date);
  }
}
