# Changelog

## 1.0.0 — First public release source
- Retain the approved Windows Aurora Glass layout and all preceding Windows features.
- Introduce the native Linux x64 companion client and distro packaging; Linux compatibility differs from Windows and is documented separately.
- Tag-triggered Windows and Linux builds, package smoke tests, complete SHA-256 manifest and public artifact provenance; release only after all required checks.
- Updated screenshots from actual Windows use, bilingual release README and product acceptance checklist.
- Use assembly version for the Windows About/Updates and user agent; stable update checks skip draft and prerelease tags.

## 0.9.0 — Publication preparation (preview)
- Uniformly compact 920 × 690 window, no maximize/resize; corrected Guide icon legend to right/left leading edge.
- Repository source organized into modules, version-pinned SDK, bilingual README, contribution/security/privacy documentation.
- GitHub Actions branch CI and tag-triggered Windows release pipeline: rebuild runtime, test, publish self-contained x64, build Inno Setup, smoke-test installer, create Portable/Source ZIP and SHA256SUMS, attest public artifacts, publish release.
- Standard per-user installer/upgrade, graceful shutdown signal, optional startup/desktop shortcut and safe data-retention choices.
- Built-in GitHub repository and user-initiated release check configured automatically by CI. No unsigned automatic executable installation.
- Windows UI/installer acceptance required for stable 1.0.0.

## 0.8.0 — Compatibility and resources
- Twelve app-family candidate routes, selected-text translation shortcut, event-driven polling, battery saver, benchmark checklist, compact tray menu and localized Guide.

## 0.7.0 — Protection
- One-time revocable online authorization, exact-process exclusions, stronger content/metadata checks, cancellation and lock handling.

## 0.6.0–0.6.2 — UI
- Complete bilingual Aurora Glass settings, themes, independently configurable shortcuts, fixed page navigation, Guide and platform cards.

## 0.5.0–0.5.1 — Offline and correction
- Pinned FA ↔ EN model packs, pause/resume downloads, real engine status, manual edit preservation, caret and idle worker improvements.

## 0.1.0–0.4.1 — Core
- Tray, global activation, typing pause, keyless online routes, automatic replacement, undo and continued typing.
