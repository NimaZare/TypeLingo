# Security — TypeLingo v1.0.0

## Scope and reporting
Please report suspected vulnerabilities privately to the developer through the contact options on https://nimazare.ir/ rather than exposing private drafts, credentials or exploit details in a public issue. Include the version, Windows build or Linux distribution and desktop session, app/browser version, expected and observed behavior, and a minimal reproduction using synthetic data. Do not send typed history, passwords, tokens or private screenshots. Official Windows binaries are unsigned; no support SLA is established.

## Windows security design
- Runs as the current Windows user; does not require administrator access.
- No global keystroke logging, clipboard scraping, browser extensions, or website DOM access. Only focused eligible writable controls under a supported browser document or verified native foreground window receive element-scoped text-change/value-change notifications; the value notification payload is ignored. Focus and foreground notifications wake the worker without capturing contents.
- Explicitly skip password, unknown or read-only metadata, generic/unidentifiable fields, suspicious accessible labels/ancestors and excluded applications, without reading their values.
- Fail closed when UI Automation cannot establish eligibility. Recheck foreground window, control, process, session/configuration token and field state before reads and writes.
- Protect recognizable secrets, email, usernames/handles, links, long numbers and programming code by skipping the whole draft. The shared translation service enforces this even for manual translation and every translation fragment.
- One-time documented online authorization stored by policy revision; revocation, mode changes, exclusion changes and Windows lock invalidate pending work. The HTTP gate prevents new requests after revocation and rechecks current-field ownership before each provider request/fallback. Explicit Offline never makes text-bearing network requests. Disable before entering confidential information.
- No persistent draft history. No analytics/telemetry. Undo and source draft memory are scoped to one focused field and cleared on detach. The manual translator clears the text and undo state when closed or locked.
- Use HTTPS with cookies/redirects disabled for online translation. No API keys, credentials or user-specific configuration are included. Model downloads verify pinned sizes and hashes before installation and extract only selected files.
- Automatic replacement/undo does not access the clipboard. Caret positioning is guarded by focus and content checks; fallback keyboard input is limited to the end-position command.

## Limits and acceptance
Metadata and heuristic protections cannot guarantee that all sensitive content is correctly identified; see PRIVACY.md. The app cannot recall data already submitted, guarantee memory zeroization, or prevent platform/service logging. Real UIA behavior varies and requires Windows acceptance for each recognized candidate application (see COMPATIBILITY.md). Unrecognized hosts, unsafe document writes and unsupported rich editors are not automatically translated. Hosted WebView2 must be a verified descendant within the foreground UIA tree. Explicit selection is checked for eligibility and protected text before use, without reading the clipboard. Test only with synthetic information. Compatibility and performance engineering are included in 0.8.0; actual Windows resource benchmarks and per-application acceptance remain pending. Independent Authenticode signing remains future work.

## Release trust
The release workflow reconstructs locked Windows runtime inputs, runs tests, compiles Setup on Windows and creates Linux packages in a separate Linux job. The final release requires both jobs and generates SHA-256 checksums and public GitHub provenance attestations. The app and installer are unsigned; provenance does not prevent SmartScreen warnings. No executable or language pack is tracked in Git. See docs/RELEASE.md.

## Linux security scope
Linux uses a separate native accessibility backend. Read the [Linux guide](linux/README.md) for validated field/session support, permissions, consent, exclusions, and local storage. The Windows safeguards above do not establish Linux feature parity. Do not run TypeLingo as root, grant unrestricted input-device access, or enable accessibility workarounds which weaken desktop security. Disable translation before entering private text.
