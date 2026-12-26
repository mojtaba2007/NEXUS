import { Link } from "react-router";
import { weekOf } from "../shared/i18n/week";
import { DemoBadge, LockedFeature, Meter, PageHeader } from "../shared/ui/kit";

const steps = [
  ["ساخت فضای کاری", "کانال‌ها و اعضا داخل فضای کاری مدیریت می‌شوند."],
  ["اتصال کانال", "اتصال ایتا هنوز بررسی و تأیید نشده است."],
  ["نوشتن اولین پیش‌نویس", "مدیریت محتوا در فاز بعد اضافه می‌شود."],
];

export function OverviewPage() {
  return (
    <>
      <PageHeader title="نمای کلی" lead="برنامه انتشار این هفته و کارهای پیش رو" />
      <section aria-label="این هفته" className="card mb-4">
        <ol className="grid grid-cols-7 gap-1 text-center">
          {weekOf(new Date(), "Asia/Tehran").map((d) => (
            <li key={d.key} aria-current={d.isToday ? "date" : undefined} className={`rounded-xl py-3 ${d.isToday ? "gloss" : ""}`}>
              <span className="block text-xs max-sm:hidden">{d.weekday}</span>
              <span aria-hidden="true" className="block text-xs sm:hidden">{d.weekday[0]}</span>
              <span className="mt-1 block text-xl font-bold">{d.day}</span>
            </li>
          ))}
        </ol>
        <p className="mt-4 border-t border-line pt-4 text-sm text-muted">انتشاری برنامه‌ریزی نشده است.</p>
      </section>
      <section className="card">
        <h2 className="mb-2 font-bold">مراحل شروع</h2>
        <ol className="divide-y divide-line">
          {steps.map(([title, hint], i) => (
            <li key={title} className="flex gap-4 py-4">
              <span className="grid size-8 shrink-0 place-items-center rounded-full bg-soft font-bold text-accent-text">{i + 1}</span>
              <div><h3 className="font-medium">{title}</h3><p className="mt-1 text-sm leading-6 text-muted">{hint}</p></div>
            </li>
          ))}
        </ol>
      </section>
    </>
  );
}

export function WorkspacesPage() {
  return (
    <>
      <PageHeader title="فضاهای کاری" lead="ظرفیت و امکانات هر فضا"
        action={<button className="btn-primary" disabled>فضای کاری جدید (پس از ورود)</button>} />
      <article className="card">
        <div className="mb-5 flex flex-wrap items-center gap-3">
          <h2 className="text-lg font-bold">فضای کاری نمونه</h2>
          <span className="text-sm text-muted">سطح رایگان، نقش شما: مالک</span>
          <span className="ms-auto"><DemoBadge /></span>
        </div>
        <div className="grid gap-5 sm:grid-cols-2">
          <Meter label="کانال‌ها" used={0} max={2} />
          <Meter label="اعضا" used={1} max={1} />
        </div>
        <ul className="mt-5 divide-y divide-line border-t border-line">
          <LockedFeature name="حذف زمان‌دار" reason="نیاز به ارتقا" />
          <LockedFeature name="عملیات گروهی" reason="نیاز به ارتقا" />
        </ul>
      </article>
    </>
  );
}

export const NotFoundPage = () => (
  <>
    <PageHeader title="این صفحه پیدا نشد" lead="نشانی را بررسی کنید." />
    <Link to="/" className="btn-primary">بازگشت به نمای کلی</Link>
  </>
);
