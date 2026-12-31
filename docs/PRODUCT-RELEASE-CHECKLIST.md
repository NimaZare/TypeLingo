# TypeLingo 1.0.0 product release checklist

The 1.0.0 source is intended for the first public tag. A source handoff and local compilation are not a successful GitHub release. Never publish a broken or unverified platform asset.

## Gates for the maintainer

- [ ] Source tag and project versions match; repository clean, no keys, models, local profiles, generated binaries or unapproved user records.
- [ ] Public repository has MIT license, README, contribution and issue templates, privacy/security notice and dependency credits.
- [ ] Branch CI is green on Windows and Linux. A fresh tag build tests both platforms and makes exact release assets, verifies hashes, and attests public builds.
- [ ] Fresh Windows install/update/uninstall and portable start on actual supported Windows builds. Check compact UI at 100%, 125%, 150% DPI, both languages, every settings/guide page.
- [ ] Verify the actual cross-app translation in compatible fields, continuation, caret, undo, stale focus, switching and online revoke; run the field safety tests with synthetic data. Test real offline inference with both packs and no network connection.
- [ ] Check Firefox/Chrome and other supported candidate apps via the compatibility matrix; verify safe failure in unavailable or readonly fields.
- [ ] Linux: install the generated DEB on Ubuntu/Debian, RPM on Fedora, and use the portable tarball on a supported distro. Launch the actual client on a compatible desktop session and verify editable field translation and protected-field rejection; test absence of accessibility support without a crash or unsafe fallback. Confirm user preferences/models remain after reinstall and removal.
- [ ] Confirm Linux scope and limitations shown in both apps, READMEs and release notes. Never claim support for an untested desktop/session or parity with Windows.
- [ ] Check public release files are exactly the verified artifacts from the workflow run. Check download hashes and GitHub attestation in a fresh environment. Verify release UI links against the actual repository.
- [ ] Check whether Google/MyMemory provider rules, quotas and retention still permit the intended use; unofficial endpoint availability is not guaranteed. Offline mode must never send draft text. A provider-specific outage is not a reason to bypass consent or protections.
- [ ] Provide user support links, triage path, known limitations and clear installation prerequisites. No donation destination is advertised unless verified.
- [ ] Keep signing status explicit (unsigned Windows executables, GitHub artifact provenance is not an Authenticode signature).
- [ ] Track errors from public feedback and prioritize fixes to safety, stale replacement, install/upgrade, and data retention.

## Scope of this release

Windows is the mature client from v0.9.0 with the accepted visual design. Linux is its native accessibility-based companion and has separately documented compatibility and feature coverage. macOS remains planned. The Linux badge is a preview designation until real distro and desktop acceptance is complete.

A local Linux test of shared Windows C# core code is not a Windows desktop acceptance test. A Linux CLI/engine test is not a demonstration of automatic replacement inside another app. Promotional captures must correspond to what was actually run and be labeled accordingly.
