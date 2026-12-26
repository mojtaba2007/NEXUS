/** ارقام فارسی (U+06F0) و عربی (U+0660) را به لاتین تبدیل می‌کند (ADR-0009). */
export function toLatinDigits(value: string): string {
  return value.replace(/[\u06F0-\u06F9\u0660-\u0669]/g, (d) => String(d.charCodeAt(0) & 0xf));
}
