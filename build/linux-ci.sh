#!/usr/bin/env bash
# Only GitHub's fresh Linux runner may install/remove the package; tests use
# temporary XDG locations and explicit local data, not the user's desktop.
set -euo pipefail
cd "$(dirname "${BASH_SOURCE[0]}")/.."
if [[ "${GITHUB_ACTIONS:-}" != true ]]; then
  echo 'This installer acceptance script requires a fresh GitHub-hosted runner.' >&2
  exit 2
fi
if [[ "$#" != 1 ]]; then
  echo "Usage: $0 --preview | vN.N.N" >&2
  exit 2
fi
target="$1"
sudo apt-get update
sudo apt-get install -y --no-install-recommends \
  python3-gi gir1.2-gtk-3.0 gir1.2-atspi-2.0 at-spi2-core python3-venv \
  dbus-x11 xvfb xauth openbox rpm fonts-dejavu-core
tmp="$(mktemp -d)"
trap 'rm -rf -- "$tmp"' EXIT
export XDG_CONFIG_HOME="$tmp/config" XDG_DATA_HOME="$tmp/data" XDG_CACHE_HOME="$tmp/cache" XDG_RUNTIME_DIR="$tmp/runtime"
mkdir -p "$XDG_CONFIG_HOME" "$XDG_DATA_HOME" "$XDG_CACHE_HOME" "$XDG_RUNTIME_DIR"
chmod 700 "$XDG_RUNTIME_DIR"
export NO_AT_BRIDGE=0 GDK_BACKEND=x11
/usr/bin/python3 -m unittest discover -s linux/tests
gtk_smoke(){
  timeout 60s dbus-run-session -- xvfb-run -a sh -c 'openbox >/dev/null 2>&1 & sleep 1; "$@"' sh "$@" --smoke-test
}
gtk_smoke /usr/bin/python3 linux/typelingo.py
if [[ "$target" == --preview ]]; then
  /usr/bin/python3 build/linux-package.py --preview
  directory="artifacts/linux-preview"
else
  /usr/bin/python3 build/linux-package.py --tag "$target"
  directory="artifacts/linux-release"
fi
(
  cd "$directory"
  sha256sum --strict -c SHA256SUMS.txt
)
directory="$(realpath "$directory")"
deb="$(find "$directory" -maxdepth 1 -type f -name '*.deb')"
rpm="$(find "$directory" -maxdepth 1 -type f -name '*.rpm')"
portable="$(find "$directory" -maxdepth 1 -type f -name '*.tar.gz')"
[[ -f "$deb" && -f "$rpm" && -f "$portable" ]]
# Portable package must start directly, without an installer or sudo.
mkdir "$tmp/portable"
tar -xzf "$portable" -C "$tmp/portable"
launcher="$(find "$tmp/portable" -maxdepth 2 -name typelingo -type f)"
[[ -x "$launcher" ]]
"$launcher" --version
gtk_smoke "$launcher"
# Ubuntu package acceptance is deliberately through the installed entry point.
sudo apt-get install -y "$deb"
typelingo --version
gtk_smoke typelingo
# A real offline test must never silently route to the network. The CLI installs
# the pinned Argos packages, verifies their expected bytes and SHA256, and then
# invokes the same local CPU worker used by the application.
if [[ "$target" != --preview ]]; then
  /usr/bin/python3 -m venv "$tmp/offline"
  "$tmp/offline/bin/python" -m pip install --only-binary=:all: --no-deps \
    -r /usr/share/typelingo/linux/requirements-offline.txt
  export TYPELINGO_OFFLINE_PYTHON="$tmp/offline/bin/python"
  # The release verifies real inference and exact pinned model imports. The
  # host runner's HTTP client obtains official upstream files, avoiding
  # ambiguity when a provider rejects the Python downloader in CI. The
  # application independently verifies checksum and size before extraction.
  for direction in fa_en en_fa; do
    model="$tmp/$direction.argosmodel"
    curl --fail --location --proto '=https' --proto-redir '=https' --retry 2 --connect-timeout 15 --max-time 240 \
      "https://argos-net.com/v1/translate-${direction}-1_5.argosmodel" -o "$model"
    timeout 300s typelingo --install-pack "$direction" --file "$model"
  done
  result_en="$(timeout 100s typelingo --translate 'سلام دوست من' --direction fa_en --mode offline)"
  result_fa="$(timeout 100s typelingo --translate 'Hello, my friend.' --direction en_fa --mode offline)"
  /usr/bin/python3 - "$result_en" "$result_fa" <<'PY'
import re, sys
en, fa = (x.strip() for x in sys.argv[1:])
assert re.search(r'[A-Za-z]', en), f"Persian→English inference failed: {en!r}"
assert re.search(r'[\u0600-\u06ff]', fa), f"English→Persian inference failed: {fa!r}"
assert 'سلام دوست من' not in en and 'Hello, my friend.' not in fa, "Input was returned unchanged"
print("Real CPU inference passed both language directions")
PY
fi
# A same-version reinstall and package uninstall must preserve per-user data.
printf 'synthetic acceptance data\n' > "$XDG_DATA_HOME/typelingo-ci-retention"
sudo dpkg -i "$deb"
test "$(cat "$XDG_DATA_HOME/typelingo-ci-retention")" = 'synthetic acceptance data'
sudo apt-get remove -y typelingo
hash -r
if [[ -e /usr/bin/typelingo || -e /usr/share/typelingo/linux/typelingo.py ]] || command -v typelingo; then echo "Package launcher or payload still installed" >&2; exit 1; fi
test "$(cat "$XDG_DATA_HOME/typelingo-ci-retention")" = 'synthetic acceptance data'
# Distro package installation and desktop startup on clean Debian and Fedora.
# Their distro updates may change; a real failure blocks release publication.
# These are headless GTK/X11 smoke tests, not Wayland or app-specific claims.
if [[ "$target" != --preview ]]; then
  docker run --rm --mount "type=bind,src=$directory,dst=/packages,readonly" debian:13-slim bash -euxc '
    apt-get update
    apt-get install -y --no-install-recommends /packages/*.deb dbus-x11 xvfb xauth openbox fonts-dejavu-core
    useradd -m typelingoci
    install -d -m 700 -o typelingoci -g typelingoci /home/typelingoci/runtime
    runuser -u typelingoci -- env HOME=/home/typelingoci typelingo --version
    timeout 60s runuser -u typelingoci -- env HOME=/home/typelingoci XDG_RUNTIME_DIR=/home/typelingoci/runtime NO_AT_BRIDGE=0 GDK_BACKEND=x11 dbus-run-session -- xvfb-run -a sh -c "openbox >/dev/null 2>&1 & sleep 1; typelingo --smoke-test"
    apt-get remove -y typelingo
    hash -r
    if [[ -e /usr/bin/typelingo || -e /usr/share/typelingo/linux/typelingo.py ]] || command -v typelingo; then echo "Package launcher or payload still installed" >&2; exit 1; fi'
  docker run --rm --mount "type=bind,src=$directory,dst=/packages,readonly" fedora:44 bash -euxc '
    dnf -y install /packages/*.rpm dbus-daemon xorg-x11-server-Xvfb xorg-x11-xauth openbox shadow-utils util-linux liberation-sans-fonts
    useradd -m typelingoci
    install -d -m 700 -o typelingoci -g typelingoci /home/typelingoci/runtime
    runuser -u typelingoci -- env HOME=/home/typelingoci typelingo --version
    timeout 60s runuser -u typelingoci -- env HOME=/home/typelingoci XDG_RUNTIME_DIR=/home/typelingoci/runtime NO_AT_BRIDGE=0 GDK_BACKEND=x11 dbus-run-session -- xvfb-run -a sh -c "openbox >/dev/null 2>&1 & sleep 1; typelingo --smoke-test"
    dnf -y remove typelingo
    hash -r
    if [[ -e /usr/bin/typelingo || -e /usr/share/typelingo/linux/typelingo.py ]] || command -v typelingo; then echo "Package launcher or payload still installed" >&2; exit 1; fi'
fi
