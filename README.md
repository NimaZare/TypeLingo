<div align="center">

<img src="src/TypeLingo.App/Assets/brand.png" width="88" alt="TypeLingo icon"/>

# TypeLingo

**Think in your language. Type in any language.**

Type naturally. Pause for a moment. Keep writing in the language you need.

[![Version](https://img.shields.io/badge/release-1.0.0-7C3AED?style=for-the-badge)](CHANGELOG.md)
[![Windows](https://img.shields.io/badge/Windows-x64-0078D4?style=for-the-badge&logo=windows)](COMPATIBILITY.md)
[![Linux](https://img.shields.io/badge/Linux-x64%20preview-F59E0B?style=for-the-badge&logo=linux)](linux/README.md)
[![MIT](https://img.shields.io/badge/License-MIT-22C55E?style=for-the-badge)](LICENSE)

[![Build and test](https://github.com/NimaZare/TypeLingo/actions/workflows/ci.yml/badge.svg)](../../actions/workflows/ci.yml)
[![GitHub release](https://img.shields.io/github/v/release/NimaZare/TypeLingo?logo=github)](../../releases)
[![Downloads](https://img.shields.io/github/downloads/NimaZare/TypeLingo/total?logo=github)](../../releases)

[**Download TypeLingo**](../../releases) · [Quick start](#quick-start) · [Compatibility](#compatibility) · [فارسی 🇮🇷](README.fa.md)

<img src="assets/screenshots/typelingo-engine-demo.gif" width="900" alt="TypeLingo: actual translation monitor test showing typing, pause and translation"/>

*Actual translation-monitor test, visualized from recorded input, timing, online translation and caret events using a synthetic field adapter; not a desktop screen recording.*

<img src="assets/screenshots/typelingo-hero-en.png" width="900" alt="TypeLingo Aurora Glass interface, from an actual Windows screenshot"/>

*Actual Windows interface, presented with a branded frame.*

</div>

## Your words. No extra windows.

TypeLingo is a free, open-source Persian ↔ English translator that works directly inside compatible editable fields. When you finish a phrase, it translates after your chosen typing pause. Offline packs let you keep your text on your device.

| | Windows experience |
|---|---|
| ⚡ **Live inline translation** | Configurable pause, automatic in-place replacement, caret at the end, undo and continued typing. |
| 🌐 **Three modes** | Automatic, Online and Offline. Google, MyMemory and local CPU inference. |
| 📦 **Offline language packs** | Both FA → EN and EN → FA, verified downloads, pause/resume, import and remove. |
| 🛡️ **Privacy-aware** | One-time online consent, app exclusions, conservative sensitive-field guards and no typing history or telemetry. |
| 🎨 **Aurora Glass** | Compact bilingual interface, light/dark/system themes, localized guide and tray controls. |
| 🎯 **Make it yours** | Custom shortcuts, translation direction and timing, optional startup, battery saver. |
| 🐧 **Linux x64** | Native GTK companion with its own safety rules and separately documented compatibility scope. |

## Quick start

**Windows:** download the Setup x64 installer or extract the complete Portable x64 archive, then open TypeLingo. No separate .NET or Python installation is needed.

**Linux:** follow the [Linux setup and compatibility guide](linux/README.md). Install the package for your distribution or use the portable Linux package.

1. Choose Persian → English or English → Persian.
2. Select Automatic, Online or Offline and enable translation. First online use asks for consent.
3. Type in a supported field and pause. Continue typing after the translation appears.
4. For offline translation, install the matching language pack first.

Windows shortcuts (all configurable):

| Enable | Disable | Swap | Undo | Translate selection |
|---|---|---|---|---|
| Ctrl + Win + T | Ctrl + Win + Esc | Ctrl + Win + S | Ctrl + Shift + F9 | Ctrl + Shift + F10 |

Linux desktop shortcut and field integration vary by session; see its guide.

## How it works

| Mode | Online | Local |
|---|---|---|
| **Automatic** | Google then MyMemory by default | matching installed pack on failure |
| **Online** | Configured online provider/route | no |
| **Offline** | never sends the draft online | matching installed pack |

Google uses an unofficial keyless endpoint; availability and quota are not guaranteed. MyMemory has limits including 500 UTF-8 bytes per request. Proton Translate is a manual web link only, not an integrated engine. No API key is required for the implemented routes. The offline worker uses CTranslate2 and Argos model packs.

**Important:** TypeLingo skips recognizable confidential fields and text, but no automatic filter is perfect. Disable translation before entering passwords, payment details or private data, or choose Offline as appropriate. [Privacy notice](PRIVACY.md) · [Security](SECURITY.md)

## Compatibility

| Platform | Status |
|---|---|
| Windows 10/11 x64 | Main application; eligible OS builds supported by .NET 10 |
| Linux x64 | Separate client, limited accessibility-based compatibility; see [Linux guide](linux/README.md) |
| macOS | Planned, not available |

Windows includes candidate compatibility routes for Chrome, Firefox, Edge, Telegram, ChatGPT, WhatsApp, Discord, Notepad, Word, Outlook, VS Code and Slack. Not all fields expose a writable accessibility control. Rich document/code editors are never automatically overwritten; use explicit selected-text translation where supported. [Windows compatibility and acceptance tests](COMPATIBILITY.md).

Linux uses AT-SPI. It currently skips browsers, terminals, code editors and unknown/sensitive fields, and requires identified writable plain-text controls. Wayland coverage varies. The Windows feature table, shortcuts, tray behavior and app compatibility list do not automatically apply to Linux.

## Download with confidence

Every official release asset is generated by **GitHub Actions** from the exact Git tag after required build and test jobs pass. No manually uploaded local executables.

| Asset | Purpose |
|---|---|
| TypeLingo-1.0.0-Setup-x64.exe | Windows installer & upgrade |
| TypeLingo-1.0.0-Portable-x64.zip | Windows standalone portable |
| TypeLingo-1.0.0-Linux-amd64.deb | Debian, Ubuntu, Linux Mint family |
| TypeLingo-1.0.0-Linux-x86_64.rpm | Fedora/RPM family (see Linux guide) |
| TypeLingo-1.0.0-Linux-x64.tar.gz | Linux portable (system dependencies required) |
| TypeLingo-1.0.0-Source.zip | Exact tagged source |
| SHA256SUMS.txt | All release binary/archive hashes |

Verify the download against SHA256SUMS.txt, for example:

~~~powershell
Get-FileHash .\TypeLingo-1.0.0-Setup-x64.exe -Algorithm SHA256
~~~

~~~bash
sha256sum TypeLingo-1.0.0-Linux-amd64.deb
~~~

Public GitHub builds additionally include artifact provenance. For example:

~~~bash
gh attestation verify TypeLingo-1.0.0-Linux-amd64.deb --repo NimaZare/TypeLingo
~~~

Windows executables are unsigned; provenance is not an Authenticode certificate and does not suppress SmartScreen. Keep OS protections on. [Release, upgrade and installation guide](docs/RELEASE.md).

## Development

Windows source uses C#/.NET 10 and WPF. Linux uses its own GTK/accessibility frontend. The project includes pinned inputs, tests, upstream notices and release scripts.

- [Build instructions](docs/RELEASE.md)
- [Architecture](docs/ARCHITECTURE.md)
- [Contributing](CONTRIBUTING.md)
- [Changelog](CHANGELOG.md)
- [Report a problem](../../issues) (use synthetic text; report security concerns privately)

## Support the project

TypeLingo is MIT-licensed by **Nima Zare**. If you like it, star the project, share it, contribute code or report a reproducible issue. A dedicated donation account has not yet been configured.

[Developer website](https://nimazare.ir/) · [MIT license](LICENSE) · [Third-party credits](docs/THIRD-PARTY.md)

<div align="center">

**Think in your language. Type in any language.** 💙

</div>
