مهم: یک ریپوی جدید (یا ریپوی خالی) بساز؛ فایل‌های قدیمی Electron نباید کنارش باشند.
1) همه فایل‌ها را آپلود کن.
2) اگر .github آپلود نشد: workflow-for-github.yml را در GitHub باز کن، مداد را بزن، اسمش را به .github/workflows/build.yml تغییر بده، Commit.
3) Actions > Build Windows App > Run workflow > فایل BilliardSuite.exe را از Artifacts بگیر (داخل zip است).
4) نسخه جدید: در Releases یک تگ مثل v3.0.1 بساز؛ exe خودکار به Release اضافه می‌شود.
