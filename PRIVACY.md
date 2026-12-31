# TypeLingo privacy notice — v1.0.0
Think in your language. Type in any language.

## Your choices on Windows
TypeLingo starts with translation off unless you opt into translation at launch. Automatic is the recommended default mode. Before the first online translation, including after upgrading an older version without recorded consent, the app explains the online providers and requires a one-time affirmative choice. It remembers the current consent revision, not a separate browser permission. Offline does not require consent. Revoke online access in Settings at any time; online/automatic inline translation is stopped, pending requests are cancelled, and new requests are blocked. You may choose Offline without online access. Locking Windows suspends monitoring and network translation until unlock.

The main switch enables compatible fields automatically in Chrome, Firefox, Edge and recognized desktop application families described in COMPATIBILITY.md. To exclude any application, add its executable name in Settings. The app stores only the normalized name, not the executable path. A match prevents automatic field reading, subscription, replacement, Undo and selected-text acquisition; other supported apps remain usable.

## Data and destinations

| Data | Purpose and destination |
|---|---|
| Current foreground process, focus/foreground notifications, active control accessibility metadata, edit events | Local eligibility checks. Focus/foreground notifications wake the worker without reading content; no global key capture, browsing history or website URL collection. |
| Draft in an eligible edited field | Temporarily processed in memory after the pause. In Online or Automatic, submitted over HTTPS to the selected online provider: Google at translate.googleapis.com, then api.mymemory.translated.net only if the selected fallback route permits it and Google fails. Providers may retain text and request metadata; their policies apply. TypeLingo's Google endpoint is unofficial. MyMemory limits requests and may reuse translations. |
| Draft in Offline mode | Sent only through a local process pipe to the bundled Python/CTranslate2/Argos worker. No online translation request. Installing a model explicitly downloads package bytes from argos-net.com, even in Offline mode; no user draft is included. |
| Preferences, consent revision, excluded executable names | Saved to the current Windows user's %LOCALAPPDATA%/TypeLingo/preferences.json. No typed text, history, or telemetry is saved. |
| Downloaded model files and partial downloads | Stored locally under %LOCALAPPDATA%/TypeLingo/Models; package hashes are pinned and verified before installation. |
| Clipboard | Inline replacement, undo, caret positioning and explicitly requested selected-text acquisition do not use or modify clipboard data. In the manual translator the explicitly clicked Copy action replaces the clipboard with the visible translation. |

The app does not record keystrokes, send analytics, store translation history, read inactive fields, or automatically submit text to Proton. No API key is bundled. Online mode uses the configured provider policy; Automatic may use an installed local pack after online failure. Explicit Offline never sends draft text to an online translator.

## Protection and limitations
The monitor checks the foreground process, matching provider process, active editable UI Automation Edit (or supported plain editor Document) control, browser document or native foreground-window ancestry, known password and read-only metadata, and identifiable field metadata before subscribing or reading. Password, uncertain/inaccessible, readonly, excluded application, browser chrome and recognizable sensitive fields are skipped. An unlabeled or generic field without meaningful metadata is intentionally skipped. Content safeguards conservatively leave a whole draft unchanged if it contains recognizable links, email, handles, long numeric patterns, credentials or programming code. The same content safeguard applies to the in-app translator and explicit selected-text translation. A property-change edit notification may carry a provider value payload; the handler ignores that payload and uses the notification only as an edit cue. Protected text is not submitted for translation. This may skip ordinary messages containing such material.

The detection is best-effort: UI Automation providers can omit or mislabel sensitive fields; content filters cannot recognize every secret or identify whether a webpage is sensitive. A partial draft could be sent before it becomes recognizable as sensitive. Private/incognito browser windows are not automatically detected. **Turn translation off or choose Offline before entering confidential data; exclude the browser if needed.** An already transmitted request cannot be recalled. Pending work is cancelled on mode/exclusion/permission changes, observed focus loss or Windows session lock, and stale output is not written to another field. Manual translator contents and undo history are discarded on closing or locking. Managed strings and native inference buffers are not guaranteed to be cryptographically erased, and OS crash dumps, paging or other software may retain memory.

## Provider references
- Google privacy policy: https://policies.google.com/privacy
- MyMemory: https://mymemory.translated.net/
- Argos: https://www.argosopentech.com/

This local policy describes implemented behavior, not a guarantee about third-party services or platform accessibility. Test with synthetic data before wider deployment.

Quick Translate (default Ctrl+Shift+F10) explicitly requests only the accessible selected text, after foreground/metadata checks and app exclusions. Text is limited to 1000 UTF-16 units and checked for protected content. The app opens the translator and does not change the original field. The usual online consent and mode apply. Clipboard is not read or automatically changed. The optional local benchmark script measures process counters only, and does not upload results.

The in-app GitHub release check is explicitly user-initiated. It accesses public release metadata only, not drafts or preferences. Official CI binaries embed the source repository and commit. The installer preserves preferences/packs and only removes user data on an explicit uninstall choice; silent uninstall retains them.

## Linux client
The Linux client has a separate accessibility implementation, not Windows UI Automation. Its settings, data paths, and exact field eligibility are described in [Linux documentation](linux/README.md); the app uses the same privacy principle of explicit online consent and no persistent typing history. Accessibility is limited by desktop session and application. Do not infer Windows feature parity from a Linux package.
