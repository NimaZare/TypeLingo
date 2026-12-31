# TypeLingo
**Think in your language. Type in any language.**

This is the installed or portable application package, not the complete source tree. The full project documentation, demonstration, contribution guide and source archive are on the [TypeLingo GitHub repository](https://github.com/NimaZare/TypeLingo).

## Quick start

- **Windows x64:** If using the setup installer, open TypeLingo from Start. For the portable package, extract the entire ZIP into a writable folder and run TypeLingo.exe; do not extract only the EXE.
- **Linux x64:** Native DEB/RPM installation adds a TypeLingo launcher. For the tarball, extract the full directory, install the distro GTK3/Python/AT-SPI dependencies described in [Linux Installation](LINUX-INSTALL.md), then run `./typelingo`. See [Linux client documentation](linux/README.md) for the current preview's capabilities.
- Choose your direction, mode and pause length in Home or Settings. Offline mode requires the matching language packs. Linux uses an additional compatible Python environment for the offline CPU worker; see the Linux guide.
- Online translation transmits eligible drafts to the chosen external translation engine; read the consent text before enabling it. Sensitive fields are skipped where detectable, but cannot be guaranteed in all programs.
- Enable translation only when you want compatible fields to translate after a typing pause. Unsupported or ambiguous controls are skipped; see platform limitations and tested capabilities in [Compatibility](COMPATIBILITY.md).

## Safety and updates

Use releases produced by [GitHub Actions](https://github.com/NimaZare/TypeLingo/releases), verify SHA256SUMS.txt, and check the public GitHub artifact attestation when available. Windows executables and standalone Linux packages are not digitally code-signed. Do not bypass your operating system's security warnings. Close TypeLingo before upgrading, and retain or delete your local preference and model data only intentionally.

- [Privacy](PRIVACY.md)
- [Security](SECURITY.md)
- [Changes](CHANGELOG.md)
- [MIT license](LICENSE)

---

<div dir="rtl">

## راهنمای سریع فارسی

این بسته برای اجرای برنامه است. مستندات کامل، تصاویر، سورس و راهنمای مشارکت در [مخزن رسمی پروژه](https://github.com/NimaZare/TypeLingo) قرار دارد.

- **ویندوز x64:** پس از نصب برنامه را از منوی Start اجرا کنید. برای نسخه قابل حمل، ابتدا تمام فایل‌های ZIP را استخراج کرده و سپس TypeLingo.exe را اجرا کنید.
- **لینوکس x64:** بسته‌های DEB و RPM میانبر برنامه را به منو اضافه می‌کنند. برای نسخه قابل حمل، وابستگی‌های سیستم و روش راه‌اندازی در [راهنمای نصب لینوکس](LINUX-INSTALL.md) توضیح داده شده‌اند. امکانات و محدودیت‌های نسخه لینوکس در [راهنمای لینوکس](linux/README.md) درج شده‌اند.
- زبان مبدأ و مقصد، حالت ترجمه و زمان مکث را تنظیم کنید. ترجمه آفلاین به بسته زبان و در لینوکس به محیط پایتون مخصوص موتور محلی نیاز دارد.
- قبل از فعال‌سازی آنلاین، توضیح ارسال متن به سرویس ترجمه را بخوانید. تشخیص کادرهای حساس در همه برنامه‌ها تضمین‌شده نیست.
- قبل از نصب، صحت فایل دریافتی را با SHA256SUMS.txt بررسی کنید. نسخه‌های اجرایی به‌صورت مستقل امضای دیجیتال کد ندارند. هنگام ارتقا برنامه را ببندید.

[حریم خصوصی](PRIVACY.md) · [امنیت](SECURITY.md) · [سازگاری](COMPATIBILITY.md) · [تغییرات](CHANGELOG.md) · [مجوز](LICENSE)

</div>
