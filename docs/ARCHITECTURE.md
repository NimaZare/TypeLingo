# Architecture

The code is organized into logical modules which intentionally compile into the same WPF assembly in the Windows app, avoiding a risky refactor of the verified in-line translation session.

| Directory | Responsibility |
|---|---|
| src/TypeLingo.App | bilingual WPF window, settings, guide, tray and lifecycle |
| src/TypeLingo.Core | editing sessions, pause gate, compatibility rules, protections, shortcuts |
| src/TypeLingo.Windows | guarded UI Automation reads/writes, focus events, caret and selected-text acquisition |
| src/TypeLingo.Translation | online providers, modes, cancellation and authorization gate |
| src/TypeLingo.Offline | local worker lifecycle, model downloads and verification |
| src/TypeLingo.Infrastructure | preference persistence and Windows startup |
| engine | hash-locked embedded x64 Python rebuild, CPU worker and notices |
| linux | separate Linux GTK/AT-SPI client, its safety/translation tests and setup guide |
| tests | executable Windows-core regression suite linked to core source |
| installer, build, .github/workflows | installer, staged artifact/release verification, CI and tag-based release |

The default is translation disabled at launch; the UI is separate from the worker MTA. The worker wakes on foreground/focus and eligible edit events, then constructs a safe draft only after the pause. Before each operation it checks config/session/focus tokens. Provider access is gated by consent and explicit mode. Offline requests use a local worker process pipe; no global clipboard/keystroke capture. App data stays in the current user profile, outside install folders.

The Linux client does not run the WPF assembly, call Windows UI Automation, or promise parity with Windows. See [its implementation and operating limits](../linux/README.md). The shared release tag covers both clients; Linux distribution-specific dependencies are installed through the package manager.
