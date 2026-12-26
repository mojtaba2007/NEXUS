# معماری NEXUS

**وضعیت:** پیشنهاد جاری، با تصمیم‌های ADR مرتبط

## ۱. سبک معماری
Modular Monolith با مرزهای دامنه‌ای روشن و اصول منتخب Clean Architecture. API و Worker دو Host مستقل از یک کدبیس‌اند. Microservices فعلاً پیاده‌سازی نمی‌شود، اما ماژول‌ها طوری جدا شده‌اند که در صورت نیاز اندازه‌گیری‌شده قابل جداسازی باشند.

## ۲. پشته فنی (خط مبنا)
- **Backend:** .NET 10 LTS، ASP.NET Core Minimal API، C#، EF Core 10، Npgsql
- **Database:** PostgreSQL 18
- **Frontend:** React، TypeScript (Strict)، Vite، React Router، TanStack Query، Tailwind CSS
- **Infra:** Docker Compose برای توسعه، Nginx، Serilog، Health Checks، Object Storage سازگار با S3 (در توسعه: ذخیره‌سازی محلی پشت Abstraction)

## ۳. لایه‌ها و جهت وابستگی

```
Api ─────────► Application ◄──── Infrastructure
Worker ──────► Application ◄──── Integrations
                   │
                   ▼
                Domain
```

- **Domain:** موجودیت‌ها، قوانین و رویدادهای دامنه. بدون وابستگی به EF Core، ASP.NET یا پلتفرم‌ها.
- **Application:** Use Caseها و **پورت‌ها** (Interfaceها) مانند `IPlatformAdapter`، `IEntitlementProvider`، `IOtpSender`، `IMediaStorage`.
- **Infrastructure:** Persistence، Storage، سرویس پیامک، رمزنگاری.
- **Integrations:** پیاده‌سازی پورت‌های Application برای ایتا و تلگرام. به Application وابسته است، نه برعکس.
- **Api و Worker:** Composition Root.

**قاعده:** `Abstractions` در `Integrations` وجود ندارد؛ پورت‌ها فقط در `Application` تعریف می‌شوند.

## ۴. مقیاس‌پذیری

### API
- بدون وضعیت (Stateless)؛ نشست با توکن یا کوکی مطابق ADR-0003.
- افزایش تعداد نمونه‌ها پشت Load Balancer.
- محدودیت نرخ در سطح کاربر و IP با Rate Limiting داخلی ASP.NET Core. در صورت نیاز توزیع‌شده، Redis بعداً اضافه می‌شود.
- Entitlementها با کش درون‌حافظه‌ای و TTL کوتاه خوانده شوند تا هر درخواست به دیتابیس نرود.

### Worker و انتشار
- Outbox روی PostgreSQL. Claim کردن کارها با `SELECT ... FOR UPDATE SKIP LOCKED` و Lease با مدت انقضا.
- چند نمونه Worker همزمان می‌توانند اجرا شوند، چون هر کار فقط یک‌بار Claim می‌شود.
- `ScheduledPublications` با ایندکس روی `(status, scheduled_at_utc)` جستجو شود. Partitioning بر اساس زمان فقط پس از اندازه‌گیری.
- محدودیت نرخ هر پلتفرم، هر حساب و هر کانال در زمان‌بند لحاظ شود.

### داده
- ایندکس‌ها بر مبنای Queryهای واقعی و پس از اندازه‌گیری.
- Connection pooling با Npgsql؛ در صورت نیاز PgBouncer.
- Read Replica برای گزارش‌ها در مقیاس بالاتر.

### فایل و رسانه
- فایل‌ها در Object Storage؛ دانلود از طریق CDN.
- کلید ذخیره‌سازی از نام فایل کاربر ساخته نشود.

### نقاط تنگنا (پیش‌بینی)
1. نرخ API پلتفرم‌ها و محدودیت‌های ربات یا حساب.
2. زمان‌بند انتشار در ساعت‌های پرتراکم.
3. فایل‌های رسانه و پهنای باند.
4. کش Entitlement در صورت تغییرات پرتکرار اشتراک.

**قاعده:** هر بهینه‌سازی پس از اندازه‌گیری با تست بار انجام شود. Redis، RabbitMQ و Partitioning فعلاً پیش‌فرض نیستند.

## ۵. جریان انتشار

1. کاربر محتوا و مقصد را انتخاب می‌کند.
2. API مجوز Workspace، دسترسی به کانال و Entitlement را بررسی می‌کند.
3. درخواست در یک Transaction ذخیره می‌شود، همراه با پیام Outbox.
4. Worker کار را Claim می‌کند و Adapter پلتفرم را اجرا می‌کند.
5. نتیجه، شناسه خارجی و زمان در `PublicationAttempt` ثبت می‌شود.
6. خطای موقت با Backoff تکرار می‌شود. خطای مجوز یا پشتیبانی‌نشده تکرار نمی‌شود.
7. اگر پاسخ قطعی نباشد (Timeout)، وضعیت `UnknownOutcome` می‌گیرد و Retry خودکار انجام نمی‌شود (ADR-0008).

## ۶. مدل داده (بخش‌های کلیدی)

| موجودیت | نکته |
|---|---|
| `User` | شماره تلفن به‌عنوان هویت وب؛ جدا از `PlatformAccount` |
| `PlatformAccount` | هویت کاربر در پیام‌رسان |
| `Workspace` / `WorkspaceMember` | مالکیت و نقش‌ها (Enum ثابت در MVP) |
| `Channel` | یکتایی بر مبنای (platform, external_id)؛ مالکیت بین Workspaceها مطابق ADR-0005 |
| `ChannelConnection` | مجوز عملیاتی؛ اطلاعات مجوز رمزنگاری‌شده |
| `Post` | وضعیت‌ها: Draft → Ready → Archived |
| `ScheduledPublication` | وضعیت‌ها: Scheduled → Queued → Processing → Published / Failed / Cancelled / UnknownOutcome |
| `PublicationAttempt` | وضعیت‌ها: Started → Succeeded / RetryableFailure / PermanentFailure / TimedOut |
| `FeatureDefinitions` | کاتالوگ کلیدهای قابلیت با نوع، merge_mode و فاز معرفی |
| `Plans` / `PlanVersions` / `PlanFeatureValues` | سطوح و نسخه‌های هر سطح با مقادیر هر قابلیت |
| `Subscriptions` | اشتراک Workspace با PlanVersion ثابت و بازه زمانی |
| `EntitlementGrants` | Grantهای دستی، Add-on و تبلیغاتی با تاریخ شروع و پایان |
| `UsageCounters` | شمارنده سهمیه‌ها به تفکیک دوره |
| `OtpRequest` | کد هش‌شده، انقضا، تعداد تلاش |
| `RefreshTokens` | هش‌شده؛ چرخش و ابطال |
| `IdempotencyKeys` | برای درخواست‌های تکراری کاربر و Worker |
| `PlatformCredentials` | رمزنگاری‌شده با نسخه کلید |
| `OutboxMessages`، `AuditLogs`، `MediaAssets`، `Notifications` | همان‌طور که در SRS آمده |

**قواعد:** هر جدول Workspace-scoped با `WorkspaceId` و ایندکس مناسب. زمان‌ها UTC. Soft Delete فقط جایی که دلیل دارد.

## ۷. موتور Entitlement

### حل مقدار (Resolution)
برای هر Workspace و کلید، مقدار نهایی از چهار سطح به ترتیب اولویت ساخته می‌شود (اصلاح‌شده در فاز ۰؛ روش ترکیب اولویت با `merge_mode=add` باید پیش از گام ۰٫۷ با مثال عددی در ADR-0013 نوشته شود):
1. Grantهای فعال دستی (`manual`) و تبلیغاتی (`promo`)
2. Add-onهای فعال (`addon`)
3. مقدار PlanVersion اشتراک فعال (`plan`)
4. پیش‌فرض کاتالوگ (بولی: `false`، عدد: `0`)

ادغام بر اساس `merge_mode` هر کلید انجام می‌شود: `override`، `add` یا `or`.

### Capability
مقدار نهایی قابلیت وقتی فعال است که Capability پلتفرم مقصد (در صورت وجود) هم `true` باشد. Capabilityها توسط هر Adapter در کد ثبت می‌شوند.

### اعمال در سرور
- `Require(featureKey)` برای قابلیت‌های بولی در Use Caseها.
- `Limit(featureKey, current)` برای سهمیه‌ها؛ افزایش `UsageCounters` در همان Transaction و با قفل سطر Workspace (`SELECT ... FOR UPDATE`) انجام می‌شود تا درخواست‌های همزمان از سقف عبور نکنند.
- کلید ناشناخته همیشه رد می‌شود.

### کش
- Snapshot هر Workspace در حافظه با TTL حدود ۶۰ ثانیه نگهداری می‌شود.
- هر تغییر سطح، Grant یا Subscription، نسخه Workspace را افزایش می‌دهد تا کش بی‌اعتبار شود.
- در مقیاس بالاتر این کش به Redis منتقل می‌شود (ADR-0011).

### API
`GET /api/workspaces/{id}/entitlements` یک Snapshot برمی‌گرداند که برای هر کلید، مقدار، وضعیت و دلیل محدودیت (`upgrade_required`، `platform_unsupported`، `quota_exceeded`، `suspended`) را دارد.

### کاهش سطح
الگوریتم در SRS بخش ۵.۲ تعریف شده است. کانال‌های معلق‌شده با ارتقا به‌صورت خودکار فعال می‌شوند.

### تست
- ماتریس جدولی: همه سطح‌ها × همه کلیدها.
- تست کلید ناشناخته (رد شود).
- تست همزمانی سهمیه (درخواست‌های موازی از سقف عبور نکنند).
- تست Downgrade و بازگشت.

## ۸. امنیت و ایزولاسیون
- هر Endpoint مجوز Workspace و نقش را در سرور بررسی می‌کند.
- تست‌های یکپارچه برای نشت داده بین Workspaceها الزامی است.
- Secret و کلید رمزنگاری خارج از Repository.
- توکن و کد OTP در Log یا Audit ثبت نمی‌شود.
- CORS محدود به Originهای مجاز.

## ۹. Frontend و پلتفرم‌ها
- یک کدبیس برای وب، Mini App ایتا و Mini App تلگرام.
- منطق پلتفرم در `platform/browser`، `platform/eitaa` و `platform/telegram` محدود می‌شود.
- در صورت نبود SDK، برنامه کرش نمی‌کند و حالت جایگزین نشان داده می‌شود.
- نمایش قفل اشتراک بر اساس Entitlement دریافتی از سرور.
- تقویم شمسی و ارقام لاتین در `shared/i18n` پیاده‌سازی می‌شود.

## ۱۰. تست
- Unit: قوانین دامنه، Entitlement و Use Caseها.
- Integration: PostgreSQL واقعی با Testcontainers (بدون Provider درون‌حافظه‌ای EF Core)، API، OTP، مرز Workspace.
- Architecture: وابستگی لایه‌ها با NetArchTest یا ArchUnitNET.
- Adapter: قرارداد تست با Fake قابل کنترل؛ Fake با اتصال واقعی اشتباه گرفته نشود.
- Load: سناریوی ۵۰۰ درخواست در ثانیه و ۵ هزار کاربر هم‌زمان.
