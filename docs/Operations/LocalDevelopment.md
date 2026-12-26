# اجرای محلی (Development)

## پیش‌نیاز
.NET SDK 10 و Docker.

## ۱. دیتابیس
```powershell
cp deploy/docker/.env.example deploy/docker/.env      # POSTGRES_PASSWORD را پر کن (فایل در Git نیست)
docker compose -f deploy/docker/compose.dev.yaml --env-file deploy/docker/.env up -d
docker compose -f deploy/docker/compose.dev.yaml --env-file deploy/docker/.env ps   # باید healthy باشد
```
رمز فقط بار اول ساخت Volume اعمال می‌شود؛ برای تغییرش `down -v` (داده توسعه پاک می‌شود).

## ۲. Secrets (بدون Commit)
Api و Worker یک `UserSecretsId` مشترک دارند. دستورها را **یکی‌یکی** اجرا کن. کلیدها حداقل ۳۲ بایت تصادفی و متفاوت‌اند.

PowerShell 7:
```powershell
$key1 = [Convert]::ToBase64String([System.Security.Cryptography.RandomNumberGenerator]::GetBytes(32))
```
Windows PowerShell 5.1 (متد بالا وجود ندارد):
```powershell
$rng = [System.Security.Cryptography.RandomNumberGenerator]::Create()
$b = New-Object byte[] 32; $rng.GetBytes($b); $key1 = [Convert]::ToBase64String($b)
```
همین را برای `$key2` تکرار کن، سپس:
```powershell
dotnet user-secrets set "Auth:JwtSigningKey" $key1 --project src/Nexus.Api
dotnet user-secrets set "Auth:TokenHashKey" $key2 --project src/Nexus.Api
dotnet user-secrets set "Database:ConnectionString" "Host=localhost;Port=5432;Database=nexus;Username=nexus;Password=<رمز .env>" --project src/Nexus.Api
dotnet user-secrets list --project src/Nexus.Api
```
`<` و `>` را ننویس؛ فقط رمز. اگر رمز `;` یا `=` دارد، رشته اتصال خراب می‌شود.

## ۳. اجرا
```powershell
dotnet run --project src/Nexus.Api      # http://127.0.0.1:5000
dotnet run --project src/Nexus.Worker   # http://127.0.0.1:5100
curl http://127.0.0.1:5000/health/live   # ۲۰۰ حتی بدون دیتابیس
curl http://127.0.0.1:5000/health/ready  # ۲۰۰ فقط با PostgreSQL؛ وگرنه ۵۰۳
```
پورت اشغال است؟ `applicationUrl` را در `Properties/launchSettings.json` همان پروژه عوض کن. تنظیمات فقط هنگام شروع خوانده می‌شوند (بعد از تغییر Secret، پروژه را دوباره اجرا کن). در Development کد OTP روی کنسول Api چاپ می‌شود (`[DEV ONLY]`).

## ۴. تست
```powershell
dotnet test                               # همه (تست‌های دیتابیس به Docker نیاز دارند)
dotnet test tests/Nexus.ArchitectureTests
dotnet test tests/Nexus.UnitTests
```

## ۵. Migration
دستورها در `Migrations.md`. فایل‌های `Persistence/Migrations` تولیدشده‌اند و از تحلیل‌گر کنار گذاشته شده‌اند (`.editorconfig`).

## API فاز ۰
```
POST /api/auth/otp/request   {"phoneNumber":"09121234567"}                   -> 202
POST /api/auth/otp/verify    {"phoneNumber":"...","code":"123456"}           -> 200 {accessToken} + کوکی HttpOnly nexus_refresh
POST /api/auth/refresh       (کوکی)                                          -> 200 چرخش توکن
POST /api/auth/logout        (کوکی)                                          -> 204
GET  /api/me                 Authorization: Bearer <accessToken>
POST   /api/workspaces                         {"name":"..."}                -> 201 (سازنده Owner است)
GET    /api/workspaces                                                       -> فهرست Workspaceهای من
GET    /api/workspaces/{id}                                                  -> 200 یا 404 برای غیرعضو
GET    /api/workspaces/{id}/entitlements                                     -> value، enabled، unlimited، reason
GET    /api/workspaces/{id}/members                                          -> شماره تلفن فقط برای Owner و Admin
POST   /api/workspaces/{id}/members            {"phoneNumber":"...","role":"Editor"}
PUT    /api/workspaces/{id}/members/{userId}   {"role":"Viewer"}
DELETE /api/workspaces/{id}/members/{userId}                                 -> 204
```
محدودیت‌ها: یک OTP در ۶۰ ثانیه و ۵ در ساعت برای هر شماره؛ اعتبار کد ۲ دقیقه و ۵ تلاش؛ بازپخش Refresh Token قدیمی کل نشست را باطل می‌کند. افزودن عضو فقط برای کاربر ثبت‌شده و در سقف `team.members.max` سطح (سطح `free` یک عضو دارد؛ برای آزمایش یک ردیف در `entitlement_grants` بساز). نقش Owner از این مسیرها اعطا یا حذف نمی‌شود.
لاگ و OpenAPI و پشت Nginx: `Observability.md`.
