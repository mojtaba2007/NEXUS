import { useState, type FormEvent } from "react";
import { Link } from "react-router";
import { toLatinDigits } from "../../shared/i18n/digits";
import { normalizeMobile } from "./phone";

export function LoginPage() {
  const [phone, setPhone] = useState<string | null>(null);
  const [value, setValue] = useState("");
  const [error, setError] = useState("");

  function submit(event: FormEvent) {
    event.preventDefault();
    const mobile = normalizeMobile(value);
    if (!mobile) return setError("شماره موبایل را کامل وارد کنید، مثل 09123456789");
    setPhone(mobile);
    setValue("");
    setError("");
  }

  return (
    <main className="grid min-h-dvh place-items-center p-4">
      <form onSubmit={submit} noValidate className="card w-full max-w-sm md:p-8">
        <p dir="ltr" className="text-end text-sm font-extrabold text-accent-text">NEXUS</p>
        <h1 className="mt-4 text-2xl font-extrabold">{phone ? "کد تأیید" : "ورود به دستیار کانال"}</h1>
        <p className="mt-2 mb-6 leading-7 text-muted">
          {phone ? <>مرحله دوم ورود برای <bdi dir="ltr">{phone}</bdi></> : "با شماره موبایل خود وارد شوید."}
        </p>
        <label htmlFor="field" className="mb-2 block text-sm font-medium">{phone ? "کد پیامکی" : "شماره موبایل"}</label>
        <input
          key={phone ? "code" : "phone"} id="field" dir="ltr" className="input" value={value} autoFocus
          type={phone ? "text" : "tel"} inputMode="numeric" autoComplete={phone ? "one-time-code" : "tel"}
          maxLength={phone ? 8 : 18} aria-invalid={!!error} aria-describedby="note"
          onChange={(e) => { setValue(toLatinDigits(e.target.value)); setError(""); }}
        />
        <p id="note" role="status" className="mt-2 min-h-6 text-sm text-warn">
          {error || "پیش‌نمایش طراحی: پیامکی ارسال نمی‌شود."}
        </p>
        <button className="btn-primary mt-4 w-full" disabled={!!phone}>
          {phone ? "تأیید کد (پس از اتصال به سرور)" : "دریافت کد"}
        </button>
        {phone ? (
          <button type="button" className="btn mt-2 w-full text-accent-text" onClick={() => { setValue(phone); setPhone(null); }}>ویرایش شماره</button>
        ) : (
          <Link to="/" className="btn mt-2 w-full text-accent-text">دیدن پیش‌نمایش برنامه</Link>
        )}
      </form>
    </main>
  );
}
