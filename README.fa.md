<div align="center" dir="rtl">

<img src="src/TypeLingo.App/Assets/brand.png" width="88" alt="TypeLingo"/>

# TypeLingo

**Think in your language. Type in any language.**

**به زبان خودت فکر کن، به هر زبانی بنویس.**

تایپ کن، کمی مکث کن و به زبان مقصد ادامه بده؛ بدون جابه‌جایی دائمی بین پنجره‌ها.

[![نسخه](https://img.shields.io/badge/release-1.0.0-7C3AED?style=for-the-badge)](CHANGELOG.md)
[![Windows](https://img.shields.io/badge/Windows-x64-0078D4?style=for-the-badge&logo=windows)](COMPATIBILITY.md)
[![Linux](https://img.shields.io/badge/Linux-x64%20preview-F59E0B?style=for-the-badge&logo=linux)](linux/README.md)
[![MIT](https://img.shields.io/badge/License-MIT-22C55E?style=for-the-badge)](LICENSE)

[**دانلود TypeLingo**](../../releases) · [English 🇬🇧](README.md)

<img src="assets/screenshots/typelingo-engine-demo.gif" width="900" alt="TypeLingo: actual translation monitor test showing typing, pause and translation"/>

نمایش تصویری یک آزمون واقعی موتور و زمان‌سنج ترجمه با کادر آزمایشی؛ ضبط رابط دسکتاپ نیست.

<img src="assets/screenshots/typelingo-hero-fa.png" width="900" alt="رابط واقعی فارسی TypeLingo در ویندوز با طراحی Aurora Glass"/>

نمای واقعی نسخه ویندوز، ارائه‌شده در قاب معرفی برنامه.

</div>

## امکانات نسخه ویندوز

- ⚡ ترجمه خودکار پس از مکث تایپ، حفظ ویرایش دستی، ادامه تایپ، انتقال نشانگر به انتهای متن و بازگردانی.
- 🌐 حالت خودکار، آنلاین و آفلاین با Google Translate، MyMemory و مدل‌های محلی Argos.
- 📦 نصب، حذف، توقف و ادامه دانلود و ورود بسته‌های فارسی ↔ انگلیسی با بررسی صحت فایل.
- 🧠 ترجمه متن انتخاب‌شده در کادرهای ناسازگار، بدون دست‌کاری خودکار Clipboard.
- 🛡️ تأیید یک‌باره ارسال آنلاین، استثنای برنامه‌ها و محافظت از متن و کادرهای حساس قابل‌تشخیص، بدون تاریخچه یا آمارگیری.
- 🎨 رابط Aurora Glass فارسی و انگلیسی، تم روشن/تیره/سیستم، راهنما و پنجره جمع‌وجور.
- 🔧 میانبرهای قابل‌تغییر، راهنمای رنگ آیکون‌ها، زمان مکث، اجرای اختیاری با ویندوز و صرفه‌جویی باتری.
- 🐧 کلاینت لینوکس x64 با دامنه سازگاری مستقل و محدود؛ [راهنمای Linux](linux/README.md).

## شروع سریع

۱. در ویندوز فایل Setup x64 را از [Releases](../../releases) دریافت کنید یا نسخه Portable را کامل استخراج و TypeLingo.exe را اجرا کنید. در لینوکس [راهنمای نصب بسته مخصوص توزیع](linux/README.md) را ببینید.

۲. جهت ترجمه و حالت و زمان مکث را انتخاب و ترجمه را روشن کنید. اولین استفاده آنلاین به تأیید ارسال متن نیاز دارد.

۳. در کادر سازگار تایپ کنید و مکث کنید؛ سپس به تایپ ادامه دهید. برای ترجمه محلی ابتدا بسته جهت موردنظر را نصب کنید.

| میانبر پیش‌فرض ویندوز | عملکرد |
|---|---|
| Ctrl + Win + T | فعال‌سازی |
| Ctrl + Win + Esc | غیرفعال‌سازی |
| Ctrl + Win + S | تغییر جهت |
| Ctrl + Shift + F9 | بازگردانی |
| Ctrl + Shift + F10 | ترجمه متن انتخاب‌شده |

میانبرهای ویندوز قابل‌تغییرند. قابلیت میانبر و سازگاری در لینوکس به محیط دسکتاپ بستگی دارد.

## حالت‌های ترجمه

- **خودکار:** گوگل، در صورت خطا MyMemory و سپس بسته آفلاین نصب‌شده.
- **آنلاین:** صرفاً مسیر اینترنتی منتخب.
- **آفلاین:** پردازش محلی، بدون ارسال متن به موتور اینترنتی.

گوگل از مسیر غیررسمی بدون کلید استفاده می‌کند و پایداری آن تضمین نمی‌شود. MyMemory محدودیت درخواست دارد. Proton فعلاً فقط لینک وب است.

**نکته:** محافظت از داده‌های حساس کامل نیست؛ پیش از ورود اطلاعات محرمانه ترجمه را خاموش کنید. [حریم خصوصی](PRIVACY.md) · [امنیت](SECURITY.md).

## سیستم‌عامل‌ها

| سیستم | وضعیت |
|---|---|
| Windows 10/11 x64 | نرم‌افزار اصلی با UI Automation |
| Linux x64 | کلاینت جداگانه با سازگاری محدود و مستند |
| macOS | در نقشه راه |

در ویندوز مسیرهای سازگاری برای Chrome، Firefox، Edge، Telegram، ChatGPT، WhatsApp، Discord، Notepad، Word، Outlook، VS Code و Slack وجود دارند. ترجمه مستقیم به کادر امن و قابل نوشتن نیاز دارد؛ همه کادرها تضمین نمی‌شوند. [جدول سازگاری](COMPATIBILITY.md). لینوکس فعلاً مرورگرها، ترمینال، ویرایشگرهای کد و کادرهای ناشناخته یا حساس را رد می‌کند و به کادر متنی قابل‌نوشتن و قابل‌شناسایی در AT-SPI نیاز دارد. سازگاری Wayland به محیط بستگی دارد؛ همه امکانات ویندوز عیناً در لینوکس وجود ندارند.

## انتشار قابل اعتماد

همه خروجی‌های رسمی توسط GitHub Actions از تگ Git و پس از موفقیت تست‌ها ساخته می‌شوند.

| خروجی | توضیح |
|---|---|
| TypeLingo-1.0.0-Setup-x64.exe | نصب و ارتقای ویندوز |
| TypeLingo-1.0.0-Portable-x64.zip | ویندوز قابل حمل |
| TypeLingo-1.0.0-Linux-amd64.deb | خانواده Ubuntu، Debian و Mint |
| TypeLingo-1.0.0-Linux-x86_64.rpm | خانواده Fedora/RPM |
| TypeLingo-1.0.0-Linux-x64.tar.gz | بسته قابل حمل لینوکس با پیش‌نیازهای سیستمی |
| TypeLingo-1.0.0-Source.zip | سورس دقیق تگ |
| SHA256SUMS.txt | بررسی صحت تمام بسته‌ها |

در ویندوز:

~~~powershell
Get-FileHash .\TypeLingo-1.0.0-Setup-x64.exe -Algorithm SHA256
~~~

در لینوکس:

~~~bash
sha256sum TypeLingo-1.0.0-Linux-amd64.deb
~~~

هش را با SHA256SUMS مقایسه کنید. GitHub در مخزن عمومی منشأ ساخت را نیز تأیید می‌کند. فایل‌های ویندوز امضای Authenticode ندارند؛ حفاظت سیستم را خاموش نکنید. [آموزش ساخت و انتشار کامل](docs/RELEASE.md).

## مشارکت و حمایت

TypeLingo متن‌باز با مجوز [MIT](LICENSE) است. توسعه‌دهنده: **Nima Zare** · [وب‌سایت](https://nimazare.ir/).

با ستاره‌دادن به پروژه، معرفی آن، مشارکت در کد و گزارش اشکال کمک کنید. لینک ویژه حمایت مالی هنوز تنظیم نشده است.

[تغییرات](CHANGELOG.md) · [مشارکت](CONTRIBUTING.md) · [معماری](docs/ARCHITECTURE.md) · [مجوزهای وابستگی‌ها](docs/THIRD-PARTY.md)
