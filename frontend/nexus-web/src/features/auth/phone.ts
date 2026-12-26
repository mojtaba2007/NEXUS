import { toLatinDigits } from "../../shared/i18n/digits";

/** +98 و 0098 و فاصله را به قالب 09xxxxxxxxx برمی‌گرداند؛ ورودی نامعتبر null. */
export function normalizeMobile(input: string): string | null {
  const phone = toLatinDigits(input).replace(/[\s-]/g, "").replace(/^(\+98|0098)/, "0");
  return /^09\d{9}$/.test(phone) ? phone : null;
}
