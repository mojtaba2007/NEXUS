# لاگ، شناسه همبستگی، سلامت و OpenAPI (گام ۰٫۸)

- **لاگ (Serilog):** در Development کنسول خوانا؛ در بقیه محیط‌ها هر خط یک JSON فشرده. هر خط `Application`، `Environment` و `CorrelationId` دارد. متن SQL فقط از سطح Warning به بالا لاگ می‌شود. هرگز توکن، کد OTP یا رمز را به لاگ نده.
- **شناسه همبستگی:** هدر `X-Correlation-ID` (حداکثر ۶۴ نویسه از حروف و ارقام و `-_.`) پذیرفته و در پاسخ برگردانده می‌شود؛ اگر نبود یا نامعتبر بود، ساخته می‌شود. همان شناسه در `audit_logs` و در فیلد `correlationId` خطاهای Problem Details می‌آید.
- **خطاها:** پاسخ‌های خطا به‌صورت `application/problem+json` هستند و جزئیات داخلی افشا نمی‌شود.
- **سلامت:** Api روی پورت خودش و Worker به‌صورت پیش‌فرض روی `http://127.0.0.1:5100` (تغییر با `ASPNETCORE_URLS`):
  `/health/live` (فقط زنده‌بودن پروسه) و `/health/ready` (نیازمند PostgreSQL).
- **OpenAPI:** فقط در Development در `/openapi/v1.json`.
- **پشت Nginx:** `ForwardedHeaders__KnownProxies__0=<IP پروکسی>` را تنظیم کن، وگرنه Rate Limit بر اساس IP پروکسی کار می‌کند. Nginx باید `X-Forwarded-For` و `X-Forwarded-Proto` را بفرستد.
