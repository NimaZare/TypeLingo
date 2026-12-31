using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media.Imaging;

namespace TypeLingo;
public partial class MainWindow
{
    // Informational help only. It does not enable/disable detection or alter settings.
    void Guide()=>Dialog(L("راهنمای TypeLingo","TypeLingo guide"),(panel,dialog)=>{
        var guideDirection=english?FlowDirection.LeftToRight:FlowDirection.RightToLeft;
        panel.FlowDirection=guideDirection;
        // WPF mirrors the logical leading edge for RTL. TextAlignment.Left
        // means leading alignment in the mirrored TextBlock, not physical left.
        void GuideLeading(TextBlock text){text.FlowDirection=guideDirection;text.TextAlignment=TextAlignment.Left;}
        var intro=Paragraph(L("همه چیز برای شروع، انتخاب موتور مناسب و استفاده از ترجمه هنگام تایپ.",
            "Everything you need to get started, choose an engine and translate while typing."));
        intro.FontSize=17;GuideLeading(intro);panel.Children.Add(intro);
        var navigation=new UniformGrid{Columns=4,Margin=new Thickness(0,2,0,12),FlowDirection=guideDirection};
        panel.Children.Add(navigation);
        StackPanel Topic(string title,string shortTitle){
            var content=new StackPanel{Margin=new Thickness(10,5,10,8),FlowDirection=guideDirection};
            var frame=Frame(content);
            frame.Margin=new Thickness(0,0,0,12);
            var heading=Section(title);heading.FontSize=19;heading.Margin=new Thickness(4,6,4,10);
            GuideLeading(heading);content.Children.Add(heading);
            panel.Children.Add(frame);
            var jump=Choice(shortTitle);jump.FontSize=14;
            jump.Click+=(_,_)=>frame.BringIntoView();
            navigation.Children.Add(jump);
            return content;
        }
        void Entry(StackPanel target,string title,string description,bool latinTitle=false){
            var heading=Paragraph(title);
            heading.FontSize=16;heading.FontWeight=FontWeights.Bold;heading.Margin=new Thickness(7,8,7,2);
            GuideLeading(heading);
            if(latinTitle){
                heading.Inlines.Clear();
                heading.Inlines.Add(new System.Windows.Documents.Run(title){FlowDirection=FlowDirection.LeftToRight});
            }
            heading.Foreground=Ink("B4D7FF");target.Children.Add(heading);
            var text=Paragraph(description);text.FontSize=15; text.Margin=new Thickness(7,1,7,9);
            GuideLeading(text);
            target.Children.Add(text);
        }
        var start=Topic(L("شروع سریع","Quick start"),L("شروع سریع","Quick start"));
        Entry(start,L("۱. جهت و زمان مکث","1. Direction and pause"),L("در خانه جهت فارسی ↔ انگلیسی و زمان مکث تایپ را انتخاب کنید؛ پیش‌فرض یک ثانیه است. برای مقدار دلخواه به تنظیمات بروید.",
            "Choose Persian ↔ English and your typing pause on Home (one second by default). Set a custom delay in Settings."));
        Entry(start,L("۲. روشن‌سازی و تایپ","2. Enable and type"),L("کلید اصلی را روشن کنید، در یک کادر سازگار از برنامه‌های پشتیبانی‌شده تایپ کنید و مکث کنید. ترجمه جایگزین متن می‌شود؛ پس از تأیید یک‌باره اولین استفاده آنلاین، نیازی به مجوز جداگانه مرورگر یا کلید ترجمه نیست.",
            "Turn on the main switch, type in a compatible field in a supported app and pause. The translation replaces the draft. After the one-time online disclosure, no separate browser permission or translate hotkey is needed."));
        Entry(start,L("۳. اجرا در پس‌زمینه","3. Background use"),L("بستن پنجره برنامه را به کنار ساعت می‌فرستد. با یک کلیک چپ روی آیکون، خانه باز یا مخفی می‌شود؛ کلیک راست گزینه‌های سریع را نشان می‌دهد. اجرای خودکار با ویندوز و روشن بودن ترجمه هنگام اجرا در تنظیمات هستند.",
            "Closing hides the app in the system tray. Left-click its icon to show Home or hide the window; right-click for quick actions. Windows startup and translation at launch are in Settings."));

        var modes=Topic(L("حالت‌های ترجمه","Translation modes"),L("حالت ترجمه","Modes"));
        Entry(modes,L("خودکار (پیشنهادی)","Automatic (recommended)"),L("ابتدا مسیر آنلاین انتخاب‌شده امتحان می‌شود. اگر ترجمه اینترنتی انجام نشود و بسته مناسب نصب باشد، موتور آفلاین استفاده می‌شود.",
            "Tries the selected online route first. If online translation fails and the matching pack is installed, it uses the offline engine."));
        Entry(modes,L("آنلاین","Online"),L("فقط موتور یا مسیر اینترنتی انتخاب‌شده استفاده می‌شود؛ این حالت به موتور آفلاین منتقل نمی‌شود.",
            "Uses only the selected online engine or route; never falls back to the offline engine."));
        Entry(modes,L("آفلاین","Offline"),L("ترجمه با Argos روی رایانه انجام می‌شود. به بسته زبان متناسب با جهت ترجمه نیاز دارد؛ هیچ متن ترجمه‌ای به اینترنت ارسال نمی‌شود.",
            "Translates locally using Argos. The matching language pack must be installed; no translation text is sent online."));

        var engines=Topic(L("موتورهای ترجمه و معنی ترکیب آن‌ها","Translation engines and fallback"),L("موتورها","Engines"));
        Entry(engines,"Google Translate",L("موتور اینترنتی گوگل، به‌عنوان گزینه اول پیشنهادی. اتصال بدون کلید در این نسخه از مسیر غیررسمی است، بنابراین دسترسی و پایداری تضمین‌شده نیست.",
            "The recommended first online engine. TypeLingo uses a keyless unofficial endpoint; availability and reliability are not guaranteed."),true);
        Entry(engines,"MyMemory",L("موتور اینترنتی مبتنی بر حافظه ترجمه؛ از ترجمه‌های موجود و سرویس ترجمه استفاده می‌کند. حداکثر متن هر درخواست در این نسخه ۵۰۰ بایت UTF-8 است و سرویس محدودیت مصرف دارد.",
            "An online translation-memory service that may reuse existing translations. This build limits each request to 500 UTF-8 bytes; service quotas apply."),true);
        Entry(engines,"Google → MyMemory  •  Google / MyMemory",L("این ترکیب به معنای ارسال هم‌زمان به دو موتور یا ادغام ترجمه‌ها نیست: اول گوگل امتحان می‌شود؛ اگر خطا یا پاسخ نامعتبر داشته باشد، MyMemory امتحان می‌شود. در حالت خودکار، اگر مسیر آنلاین ناموفق باشد، Argos نصب‌شده گزینه بعدی است.",
            "These names indicate sequential fallback, not two simultaneous engines or merged results: Google first, then MyMemory if Google fails or returns an invalid response. In Automatic mode an installed Argos pack is the final fallback."),true);
        Entry(engines,L("پیش‌فرض پیشنهادی و انتخاب دستی","Recommended default and manual choice"),L("پیش‌فرض در حالت خودکار Google → MyMemory و در حالت آنلاین فقط گوگل است. در تنظیمات می‌توانید گوگل، MyMemory یا مسیر ترکیبی را مستقل انتخاب کنید. انتخاب آفلاین همیشه این موتورهای اینترنتی را کنار می‌گذارد.",
            "The default is Google → MyMemory in Automatic, and Google only in Online. Settings lets you choose either provider or the fallback route. Offline always bypasses online engines."));
        Entry(engines,"Proton Translate",L("در مترجم داخلی فقط لینک نسخه وب رایگان در دسترس است. API رسمی پروتون به طرح واجد شرایط و کلید نیاز دارد؛ برنامه متن را خودکار به پروتون ارسال نمی‌کند.",
            "The manual translator offers a free web link only. The official Proton API requires a qualifying plan and key; TypeLingo does not automatically send text to Proton."),true);

        var packs=Topic(L("بسته‌های زبان آفلاین","Offline language packs"),L("بسته‌های زبان","Language packs"));
        Entry(packs,L("نصب و مدیریت","Installation and management"),L("در بسته‌های زبان، جهت موردنیاز فارسی به انگلیسی یا انگلیسی به فارسی را نصب کنید؛ هر جهت بسته جداگانه دارد. دانلود قابل توقف و ادامه است. می‌توانید بسته معتبر را از فایل نصب کنید، دوباره نصب یا حذف کنید.",
            "Install the desired Persian-to-English or English-to-Persian direction in Language packs. Each direction uses its own pack. Downloads can pause and resume; you can also import, reinstall or remove a valid pack."));
        Entry(packs,L("ترجمه محلی","Local translation"),L("Argos مدل را در اولین استفاده بارگذاری می‌کند؛ پس از دو دقیقه بیکاری موتور از حافظه خارج می‌شود. کیفیت ترجمه ممکن است با موتور آنلاین متفاوت باشد.",
            "Argos loads the model on first use and unloads its worker after two idle minutes. Output quality may differ from online engines."));

        var colors=Topic(L("راهنمای رنگ آیکون کنار ساعت","System tray icon colors"),L("رنگ آیکون","Icon colors"));
        void Legend(string asset,string description){
            // Leading edge follows the language: icon on right in Persian, left in English.
            var row=new Grid{Margin=new Thickness(0,5,0,5),FlowDirection=guideDirection};
            row.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(44)});
            row.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1,GridUnitType.Star)});
            var icon=new Image{Source=ImageAsset(asset),Width=34,Height=28,HorizontalAlignment=HorizontalAlignment.Center};
            Grid.SetColumn(icon,0);row.Children.Add(icon);
            var text=new TextBlock{Text=description,FontSize=16,Foreground=TextInk,TextWrapping=TextWrapping.Wrap,
                FlowDirection=guideDirection,TextAlignment=TextAlignment.Left,
                HorizontalAlignment=HorizontalAlignment.Stretch,
                VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(8,0,8,0)};
            Grid.SetColumn(text,1);row.Children.Add(text);
            colors.Children.Add(row);
        }
        Legend("gray",L("ترجمه خاموش است","Translation is off"));
        Legend("blue",L("موتور آفلاین فعال است","Offline engine active"));
        Legend("orange",L("در حال تایپ یا پردازش ترجمه","Editing or translating"));
        Legend("green",L("مکث تایپ یا موتور آنلاین فعال","Typing pause or online engine active"));
        Legend("red",L("خطا تا تایپ بعدی","Error until the next edit"));
        var hover=Paragraph(L("برای مشاهده وضعیت دقیق‌تر، نشانگر ماوس را روی آیکون نگه دارید.",
            "Hover over the tray icon for more detailed status."));
        hover.FontSize=14;GuideLeading(hover);colors.Children.Add(hover);

        var typing=Topic(L("میانبرها و ادامه تایپ","Shortcuts and continued typing"),L("میانبرها","Shortcuts"));
        Entry(typing,L("میانبرهای قابل تغییر","Customizable shortcuts"),L("در بخش میانبرها می‌توانید کلیدهای روشن‌سازی، خاموش‌سازی، جابه‌جایی زبان، بازگرداندن متن و ترجمه انتخاب را شخصی‌سازی کنید. نگه داشتن ترجمه روشن برای تایپ خودکار کافی است.",
            "Customize enable, disable, swap, undo and selected-text translation in Shortcuts. Leaving translation enabled is enough for automatic typing translation."));
        Entry(typing,L("ادامه تایپ و بازگردانی","Continue typing and undo"),L("پس از ترجمه می‌توانید به نوشتن ادامه دهید؛ نشانگر به انتهای متن منتقل می‌شود. ویرایش‌های دستی حفظ می‌شوند و میانبر بازگردانی پیش‌فرض Ctrl+Shift+F9 متن قبلی همان کادر را بازمی‌گرداند.",
            "Continue typing after translation; the caret moves to the end. Manual edits are preserved and the default Ctrl+Shift+F9 undo restores the previous draft in the same field."));

        Entry(typing,L("ترجمه متن انتخاب‌شده","Translate selected text"),L("اگر کادر با ترجمه مستقیم سازگار نیست، متن را انتخاب کنید و Ctrl+Shift+F10 را بزنید. در صورت امکان خواندن انتخاب، مترجم باز می‌شود و ترجمه را نمایش می‌دهد. هیچ متنی خودکار در کادر اصلی جایگزین نمی‌شود؛ Clipboard نیز دست‌نخورده می‌ماند مگر خودتان کپی کنید.",
            "If a field does not support direct replacement, select text and press Ctrl+Shift+F10. If the accessible selection is readable, the translator opens and displays the result. Nothing is replaced in the original field; the clipboard is unchanged unless you choose Copy."));
        Entry(typing,L("صرفه‌جویی باتری","Battery saver"),L("در تنظیمات حالت صرفه‌جویی را روشن کنید تا بررسی‌های بیکاری کمتر، موتور آفلاین حداکثر دو رشته CPU و آزادسازی حافظه پس از یک دقیقه بیکاری داشته باشد.",
            "Enable Battery saver in Settings for fewer idle checks, up to two offline CPU threads and model release after one idle minute."));
        var care=Topic(L("نکات استفاده مطمئن","Safe use"),L("نکات استفاده","Safe use"));
        Entry(care,L("ارسال متن در حالت اینترنتی","Online text transmission"),L("در حالت آنلاین یا خودکار، متن کادرهای سازگار می‌تواند برای موتور اینترنتی انتخاب‌شده ارسال شود. حالت آفلاین متن را روی دستگاه نگه می‌دارد.",
            "In Online or Automatic mode eligible field text may be sent to the selected online provider. Offline keeps translation text on your device."));
        Entry(care,L("تأیید یک‌باره دسترسی آنلاین","One-time online authorization"),L("نخستین استفاده از ترجمه اینترنتی نیازمند تأیید شفاف ارسال متن به Google Translate و MyMemory است. تأیید ذخیره می‌شود؛ می‌توانید آن را در تنظیمات لغو کنید. آفلاین بدون تأیید کار می‌کند.",
            "First online use requires informed acceptance of sending text to Google Translate and MyMemory. The choice is saved and can be revoked in Settings. Offline needs no online authorization."));
        Entry(care,L("برنامه‌های مستثنا","Excluded applications"),L("در بخش استثنای برنامه‌ها در تنظیمات، نام فایل اجرایی برنامه‌ای که نمی‌خواهید ترجمه شود اضافه کنید. می‌توانید هر استثنا را حذف کنید؛ کادرهای سازگار سایر برنامه‌ها به‌طور عادی فعال هستند.",
            "In Settings, add an executable name to App exclusions to stop automatic translation in that app. Remove it to restore compatibility; other supported apps remain enabled."));
        Entry(care,L("محافظت از لینک و کد","URL and code protection"),L("در صورت تشخیص لینک، ایمیل، نام کاربری، اطلاعات عددی حساس، رمز یا کد برنامه‌نویسی، کل متن ترجمه نمی‌شود تا اطلاعات اصلی بدون تغییر بماند. کادرهای بدون مشخصات کافی نیز پردازش نمی‌شوند.",
            "If a link, email, handle, sensitive number, secret or programming code is recognized, the whole draft is skipped and preserved. Fields without enough identifying metadata are also skipped."));
        Entry(care,L("اطلاعات حساس","Sensitive information"),L("کادرهای رمز، ایمیل، تلفن و کدهای قابل‌تشخیص محافظت می‌شوند؛ تشخیص تمام کادرهای حساس تضمین‌شده نیست. پیش از کار با اطلاعات خصوصی ترجمه را خاموش کنید. برنامه تاریخچه تایپ را روی دیسک ذخیره نمی‌کند.",
            "Recognizable password, email, phone and verification fields are excluded; not every sensitive field can be detected. Turn translation off before working with private information. The app does not save a typing history to disk."));

        var troubleshooting=Topic(L("اگر ترجمه انجام نشد","Troubleshooting"),L("رفع مشکل","Troubleshooting"));
        Entry(troubleshooting,L("سازگاری کادرها","Supported fields"),L("مسیر تشخیص برای Chrome، Firefox، Edge، Telegram، ChatGPT، WhatsApp، Discord، Notepad، Word، Outlook، VS Code و Slack گسترش یافته است. فقط کادرهای امن و قابل‌ویرایش با دسترس‌پذیری ویندوز ترجمه مستقیم می‌شوند؛ پشتیبانی تمام ویرایشگرها تضمین‌شده نیست. برای کادرهای ناسازگار از ترجمه انتخاب یا مترجم دستی استفاده کنید.",
            "The compatibility path covers Chrome, Firefox, Edge, Telegram, ChatGPT, WhatsApp, Discord, Notepad, Word, Outlook, VS Code and Slack. Direct replacement requires safe, writable Windows-accessible fields; not every editor is supported. For unsupported controls try selected-text translation or the manual translator."));
        Entry(troubleshooting,L("اتصال، محدودیت متن و خطا","Connection, text limits and errors"),L("اگر آیکون قرمز شد، اتصال، موتور و بسته زبان را بررسی کنید. متن خیلی بلند را کوتاه کنید؛ سقف کلی هر درخواست ۱۰۰۰ واحد UTF-16 است. تایپ جدید دوباره تلاش می‌کند.",
            "If the icon turns red, check your connection, engine and language pack. Shorten long text; the general request limit is 1,000 UTF-16 units. A new edit starts another attempt."));
    },"guide");
}
