# Release and installation guide — TypeLingo 1.0.0

The first public release is generated from the version-tagged source by GitHub Actions. Do not commit or manually upload Windows executables, model files, or local Linux packages as official release artifacts.

## 1. Create or update the repository

Use your own GitHub repository (intended: NimaZare/TypeLingo). If it already contains commits, clone and merge the supplied source rather than overwriting or force-pushing. For a new repository, create it empty and public (no conflicting README/license files).

From the extracted source directory:

~~~bash
git init -b main
git add .
git commit -m "Prepare TypeLingo 1.0.0"
git remote add origin https://github.com/NimaZare/TypeLingo.git
git push -u origin main
~~~

Check Actions → Build and test. **Do not tag until both platform jobs pass and you have completed the relevant acceptance tests** in [the product release checklist](PRODUCT-RELEASE-CHECKLIST.md). Protect main and release tags. If a problem is found, fix it before tagging.

## 2. Publish the first public release

~~~bash
git tag -a v1.0.0 -m "TypeLingo 1.0.0"
git push origin v1.0.0
~~~

Alternatively, on GitHub use Actions → **Build official release** → Run workflow, select main and enter the exact version tag. The workflow requires successful CI on that commit, creates the public tag only after every artifact and test gate succeeds, and never moves an existing tag or replaces a release. No personal token is required.

The matching tag triggers the official build:

- Windows: restore pinned .NET x64, rebuild hash-locked offline runtime, run regression and local inference tests, publish self-contained app, compile Inno Setup and test install/reinstall/uninstall.
- Linux: test separate client; build DEB, RPM and portable tarball. Check package installation/launch and test Linux compatibility paths on the designated runners.
- Publish only once required Windows and Linux build jobs pass; check the exact release files and SHA-256 manifest. Public repositories generate GitHub provenance attestations. The scoped GITHUB_TOKEN is supplied by Actions; do not store personal tokens or signing keys in Git.

Expected release files:

| Filename | System |
|---|---|
| TypeLingo-1.0.0-Setup-x64.exe | Windows installer |
| TypeLingo-1.0.0-Portable-x64.zip | Windows portable |
| TypeLingo-1.0.0-Linux-amd64.deb | Debian-family Linux |
| TypeLingo-1.0.0-Linux-x86_64.rpm | Fedora/RPM-family Linux |
| TypeLingo-1.0.0-Linux-x64.tar.gz | Linux portable |
| TypeLingo-1.0.0-Source.zip | Exact tagged source |
| SHA256SUMS.txt | SHA-256 of all six files |

Check workflow logs and Releases for the result. The workflow refuses to overwrite an existing official release. If a job fails, correct it before publishing; rerun the same workflow only for transient failures. If tagged source must change, use a new version/tag, not a silently changed public release.

## 3. Windows installation and upgrades

Install only on supported Windows 10/11 x64. Windows support depends on the OS build and .NET 10. Default path: %LOCALAPPDATA%/Programs/TypeLingo. Setup runs per-user without elevation by default. Alternatively, extract the complete Portable x64 ZIP and run TypeLingo.exe.

- Start Menu shortcut included, desktop shortcut and startup optional. Translation-at-launch follows the application's settings. On fresh install the default is off.
- Upgrades reuse the stable app ID and install path and preserve preferences, consent, models, shortcuts, theme and exclusions. The installer asks a running supported copy to close. If it cannot, use tray → Exit yourself; the installer must not kill unrelated processes.
- Uninstall removes the application and matching startup entry. Existing preferences and model packs are kept unless the user separately opts to delete them; silent uninstall retains them.
- Portable and installed copies share per-user data and the single-instance mutex; avoid running duplicate copies. If moving a portable app, disable its old startup entry first.

Windows release executables are unsigned. SmartScreen may warn. Never disable Windows security controls; use hashes, provenance and verified source to decide whether to install. Provenance is not an Authenticode signature.

## 4. Linux installation and supported scope

Read [the Linux client guide](../linux/README.md) and [distribution packaging guide](LINUX-PACKAGING.md), including dependency and desktop-session requirements. Linux's AT-SPI accessibility backend is distinct from Windows UI Automation. A package for a distribution does not guarantee compatibility with every application or display server. Linux currently has a separately scoped preview designation.

From the release folder, after verifying SHA-256:

~~~bash
# Debian/Ubuntu/Mint
sudo apt install ./TypeLingo-1.0.0-Linux-amd64.deb
# Fedora-family RPM
sudo dnf install ./TypeLingo-1.0.0-Linux-x86_64.rpm
~~~

Use the application menu or `typelingo` as your normal desktop user. Never run it with sudo. The portable tarball needs system GTK/Python/accessibility dependencies as explained in the Linux guide. Install optional offline Python dependencies and the pinned language packs as directed there; no separate app executable is fetched after installation.

## 5. Verify downloaded assets

~~~bash
sha256sum TypeLingo-1.0.0-Linux-amd64.deb
gh attestation verify TypeLingo-1.0.0-Linux-amd64.deb --repo NimaZare/TypeLingo
~~~

~~~powershell
Get-FileHash .\TypeLingo-1.0.0-Setup-x64.exe -Algorithm SHA256
gh attestation verify .\TypeLingo-1.0.0-Setup-x64.exe --repo NimaZare/TypeLingo
~~~

Compare each hash to SHA256SUMS.txt. Attestation checks apply to public repository builds with published attestations.

## Local build / development

The official Windows release script runs only on Windows. For a development build:

~~~powershell
python engine/prepare.py
dotnet run --project tests/Tests.csproj -c Release
dotnet publish src/TypeLingo.App/TypeLingo.csproj -c Release -r win-x64 --self-contained true
~~~

See the Linux guide and build scripts for native Linux package and testing commands. A locally built binary or package is suitable for acceptance testing, not an official public GitHub asset.

## راهنمای فارسی انتشار

۱. مخزن GitHub خود را ایجاد کنید یا سورس را به‌صورت عادی در مخزن موجود ادغام کنید. دستورهای بخش ۱ را اجرا کنید.
۲. پس از موفقیت CI هر دو سیستم و بررسی [چک‌لیست پذیرش](PRODUCT-RELEASE-CHECKLIST.md)، تگ v1.0.0 را مطابق بخش ۲ روی GitHub ارسال کنید.
۳. GitHub Actions بسته‌های Windows و Linux، سورس و SHA256SUMS را می‌سازد؛ تنها پس از قبولی بررسی‌های لازم انتشار رسمی انجام می‌شود.
۴. فایل اجرایی را دستی به مخزن اضافه نکنید. Linux دامنه سازگاری مستقل دارد؛ جزئیات را در راهنمای مخصوص آن ببینید.
