# TypeLingo v0.8.0 — release verification
Think in your language. Type in any language.

- Windows x64 self-contained publish succeeded (.NET SDK 10.0.405; .NET and WindowsDesktop 10.0.16).
- 658 automated checks passed on Linux x64, including prior regressions, twelve application-family and process-routing rules, rejection of unrelated embedded providers, explicit foreground-root/document rules, non-destructive rich-document/IDE policies, selection-safety rules, customizable selection shortcut plus legacy profile migration, adaptive polling and battery preference persistence, compact tray root and guide-specific RTL/LTR source validation.
- Actual online synthetic greetings passed both directions with Google and MyMemory; simulated inline replacement passed. Both pinned Argos packages passed real HTTP Range resume, size/hash checks, CPU inference in both directions, idle worker shutdown/restart and fallback. Real worker profile changes tested up to two threads in Battery saver and four in normal mode.
- Resource engineering: global focus and foreground notifications wake the monitor without content capture, active field edit notifications wake immediately, redundant full metadata probes are removed on idle focus checks and repeated unchanged configuration is preserved. Attached-field fallback timer is 550 ms (previous 75 ms) or 1100 ms in saver, plus immediate event wakeups. WPF image resources are reused and frozen. These are measured code/cadence changes, not proof of Windows CPU or RAM targets.
- Actual Windows WPF layout, RTL rendering, real UI Automation in each supported app, selected-text bridge, Windows focus hooks, real RAM/CPU goals, tray interaction and Windows 10/11 acceptance have not been independently run on Windows in this Linux environment. COMPATIBILITY.md provides application-by-application synthetic tests; tools/Measure-TypeLingo.ps1 is included for real Windows process sampling (not executed here).
- Windows Python runtime files are byte-identical to 0.7.0; engine worker script supports battery profile selection. Source includes code, tests, asset/vector sources, docs, benchmark script and sample test page but excludes runtime cache and compiled outputs. No 0.9.0 installer/repository work has begun.

Verification output:

```
Cadence: attached idle fallback 75 ms → 550 ms; saver 1100 ms (event wakeups are additional; not a Windows CPU benchmark).
Hello, my friend. / سلام دوست من
Live inline simulation: Replaced / hello my friend
Google True: سلام
Google False: hello
MyMemory True: سلام
MyMemory False: Hi
658 checks passed
```
