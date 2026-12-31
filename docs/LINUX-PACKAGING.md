# TypeLingo on Linux x64

Linux uses the system Python/GTK3 and AT-SPI accessibility APIs rather than Windows UI Automation. It supports native accessible text fields where the application exposes an editable, focused, nonsensitive control. Some browsers, toolkits, sandboxed applications, Wayland sessions and global shortcut/tray implementations vary; unavailable controls are skipped. The Windows build remains separate.

The intended targets are Ubuntu/Debian/Linux Mint and their compatible derivatives, Fedora and other compatible RPM-based distributions, and a portable launch directory for other GTK3 systems (for example Arch). Installation in a container or an automated X11 window test is not proof of compatibility with all editors, desktops, or Wayland sessions.

## Install from GitHub Releases

Check the **SHA256SUMS.txt** manifest against the downloaded filename before using the package:

```bash
sha256sum -c --ignore-missing SHA256SUMS.txt
```

The official public-repository assets also have GitHub artifact attestations. The Linux packages are not independently signed distribution repository packages; follow normal distro security prompts. Install a locally downloaded Release asset, not an unverified executable.

**Ubuntu 22.04/24.04 and newer, Debian 12/13, Linux Mint:**

```bash
sudo apt install ./TypeLingo-1.0.0-Linux-amd64.deb
typelingo
```

**Fedora 43/44 and newer where system dependencies are available:**

```bash
sudo dnf install ./TypeLingo-1.0.0-Linux-x86_64.rpm
typelingo
```

The native packages install a desktop launcher, the application under /usr/share/typelingo, and a /usr/bin/typelingo wrapper. Upgrades replace application files, not user configuration or language pack files. Close TypeLingo first. No network translation consent is preselected by the installer, and no system-wide startup service is installed.

**Portable package for other distributions:**

```bash
tar -xzf TypeLingo-1.0.0-Linux-x64.tar.gz
cd TypeLingo-1.0.0-Linux-x64
./typelingo
```

Use your distribution's package manager to install the system dependencies first, if missing:

| Distribution | Packages |
|---|---|
| Debian, Ubuntu, Mint | `python3`, `python3-gi`, `gir1.2-gtk-3.0`, `gir1.2-atspi-2.0`, `at-spi2-core`, `python3-venv` |
| Fedora | `python3`, `python3-gobject`, `gobject-introspection`, `gtk3`, `at-spi2-core`, `python3-pip` |
| Arch | `python`, `python-gobject`, `gtk3`, `at-spi2-core` |

This tarball is not an AppImage and does not bundle GTK, Python, models, or Python binary wheels. Use it directly after installing dependencies; no root privileges are needed to run TypeLingo. For source use `/usr/bin/python3 linux/typelingo.py` with the same dependencies.

## Optional offline translation

The GUI uses the distribution's own Python interpreter for PyGObject. The CPU worker supports a separate CPython 3.11–3.13 virtual environment; use a compatible Python if the distribution's default interpreter is newer. For example, on Fedora 44 the system Python can be 3.14, while `python3.13` is available as a separate package:

```bash
# Fedora if required: sudo dnf install python3.13
# On Debian 12 use python3.11 or Debian 13 use python3.13;
# Ubuntu 24.04 can use python3.12. Choose the available 3.11–3.13.
venv="${XDG_DATA_HOME:-$HOME/.local/share}/TypeLingo/venv"
python3.13 -m venv "$venv"
# Native package; use linux/requirements-offline.txt from the extracted folder for portable.
"$venv/bin/python" -m pip install --only-binary=:all: --no-deps \
  -r /usr/share/typelingo/linux/requirements-offline.txt
export TYPELINGO_OFFLINE_PYTHON="$venv/bin/python"
typelingo --install-pack fa_en
typelingo --install-pack en_fa
```

The pack command validates exact model bytes and SHA-256. Models are downloaded separately and remain under your account. To verify offline translation headlessly:

```bash
typelingo --translate 'سلام دوست من' --direction fa_en --mode offline
typelingo --translate 'Hello, my friend.' --direction en_fa --mode offline
```

No separate paid API key is required for local inference. See the application's Linux instructions for limitations and privacy controls.

## Uninstall

Close TypeLingo and use `sudo apt remove typelingo` or `sudo dnf remove typelingo`. Portable users can remove the extracted directory. Remove local preferences/model data only when you explicitly want to delete them, not simply when replacing the application.

## Building / releasing

GitHub Actions builds all Windows and Linux packages from the exact Git tag on hosted runners. Linux checks include and are gated on unit tests, packaged GUI startup under an isolated D-Bus/Xvfb session, portable startup, installed Ubuntu package and real both-direction CPU offline inference, same-version reinstall/uninstall and Debian/Fedora package installation and startup. The release step only runs after both platform jobs pass and rechecks all hashes. These are checks performed by the workflow when it runs, not a claim of successful GitHub execution before it runs. See `docs/RELEASE.md`.

For a local developer preview, install `dpkg-deb` and `rpmbuild` (the Debian/Ubuntu package `rpm` provides the RPM tooling), then use:

```bash
python3 build/linux-package.py --preview
```

When the RPM tool is unavailable, `--preview --deb-only` creates only the Debian and portable test artifacts. Never upload developer preview files as official Release assets. 
