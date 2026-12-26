# NEXUS — دستیار مدیریت کانال

پلتفرم SaaS مستقل برای مدیریت کانال‌ها و محتوا. مبنا: `CLAUDE.md` و فایل‌های `docs/`.

## پیش‌نیاز
- .NET SDK 10 (طبق `global.json`)
- Docker (از گام ۰٫۳ به بعد)

## ساخت و تست
```bash
dotnet build Nexus.slnx
dotnet test tests/Nexus.ArchitectureTests
dotnet test tests/Nexus.UnitTests
dotnet test tests/Nexus.IntegrationTests   # بخش PostgreSQL به Docker نیاز دارد
```
فایل Solution با قالب `.slnx` است (پیش‌فرض SDK 10).

## اجرای محلی
مراحل دیتابیس و اجرای Api: `docs/Operations/LocalDevelopment.md`
ساخت و اعمال Migration: `docs/Operations/Migrations.md`

## وضعیت
فاز ۰ بسته شد (۲۰۲۶-۱۲-۱۷). گزارش، چک‌لیست Done و بدهی‌ها: `docs/Product/Phase0-Closure.md`. گام بعد: فاز ۱ (رابط کاربری).
