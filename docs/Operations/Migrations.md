# Migrationهای EF Core

Migrationها در `src/Nexus.Infrastructure/Persistence/Migrations` ذخیره می‌شوند. اجرای خودکار در Startup **انجام نمی‌شود**.

## یک‌بار: نصب ابزار
```bash
dotnet new tool-manifest
dotnet tool install dotnet-ef --version "10.*"
```

## ساخت Migration جدید
```bash
dotnet ef migrations add <Name> \
  --project src/Nexus.Infrastructure \
  --startup-project src/Nexus.Api \
  --output-dir Persistence/Migrations
```
ساخت Migration به دیتابیس وصل نمی‌شود (`NexusDbContextFactory` فقط یک رشته اتصال نمایشی دارد).

## اعمال روی دیتابیس محلی
```bash
dotnet ef database update --project src/Nexus.Infrastructure --startup-project src/Nexus.Api \
  --connection "Host=localhost;Port=5432;Database=nexus;Username=nexus;Password=<رمز محلی>"
```

## Staging و Production
اسکریپت SQL بساز، بازبینی کن، سپس در فرایند استقرار اجرا کن:
```bash
dotnet ef migrations script --idempotent --project src/Nexus.Infrastructure --startup-project src/Nexus.Api -o nexus.sql
```

## قاعده
هر تغییر مدل باید Migration داشته باشد؛ تست `Migrations_match_the_current_model` در صورت فراموشی شکست می‌خورد.
