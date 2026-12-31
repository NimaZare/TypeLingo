> Historical v0.8 implementation notes; current build paths and release instructions are in [README](../README.md) and [RELEASE](RELEASE.md).

# TypeLingo

**Think in your language. Type in any language.**

Nima Zare · MIT · Windows 10/11 x64 · WPF · .NET 10

## 0.8.0 preview — Performance and compatible application fields

Extract the complete Windows archive, then run TypeLingo.exe. Keep all adjacent files. No separate .NET install required. This preview is unsigned.

برای اولین استفاده آنلاین، توضیح ارسال متن را یک‌بار تأیید کنید یا حالت آفلاین را انتخاب کنید. دکمهٔ اصلی ترجمه را روشن کنید و FieldTest.html را در Chrome، Firefox یا Edge باز کنید. نیازی به مجوز جداگانه مرورگر نیست. آیکون هنگام تایپ و پردازش نارنجی، هنگام مکث یا ترجمه آنلاین سبز و هنگام کار موتور آفلاین آبی است. فقط از اطلاعات ساختگی برای تست استفاده کنید.

For the first online use, accept the one-time disclosure (or select Offline). Enable the main switch, then open FieldTest.html in Chrome, Firefox or Edge. Use dummy input only. Orange indicates edits/processing; green indicates the typing pause or online-ready state; blue indicates the offline engine. Red stays until a new edit. Switching away before the deadline should cancel a pending pause. Test all three browsers with the tray icon visible. Close and relaunch to confirm the translation-at-launch setting applies.

- On fresh installs Ctrl+Win+T enables and Ctrl+Win+Esc disables the preview preference when available. Existing settings are retained. The default Windows preset adds Ctrl+Win+S to swap languages if it can be registered. In the alternative presets Ctrl+Alt+T or Ctrl+Shift+T toggles; Ctrl+Alt/Shift+L swaps. Shortcuts lets you disable globally, choose a preset or independently configure Enable/Toggle, Disable, Swap and Undo. Conflicting duplicate gestures are rejected and OS-reserved gestures are labeled unavailable. Ctrl+Shift+F9 remains the default Undo.
- Minimize or close to hide. Single-click the tray icon to toggle: a visible window hides to the tray; a hidden window opens on Home. Settings offers optional per-user startup with Windows (disabled until you enable it) and a separate translation-at-launch preference (default off). These two options are **only in Settings**, never in Shortcuts. Turning on translation automatically enables eligible fields in recognized compatible applications. Portable paths must remain valid; turn off the startup setting before moving the application. Right-click for Enable/Disable, language swap, translation mode and Exit (خروج); single left-click opens Home for the other pages.
- Select online, automatic or offline and adjust the pause from 200 to 3000 ms. Offline mode prevents online translation. Install one language pack per direction.

## Offline translation

در «بسته‌های زبان» جهت موردنیاز را دانلود کنید یا فایل همان بسته را وارد کنید. سپس حالت «آفلاین» را انتخاب کنید. بسته‌های دو جهت مستقل‌اند. در حالت خودکار ابتدا ترجمهٔ اینترنتی امتحان می‌شود. برای حفظ متن روی رایانه فقط حالت آفلاین را انتخاب کنید.

The x64 build includes the CPU runtime. Models are separate, pinned Argos 1.5 packages. Open Language packs to install, pause/resume, reinstall, import or remove them. Partial downloads are kept separately, resumed with HTTP Range, and verified against pinned SHA-256 and byte size before installation. When a server ignores Range, the file restarts instead of appending invalid data. Closing the dialog pauses a download. The installed model remains usable while its replacement downloads. Files are stored in %LOCALAPPDATA%\TypeLingo\Models. File import uses the same size and SHA-256 checks as download. The app extracts only the vocabulary, model, tokenizer and metadata. Keep around 600 MiB free for staging both directions. The first translation loads the selected model. An idle worker is stopped after two minutes (one minute in Battery saver) to release RAM; the next translation starts it again. The only available packs are still FA→EN and EN→FA; other languages are planned.

- [Persian to English, 112.9 MiB](https://argos-net.com/v1/translate-fa_en-1_5.argosmodel)
- [English to Persian, 118.3 MiB](https://argos-net.com/v1/translate-en_fa-1_5.argosmodel)

Offline routes manual and inline translations to a local worker using SentencePiece and CTranslate2. No translation HTTP request is made in this mode. Choosing Download still fetches the selected pack. A missing pack blocks translation. Automatic mode can share drafts online before trying the installed model. Online mode never switches to a local pack. Models may differ in accuracy.

Windows check: install each pack, disconnect from the internet, try both directions in the translator and FieldTest.html. After replacement, append words without clicking. Verify the cursor stays at the logical end after translation and undo. Test multiple lines and a focus switch.

## Inline translation

کلید اصلی ترجمه را روشن کنید؛ کادرهای سازگار برنامه‌های پشتیبانی‌شده خودکار فعال می‌شوند. در کادر مجاز تایپ کنید و مکث کنید. نیازی به میانبر شروع نیست. کل متن کادر پس از تغییر برای گوگل و در حالت خودکار در صورت خطای سرویس برای MyMemory ارسال می‌شود. پیش از کار با داده‌های شخصی یا محرمانه برنامه را خاموش کنید.

1. After one-time online authorization (not needed for Offline), turn on the main translation switch; supported compatible fields are enabled automatically except in excluded applications. By default choose Online for Google only or Automatic for Google followed by MyMemory if the first service fails. Settings can explicitly select Google only, MyMemory only or Google → MyMemory. The main switch tooltip identifies the current online destination, and the dedicated Guide explains all modes, engine choices and safe use. Use Offline for local translation only. Automatic mode falls back to a matching installed pack when online attempts fail. Offline never sends a translation request. Inline translation runs even if shortcuts are disabled.
2. In FieldTest.html type the sample in a normal field and wait for the configured pause. Focus alone does not initiate a translation. Edits including pastes and programmatic changes may send the whole current field, including pre-existing text. Turn off the switch before using any sensitive page. Switching fields cancels pending work when observed.
3. Type more while waiting to invalidate a stale reply. After a replacement, append source text to translate the combined original and suffix if the translated text has not been manually edited. If you edit the translation or add destination-language text, only newly entered source-language spans are sent for translation; existing destination text and unchanged retained foreign words remain literal. Undo restores the actual pre-translation draft in this case. A source-language word intentionally edited by the user may be treated as new source input. Ctrl+Shift+F9 restores the last source while the field remains focused and unchanged. The restored text is ignored until edited. No clipboard is used for replacement. After a confirmed replacement or undo, TypeLingo collapses the selection at the logical end using UI Automation, only if the focused field and revision remain unchanged. For providers that cannot do this it tries Ctrl+End once after checking focus, content and modifiers. It does not reposition during normal editing.
4. The app waits up to 1.2 seconds for the browser to confirm a write without repeating it. A detected typing pause is visible in green for at least 250 ms (translation already runs in the background). A longer request changes to orange; success/ready uses green for online or blue for Argos, including automatic fallback. Errors stay red until another monitored edit or disabling monitoring. Hover over the icon to distinguish provider, response, field access and write errors. No translation popups.
5. Direct replacement requires safe writable Windows UI Automation controls with ValuePattern: browser Edit controls under a document, or eligible native/hosted app controls in the verified foreground tree. Incompatible rich editors, password fields, address bars and inaccessible controls are excluded. Use the selected-text shortcut or manual translator for unsupported controls. Some websites revert accessibility edits or move the caret. Links, long numbers and sensitive patterns are skipped. These checks are incomplete.

## Online translation

برای ترجمه در حالت آنلاین یا خودکار، کارت «ترجمهٔ آنلاین» را باز کنید. متن را وارد کنید و «ترجمه» را بزنید. ارسال پس از مکث فقط با انتخاب گزینهٔ داخل همین پنجره فعال می‌شود. فقط اگر گزینهٔ Google → MyMemory را انتخاب کنید، در صورت خطا متن برای MyMemory فرستاده می‌شود. برای محدود کردن ارسال به یک سرویس، نام موتور را انتخاب کنید. اطلاعات حساس وارد نکنید.

Click the CPU card to open the translator. The manual translator is independent of the browser detection switch. The optional send-after-pause checkbox resets on closing the dialog or changing language or provider. It can send partial drafts. The copy button writes only the displayed result to the clipboard. The manual translator uses the same configured provider preference initially and can override it for that dialog. Google remains the first provider in the recommended Automatic route.

- Google Translate uses an unofficial keyless endpoint. Availability and quotas may change. The manual translator has a separate Google → MyMemory option. Select a single online engine to prevent a different online provider from receiving the text. Automatic mode can still use the installed offline pack. MyMemory output may come from shared translation memory. Both services can receive the text as HTTPS query parameters and may retain it. Avoid sensitive data. No local history is written. Cancelling a request cannot recall text already sent.
- Input limit is 1000 UTF-16 units. MyMemory accepts up to 500 UTF-8 bytes per request in this build. No silent truncation by the fallback engine. Test service availability and terms before distributing.
- Proton Translate opens https://translate.proton.me/ without transferring input. The official API requires a qualifying plan and key. See https://developer.proton.me/translate-api/guides/get-started.

## Data and privacy

The main switch controls automatic activation after one-time online authorization; Offline does not require such authorization. Settings provides optional exact executable-name exclusions and permission revocation. See [PRIVACY.md](PRIVACY.md) and [SECURITY.md](SECURITY.md). When on, eligible controls in explicitly recognized apps are monitored; supported browsers include Chrome, Firefox and Edge, including private windows. See [COMPATIBILITY.md](COMPATIBILITY.md) for the full matrix and the limitations of each route. The standalone Privacy menu and Home field-detection status card were removed in 0.6.2. The Guide contains informational safe-use guidance, while all field-protection checks remain active and have been strengthened in 0.7.0. Translation defaults to off at startup unless you choose otherwise. Use the main switch to pause. The app checks foreground process and Windows UI Automation metadata. Only eligible focused writable controls can receive element-scoped edit notifications; browser controls must be under a document, and native app controls must belong to the verified foreground UIA tree. Password flags, missing protection or read-only metadata, and suspicious automation IDs, accessible names, help text and associated labels (including email, telephone, verification and password labels) are reasons to skip a field. Metadata can be missing or misleading, so detection cannot identify every sensitive form. The active field value can be read after an edit pause and during replacement or undo. Unidentified/generic fields are skipped; recognizable protected content including URLs, emails, handles, numbers, secrets and code is left unchanged as an entire draft. The manual translator shares this safeguard. A locked Windows session suspends translation and clears its transient field/manual editor state. Only preferences are saved in %LOCALAPPDATA%\TypeLingo\preferences.json.

Pause timing starts on a reported edit. Pasting and programmatic changes can also generate edits. Delay is 200–3000 ms plus event and polling latency. Focus changes observed by the monitor, configuration changes, and switching off reset the timer. Very fast focus changes or initial edits can be missed. Browser accessibility providers vary. Editors without Edit, Document, ValuePattern read-only metadata or text-change events may not work. Telegram and other recognized apps are candidate compatibility routes in 0.8.0. Unsupported or TextPattern-only controls can use explicitly requested Quick Translate; no universal direct replacement is claimed.

## Build and checks

The Windows archive already includes Python. No additional runtime installation is required. To rebuild from source use Python 3.11+ with pip and .NET 10 SDK. Prepare the pinned runtime before publishing.

    python engine/prepare.py
    dotnet run --project tests
    dotnet publish TypeLingo.csproj -c Release -r win-x64 --self-contained true

The executable is in bin/Release/net10.0-windows/win-x64/publish. Tests cover preferences, metadata rules, pause timing, cancellation, offline blocking, translation parsing, preservation of manual edits, the tray state machine, resumable downloads and fallback. Add -- --live to the test command to test both services with synthetic greetings and run a simulated field against Google. This does not test Windows UI Automation. Windows acceptance is pending. Verify launch, second launch, both directions and fixed labels, 100/125/150% scaling, tray restore, menu synchronization, hotkey conflicts, persistence and full exit.

Optional integration test environment variables: set TYPELINGO_MODELS to the directory containing fa_en.argosmodel and en_fa.argosmodel, and TYPELINGO_PYTHON to the absolute path to engine/runtime/python.exe. Set TYPELINGO_DOWNLOAD=1 to test downloading instead of importing. Run tests from the repository root. The offline test blocks network translation and exercises real local inference, idle process shutdown/restart, fallback, removal, corruption and cancellation. Set TYPELINGO_RESUME=1 with the test model files to seed partial downloads and verify a real resumed download from the model server.

## Roadmap

- [x] 0.0.0 Aurora Glass design selected
- [ ] 0.1.0 Home, tray, shortcuts — Windows verification pending
- [x] 0.2.0 Field detection and typing pause
- [x] 0.3.0 Online translator and optional fallback
- [x] 0.4.1 Inline replacement, undo and continued typing
- [ ] 0.5.1 Offline translation, safe continued typing, tray state feedback, resumable language packs and idle unloading implemented. Windows acceptance pending
- [ ] 0.6.0 Separate Settings and Shortcuts, complete bilingual UI, dark/light/system appearance, configurable shortcuts and preferred online route implemented. Windows acceptance pending
- [ ] 0.6.1 Bounded, wider in-window navigation, single-click tray toggle, centered icon legend and automatic supported-field activation. Windows acceptance pending
- [ ] 0.6.2 Home simplification, separate Guide sections, MIT explanation and platform cards; Windows acceptance pending
- [ ] 0.7.0 Settings and data protection, application exclusions, one-time online authorization, strict field/content guard, cancellation and transparent privacy/security notices. Windows acceptance pending
- [ ] 0.8.0 Performance and compatibility routes for Chrome, Firefox, Edge, Telegram, ChatGPT, WhatsApp, Discord, Notepad, Word, Outlook, VS Code and Slack; safe selected-text fallback, battery saver, Guide RTL/LTR and compact tray. Real Windows acceptance pending
- [ ] 0.9.0 Installer, portable distribution, documentation and CI/CD
- [ ] 1.0.0 Stable public release after acceptance

### 0.1.1
Home uses a fixed design grid scaled to the window. The header artwork and icons come from the supplied design. The direction button shows Iran for Persian and the United Kingdom for English. Source stays on the right. Click to swap. FA/EN changes the home language. Settings opens shortcut preferences. Updates, packages, repository and donation entries are informational placeholders. Online, processing and error states require a working translation engine.

Vazirmatn is bundled under the SIL Open Font License (Assets/OFL.txt). Flag images from flagcdn.com.

### 0.1.2
Font-independent power icons, centered English headings, one mode label, dark flyouts and a bilingual About dialog linking to https://nimazare.ir. Windows visual verification pending.

### 0.1.3
Fixed bilingual alignment, centered the About overlay on the content pane, removed dropdown chevrons and added a translucent tray menu with vector icons. Windows visual checks pending.

### 0.1.4
Window-centered About overlay outside the scaled view, native text for the name and slogan, compact tray menu. Windows visual checks pending.

## 0.5.1 regression checklist (Windows 10/11 x64)

- In both Chrome and Firefox, enable the main switch and type Persian in FieldTest.html, wait for green at the pause, and ensure the translated value appends new typing at its logical end. Repeat in a multiline field and the reverse direction.
- Revise translated English (or Persian in reverse mode), then add more source-language words. The prior correction must remain exactly intact. Undo should restore the pre-translation mixed draft. Type or switch focus during a request; a stale result must not replace the new field or move the caret.
- Check orange while typing, visible green pause, orange if the request remains busy, green after online or blue after local translation. An error must remain red until a new edit. No translation notification.
- Pause a pack download, close/restart TypeLingo, resume from the saved bytes, verify checksum/install, and test import and removal separately. Disable internet and translate using the installed pack; confirm Python exits after two minutes without translation and restarts on demand.
- Verify Start with Windows is opt-in, background launch stays in the tray and the translation-at-launch setting is independent. No separate browser permission is required in 0.6.1. Use only synthetic text for tests.

Provider constraint: Proton's official integration requires a qualifying paid plan and API key ([official documentation](https://developer.proton.me/translate-api/guides/get-started)). The free web link does not receive typed text automatically; no private endpoint, paid API key, or billing is introduced. The current keyless Google endpoint and MyMemory are best-effort, subject to availability/limits; Argos is the free local fallback. Full provider replacement and quality benchmarks remain a release gate.

## 0.6.0 UI and localization

- Home keeps the approved Aurora Glass geometry, source language on the right and existing artwork. Dark is the default; Light uses a coherent high-contrast glass palette, and System responds to the Windows app theme (with Dark fallback when unavailable). The English UI uses Segoe UI, the Persian UI uses the bundled Vazirmatn font; settings and dialogs use appropriate text direction. Native application names, keyboard key names, flags and the official English slogan remain unchanged.
- Home, Language Packs, Settings, Shortcuts, Guide, About, the menu beside the Windows clock, translator and release/update information are bilingual. The current two model packs show their direction, size, progress and controls; German and French packs are labeled Coming soon. Repository, donation and automatic update links are not represented as working release features until configured.
- Settings contains interface language, appearance, delay presets (300/600/1000/1500 ms) and custom 200–3000 ms accepting Persian/Arabic/Latin digits, translation mode, provider policy, and the two startup options. Shortcuts contains only global bindings, presets, independently editable enable/toggle, disable, swap, undo and registration status.
- In 0.6.1 the main translation switch enables all supported browser fields automatically. The main switch tooltip identifies current online destinations and the Guide explains their meaning. Explicit Offline always bypasses network translation, regardless of the saved provider.
- Existing preference files are migrated non-destructively with default Dark and recommended provider; legacy preset selection, typing delay, language direction, start-enabled setting, model packs and default-off translation remain compatible.

### Windows acceptance for 0.6.0
1. Open Settings and Shortcuts from the sidebar and the tray. Verify Windows startup and translation-at-launch are present only in Settings.
2. Select Light/Dark/System and FA/EN in both orders. Check Home, popups, the settings/shortcut screens, translator, pack manager, tray and About at Windows scaling 100%, 125% and 150%. In System mode change the Windows app theme and reopen any menu; verify legibility and no layout clipping. Keep the source flag on the right in both languages.
3. Check default and alternative presets; choose independent custom modifiers/keys, try a duplicate (must be rejected), an OS-reserved shortcut (must show unavailable), disable a binding and re-enable the global switch. Verify undo after inline replacement. Restart and confirm the theme, language, delay, provider and bindings persist.
4. Choose each mode/provider and verify the provider disclosure updates without requiring a separate browser toggle. Disconnect and verify explicit Offline never sends translation requests.
5. Repeat the 0.5.1 regression checklist for caret, manual edits, tray timing and paused downloads. The next version (0.7.0) is the settings/security/privacy review after Windows acceptance.


## 0.6.1 corrections — Windows acceptance
1. Open every sidebar page: only its own menu item is highlighted; Home is highlighted again on return. Switch directly between pages. Every page sits inside the home window in the wider right content pane; the title stays visible and long content scrolls vertically. Try Settings and Shortcuts at 100%, 125%, and 150% DPI and on a smaller screen.
2. Open a page, left-click the notification-area icon once, verify the application hides to tray; click it once again to restore Home. Repeat from Home and when minimized. The right-click menu remains separate.
3. Check the dedicated icon color section of Guide in English and Persian: five icons in the center column and corresponding localized descriptions beside them; no session pause count or per-browser permission controls.
4. Turn translation on from Home, tray or hotkey and type in supported Chrome/Firefox fields with no further setup. Restart with translation-at-launch off/on and check both states. Switching providers does not require re-granting permission.
5. In FieldTest.html, confirm ordinary fields translate but password, email, telephone, verification, readonly, browser chrome and inaccessible fields do not. The filter uses available accessibility metadata and content safeguards; sensitive forms may be unrecognizable, so disable translation before using them. Use only synthetic information. Offline mode must never transmit text to an online translation service.
6. Start a language pack download and navigate away: pending work is cancelled and downloaded bytes retained. Change theme or language within Settings; verify the page remains selected. Verify manual translation cancels when navigating away or changing the global mode/provider.
7. At the 0.6.1 milestone other applications were not newly supported; the later 0.8.0 stage expands candidate application routes.


## 0.6.2 corrections — Windows acceptance
1. Home: the extra online-disclosure line under the power card is removed. The primary state, direction, pause, mode and shortcuts stay visible. The old Field detection card is gone; the engine and offline pack cards occupy its space equally and remain clickable.
2. Sidebar: Updates, Guide, About in that order. Guide is also accessible from the tray menu. Its bounded scrolling pane contains separate Quick start, Modes, Engines/fallback, Language packs, Icon colors, Shortcuts, Safe use and Troubleshooting sections, with jump buttons at the top. Verify both Persian and English, including the centered icon legend, at 100%, 125% and 150% DPI. The Guide is informational, not an activation or settings gate.
3. Verify the engine explanations match the actual routes: Google → MyMemory is sequential fallback, not parallel or merged output; Automatic can then fall back to an installed Argos pack. Offline never transmits translation text. The previous protection against recognizable sensitive fields remains intact.
4. About: a one-line MIT explanation, original developer link and slogan, and separate platform icon cards for Windows 10 & 11 x64 (Supported), Linux (Coming soon) and macOS (Coming soon). Only Windows x64 is actually built; the other platform cards are informational.
5. The full v0.6.1 regression checklist remains applicable except for the removed obsolete Privacy page and moved legend. The 0.7.0 security stage follows, preserving these UI corrections.


## 0.7.0 — Windows acceptance
1. Upgrade from 0.6.2 and use the main switch from Home, tray, or hotkey. First online activation shows a single themed consent page; Not now leaves translation off, Offline works immediately with a pack, and Accept enables supported Chrome and Firefox fields without per-browser prompts. Relaunch and change Google/MyMemory route, confirming that accepted consent persists. Revocation in Settings disables online translation and blocks new online requests; Offline still works.
2. In Settings add chrome.exe via quick button or executable name, or choose an .exe from disk. Chrome must remain unchanged while Firefox can translate. Remove exclusion and confirm Chrome resumes on a new edit. Restart and verify persisted exclusions. Try invalid paths and duplicates.
3. Open FieldTest.html in both supported browsers. Verify named ordinary editable message fields work, but passwords, readonly fields, emails, phone fields, OTP, unlabeled generic fields, links, @handles, long numbers, code and synthetic secrets remain untouched. Test before enabling translation, while enabled, and in Offline.
4. Begin a request, then change mode, exclude the app, revoke access, lock Windows or switch focus. Pending or stale output must not overwrite the new field. No request to a secondary provider should begin after the session becomes invalid. Unlock and confirm the previous active preference is restored (no old draft is translated). 
5. Copy a harmless sentinel to clipboard and verify automatic translation, continuation and Undo preserve it. Closing the manual translator or locking Windows clears its input/output/Undo and cancels pending work. Its explicit Copy button intentionally replaces clipboard content.
6. Check the 0.6.2 appearance/Guide checklist and earlier regression tests. Online and Offline still use the original engine routes. The later 0.8.0 compatibility stage extends these protections; installer work remains later.


## 0.8.0 — improvements and acceptance
- Guide alone mirrors text, headings, jump navigation, icon arrangement and scroll direction for Persian; English is LTR. Other screens keep their established layout.
- The root tray menu has four actions: Enable/Disable, swap languages, mode (with three-mode submenu), and Exit. Other pages are accessible from Home with one left-click.
- Extends safe UIA candidate routes to Chrome, Firefox, Edge and nine desktop application families, with strict per-field eligibility. Rich documents and source/terminal editors are not automatically overwritten. Press the customizable Ctrl+Shift+F10 to request translation of an accessible selection; no clipboard read or original-field write is performed.
- Focus/edit notifications, adaptive fallback intervals, cheap idle focus checks, unchanged-config preservation, cached images and optional Battery saver reduce overhead without weakening full pre-read/write security validation. The saver limits offline CPU threads and releases idle models earlier.
- For the full app-by-app acceptance checklist and optional Windows process benchmark script see [COMPATIBILITY.md](COMPATIBILITY.md). The reported CPU/RAM goals require actual Windows measurements and are not claimed as completed by Linux tests.
