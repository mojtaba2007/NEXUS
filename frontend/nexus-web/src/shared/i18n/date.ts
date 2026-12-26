const LOCALE = "fa-IR-u-ca-persian-nu-latn";

/** ورودی همیشه لحظه UTC است؛ منطقه زمانی فقط برای نمایش. */
export function formatJalali(instant: Date, timeZone?: string): string {
  return new Intl.DateTimeFormat(LOCALE, {
    weekday: "long", day: "numeric", month: "long", year: "numeric",
    ...(timeZone ? { timeZone } : {}),
  }).format(instant);
}
