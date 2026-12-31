# TypeLingo 1.0.0 — Windows compatibility and performance acceptance

This matrix covers the Windows implementation. Linux uses its own accessibility backend; see [Linux compatibility](linux/README.md).

TypeLingo uses Windows UI Automation, not a global keystroke logger. Automatic replacement is only available when the focused control has trustworthy password/read-only/identifying metadata, exposes a writable ValuePattern and passes the text protection policy. It subscribes to local edit notifications, verifies the original focus and draft again before writing, uses no clipboard for replacement and retains Undo in the same field. UIA providers vary; a process entry below means the application is recognized and has a guarded compatibility route, not that every control/version has been verified.

## Target matrix

| Application | Recognized executables | Automatic candidates | Manual selected-text fallback |
|---|---|---|---|
| Chrome | chrome.exe | Writable Edit inside browser Document; never browser chrome | Accessible selection |
| Firefox | firefox.exe | Same | Accessible selection |
| Edge | msedge.exe | Same, independent browser family | Accessible selection |
| Telegram Desktop | Telegram.exe, TelegramDesktop.exe | Writable, identifiable native composer Edit under foreground window | Accessible selection |
| ChatGPT desktop | ChatGPT.exe, ChatGPTDesktop.exe | Writable Edit in native/verified hosted UIA tree | Accessible selection |
| WhatsApp Desktop | WhatsApp.exe, WhatsApp.Root.exe, WhatsAppDesktop.exe | Writable Edit in native/verified hosted UIA tree | Accessible selection |
| Discord | Discord.exe, DiscordCanary.exe, DiscordPTB.exe | Writable, identifiable composer/input Edit | Accessible selection |
| Notepad | notepad.exe | Standard writable Edit/Document ValuePattern; no rich document replacement | Accessible selection |
| Microsoft Word | WINWORD.EXE | Standard writable Edit only; **formatted document is never automatically replaced** | Select text in document |
| Outlook / new Outlook | OUTLOOK.EXE, olk.exe | Standard writable Edit, not a formatted document or protected recipient field | Select text in message |
| VS Code / Insiders | Code.exe, Code - Insiders.exe, Code-Insiders.exe | Clearly identified chat/prompt/search/quick-input only; code editor and terminal never auto-edited | Selected non-code text |
| Slack | slack.exe | Identifiable writable Edit such as composer/search | Accessible selection |

ChatGPT, WhatsApp, Telegram and Outlook may use embedded WebView2. A cross-family WebView2 provider is accepted only when its process is a verified descendant of the recognized foreground app and its UIA tree belongs to that foreground window. The generic ApplicationFrameHost is recognized only with a supported focus-provider family and verified foreground root. Other WebView2 hosts are not automatically monitored. Unknown or inaccessible metadata is deliberately rejected.

As before, explicit application exclusions and sensitive field/content protection take priority over compatibility. Document or contenteditable surfaces that expose only TextPattern are not automatically overwritten, because UIA TextPattern is read-only and simulated typing/paste would risk stale targets, formatting loss, or clipboard changes.

## Quick Translate

Select text and use Ctrl+Shift+F10 (configurable in Shortcuts, may be unavailable if Windows/app reserves it). The app explicitly requests the focused control's single accessible TextPattern selection, bounded to 1000 UTF-16 units, and opens the in-app translator. It does not copy from the clipboard or replace the original selection. Online authorization and content guards still apply; the explicit Copy button intentionally replaces clipboard contents. A readable selection may work even in unsupported apps with a verified foreground UIA tree; if it cannot be safely read, use the manual translator from Home. No simulated Ctrl+C is performed.

## Windows acceptance order

Run using synthetic content only. Start with Chrome and Firefox (the prior verified user workflow), then Edge and Telegram, then the remaining apps. Test on Windows 10 and 11 if possible. For messaging apps, use an unsent draft or private test composer; never send a real message as part of testing.

1. Chrome / Firefox / Edge: open FieldTest.html. Activate translation, type Persian synthetic text into the named ordinary field, pause, check online/Offline translation, green pause and provider-specific color. Append without clicking to verify caret at logical end. Try protected and readonly fields, app exclusions, ongoing edits and rapid focus changes.
2. Telegram Desktop, ChatGPT, WhatsApp, Discord and Slack: type an unsent test draft into an identifiable composer. Check direct translation if the field exposes a writable safe ValuePattern. If not, select text and use Quick Translate. Verify no automatic message send, no original selection replacement and no clipboard change.
3. Notepad: use a new blank document; test both language directions, continued typing, manual edits and Undo. If the editor exposes only TextPattern in your Windows build, test Quick Translate.
4. Word and Outlook: do not expect whole-document automatic replacement. Test a safe standard Edit field, then select a short synthetic phrase in a blank Word document / unsent Outlook message and use Quick Translate. Verify original rich formatting/content remains unchanged.
5. VS Code: a code snippet in the editor or a terminal command must never be automatically altered. Try an eligible prompt/search input and a selected non-code phrase. Protected code remains blocked even in Quick Translate.
6. Open each app while excluded in Settings; confirm both automatically translating and selected-text acquisition are blocked there; remove exclusion and check the supported path again.
7. Cross-app focus: type, then immediately switch apps or windows. A previous asynchronous result must never write to the new field. Repeat while locking/unlocking Windows and when changing providers. Confirm original clipboard sentinel is unchanged unless explicitly using Copy.
8. Guide: in Persian check titles, text, jump chips, icon order and scroll direction right-to-left; in English verify left-to-right. Other pages retain their previous layout. Right-click tray root must show only Enable/Disable, Swap languages, Translation mode, Exit. Translation mode submenu has Back and the three modes. Single left-click still shows/hides Home.

## Performance testing

The 0.8.0+ design removes frequent full eligibility checks during idle periods, uses edit and focus/foreground notifications to wake the worker, and falls back to a timed focus check. An attached idle field's fallback poll interval changes from 75 ms to 550 ms (1100 ms with Battery saver); each read/write still performs full security validation. With translation disabled, the worker waits indefinitely except for explicit actions/configuration. Foreground/focus hooks unregister when disabled. Images are cached and frozen. Non-functional UI preference changes no longer discard an active translation session. CPU-only Argos keeps the default worker limit of four threads and two-minute idle unload; Battery saver uses at most two threads and unloads an idle worker after one minute (next translation adapts the worker profile).

To measure on Windows, start TypeLingo from the full portable extraction, open PowerShell in that directory, then run:

    .\tools\Measure-TypeLingo.ps1 -Scenario Idle -Seconds 30
    .\tools\Measure-TypeLingo.ps1 -Scenario Online -Seconds 30
    .\tools\Measure-TypeLingo.ps1 -Scenario Offline -Seconds 60

For Idle, hide Home, first measure with translation off, then with it on and an eligible idle field focused. For Online, use short synthetic ongoing input while measuring. For Offline, install a pack, then type several test phrases; observe the worker's memory and repeat after it has unloaded. Repeat with Battery saver enabled. The script uses local process counters, includes the Argos worker where visible, measures normalized aggregate and one-core CPU and working/private memory. It does not collect typed text or send results. Workloads and hardware vary; report average and peak numbers, not only a single Task Manager snapshot.

Engineering targets remain <1% idle CPU, preferably <80 MiB idle working set and <120 MiB online; these are targets, not verified Windows measurements. WPF and UI Automation acceptance and actual resource sampling require a Windows desktop. The release verification file distinguishes cross-platform automated checks from unperformed Windows acceptance.
