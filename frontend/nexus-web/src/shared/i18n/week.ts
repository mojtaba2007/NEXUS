const DAY = 86_400_000;

/** هفت روز هفته‌ی جاری (شنبه تا جمعه) بر پایه تاریخ تقویمی در منطقه زمانی داده‌شده. */
export function weekOf(now: Date, timeZone: string) {
  const iso = new Intl.DateTimeFormat("en-CA", { timeZone, year: "numeric", month: "2-digit", day: "2-digit" }).format(now);
  const today = new Date(`${iso}T12:00:00Z`);
  const start = today.getTime() - ((today.getUTCDay() + 1) % 7) * DAY;
  const part = (d: Date, o: Intl.DateTimeFormatOptions) =>
    new Intl.DateTimeFormat("fa-IR-u-ca-persian-nu-latn", { ...o, timeZone: "UTC" }).format(d);
  return Array.from({ length: 7 }, (_, i) => {
    const date = new Date(start + i * DAY);
    return { key: date.toISOString(), weekday: part(date, { weekday: "long" }), day: part(date, { day: "numeric" }), isToday: date.getTime() === today.getTime() };
  });
}
