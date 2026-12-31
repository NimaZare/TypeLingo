#!/usr/bin/env python3
"""Build Linux release packages from the tagged source (no downloaded binaries)."""
import argparse
import hashlib
import os
import re
import shutil
import subprocess
import sys
import tarfile
import tempfile
from pathlib import Path
from xml.etree import ElementTree

ROOT = Path(__file__).resolve().parent.parent
DEB_REQUIRES = (
    "python3 (>= 3.10), python3-gi, gir1.2-gtk-3.0, gir1.2-atspi-2.0, "
    "at-spi2-core, python3-venv"
)
RPM_REQUIRES = "python3 >= 3.10, python3-gobject, gobject-introspection, gtk3, at-spi2-core, python3-pip"


def command(*args, **kwargs):
    return subprocess.check_output(args, cwd=ROOT, text=True, **kwargs).strip()


def copy_file(source, target):
    target.parent.mkdir(parents=True, exist_ok=True)
    shutil.copyfile(source, target)
    target.chmod(0o644)


def write_file(path, contents, mode=0o644):
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(contents, encoding="utf-8")
    path.chmod(mode)


def copy_payload(target, version, commit, tracked=None):
    # Keep the same relative paths used by the application. No build caches,
    # test files, editor secrets, model archives or runtime binaries enter packages.
    for p in sorted((ROOT / "linux").rglob("*")):
        rel = p.relative_to(ROOT)
        if (tracked is None or rel.as_posix() in tracked) and p.is_file() and not p.is_symlink() and not (
            {"tests", "__pycache__", ".venv", "venv", "build", "dist", ".pytest_cache"} & set(rel.parts)
        ) and p.suffix.lower() in {".py", ".md", ".txt", ".css", ".json", ".svg", ".png"}:
            copy_file(p, target / rel)
    if not (target / "linux/typelingo.py").is_file() or not (target / "linux/README.md").is_file():
        raise RuntimeError("Linux entry point or documentation missing")
    copy_file(ROOT / "engine/worker.py", target / "engine/worker.py")
    for p in sorted((ROOT / "engine").glob("NOTICE*")):
        if p.is_file() and (tracked is None or p.relative_to(ROOT).as_posix() in tracked):
            copy_file(p, target / "engine" / p.name)
    for p in sorted((ROOT / "src/TypeLingo.App/Assets").rglob("*")):
        if (tracked is None or p.relative_to(ROOT).as_posix() in tracked) and p.is_file() and not p.is_symlink() and p.suffix.lower() in {".png", ".svg", ".ttf", ".txt", ".md"}:
            copy_file(p, target / p.relative_to(ROOT))
    for name in ("LICENSE", "CHANGELOG.md", "PRIVACY.md", "SECURITY.md", "COMPATIBILITY.md"):
        copy_file(ROOT / name, target / name)
    # Standalone binary readme avoids broken repo-only image/document links.
    copy_file(ROOT / "docs/BINARY-README.md", target / "README.md")
    # This readme is Linux-specific and remains useful in the extracted tar.
    copy_file(ROOT / "docs/LINUX-PACKAGING.md", target / "LINUX-INSTALL.md")
    write_file(target / "BUILD-INFO.txt",
               f"TypeLingo {version}\nSource commit: {commit}\n"
               "Target: Linux x86_64; system GTK/Python runtime\n"
               "Offline CPU worker uses an optional separate Python 3.11–3.13 virtual environment.\n"
               "GitHub Releases publishes only after Windows and Linux gates pass.\n")
    write_file(target / "typelingo", """#!/bin/sh
set -eu
ROOT=$(CDPATH= cd -- "$(dirname -- "$0")" && pwd -P)
exec /usr/bin/python3 "$ROOT/linux/typelingo.py" "$@"
""", 0o755)


def stage_installed(payload, root):
    shutil.copytree(payload, root / "usr/share/typelingo")
    write_file(root / "usr/bin/typelingo", """#!/bin/sh
set -eu
exec /usr/bin/python3 /usr/share/typelingo/linux/typelingo.py "$@"
""", 0o755)
    write_file(root / "usr/share/applications/typelingo.desktop", """[Desktop Entry]
Version=1.0
Type=Application
Name=TypeLingo
Comment=Think in your language. Type in any language.
Exec=typelingo
Icon=typelingo
Terminal=false
Categories=Utility;Accessibility;
StartupNotify=true
""")
    # Original icon asset; pixmaps supports arbitrary dimensions.
    copy_file(ROOT / "src/TypeLingo.App/Assets/brand.png", root / "usr/share/pixmaps/typelingo.png")
    write_file(root / "usr/share/doc/typelingo/copyright",
               "TypeLingo software (MIT):\n" + (ROOT / "LICENSE").read_text(encoding="utf-8") +
               "\nIncluded Vazirmatn font (SIL OFL 1.1):\n" +
               (ROOT / "src/TypeLingo.App/Assets/OFL.txt").read_text(encoding="utf-8"))


def build_deb(stage, output, version):
    write_file(stage / "DEBIAN/control", f"""Package: typelingo
Version: {version}
Architecture: amd64
Section: utils
Priority: optional
Maintainer: TypeLingo contributors
Homepage: https://nimazare.ir/
Depends: {DEB_REQUIRES}
Description: live Persian and English translation for supported desktop fields
 TypeLingo uses system GTK and AT-SPI for text controls.
 Optional offline language packs use a separate Python environment.
""")
    subprocess.run(["dpkg-deb", "--root-owner-group", "--build", str(stage), str(output)], check=True)
    subprocess.run(["dpkg-deb", "--info", str(output)], check=True)


def build_rpm(stage, output, version, scratch):
    top = scratch / "rpmbuild"
    for d in ("BUILD", "BUILDROOT", "RPMS", "SOURCES", "SPECS", "SRPMS"):
        (top / d).mkdir(parents=True)
    # Source tar only from the staged /usr paths (not Debian metadata).
    source = top / "SOURCES/typelingo-install.tar.gz"
    with tarfile.open(source, "w:gz") as tar:
        tar.add(stage / "usr", arcname="usr")
    spec = top / "SPECS/typelingo.spec"
    # RPM's automatic Python compilation operates differently across host
    # distributions and must not rewrite the package's /usr/share source.
    write_file(spec, f"""Name: typelingo
Version: {version}
Release: 1
Summary: Live Persian and English translation for supported desktop fields
License: MIT AND OFL-1.1
URL: https://nimazare.ir/
Source0: typelingo-install.tar.gz
BuildArch: x86_64
AutoReqProv: no
Requires: {RPM_REQUIRES}
%global debug_package %{{nil}}
%global _enable_debug_package 0
%global __debug_install_post %{{nil}}
%global __os_install_post %{{nil}}

%description
TypeLingo uses system GTK and AT-SPI for text controls. The optional CPU-only
offline worker uses a separate Python environment and language packs.

%prep
%setup -q -c -T

%build

%install
mkdir -p "%{{buildroot}}"
tar -xzf "%{{SOURCE0}}" -C "%{{buildroot}}"

%files
%license /usr/share/doc/typelingo/copyright
/usr/bin/typelingo
/usr/share/typelingo
/usr/share/applications/typelingo.desktop
/usr/share/pixmaps/typelingo.png

""")
    subprocess.run(["rpmbuild", "-bb", "--define", f"_topdir {top}", str(spec)], check=True)
    built = list((top / "RPMS").rglob("*.rpm"))
    if len(built) != 1:
        raise RuntimeError(f"Expected exactly one RPM, got {built}")
    shutil.copyfile(built[0], output)
    subprocess.run(["rpm", "-qip", str(output)], check=True)


def digest(p):
    with p.open("rb") as f:
        h = hashlib.sha256()
        for chunk in iter(lambda: f.read(1024 * 1024), b""):
            h.update(chunk)
        return h.hexdigest()


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    scope = parser.add_mutually_exclusive_group(required=True)
    scope.add_argument("--tag", help="Official release tag (must match HEAD and csproj)")
    scope.add_argument("--preview", action="store_true", help="Untagged local build only; never for GitHub Release")
    parser.add_argument("--deb-only", action="store_true", help="Local preview only, when rpmbuild isn't installed")
    args = parser.parse_args()
    if args.deb_only and not args.preview:
        parser.error("Official builds must produce every package")
    version = ElementTree.parse(ROOT / "src/TypeLingo.App/TypeLingo.csproj").findtext(".//Version")
    if not re.fullmatch(r"\d+\.\d+\.\d+", version or ""):
        raise ValueError("Invalid application version")
    commit = "unverified local preview"
    tracked = None
    if not args.preview:
        if args.tag != f"v{version}":
            raise ValueError("Tag/version mismatch")
        commit = command("git", "rev-parse", "HEAD")
        if not re.fullmatch(r"[0-9a-f]{40}", commit) or command("git", "rev-list", "-n", "1", args.tag) != commit:
            raise ValueError("Tag does not refer to the checked-out commit")
        if command("git", "status", "--porcelain"):
            raise ValueError("Release requires a clean tagged source tree")
        tracked = set(command("git", "ls-files", "-z").split("\x00"))
        bad = [p for p in tracked if re.search(r"(^|/)(bin|obj|artifacts|build-cache|test-models|__pycache__|\.venv)(/|$)|^engine/runtime/|\.tar\.gz$|\.(exe|dll|msi|zip|deb|rpm|pdb|pfx|p12)$", p, re.I)]
        if bad:
            raise ValueError("Binary or generated output is tracked: " + ", ".join(bad))
    output = ROOT / ("artifacts/linux-preview" if args.preview else "artifacts/linux-release")
    if output.exists():
        shutil.rmtree(output)
    output.mkdir(parents=True)
    with tempfile.TemporaryDirectory() as directory:
        work = Path(directory)
        payload = work / f"TypeLingo-{version}-Linux-x64"
        copy_payload(payload, version, commit, tracked)
        tar_path = output / f"TypeLingo-{version}-Linux-x64.tar.gz"
        with tarfile.open(tar_path, "w:gz") as tar:
            def ownership(info):
                info.uid = info.gid = 0
                info.uname = info.gname = "root"
                return info
            tar.add(payload, arcname=payload.name, filter=ownership)
        stage = work / "install"
        stage_installed(payload, stage)
        build_deb(stage, output / f"TypeLingo-{version}-Linux-amd64.deb", version)
        if not args.deb_only:
            build_rpm(stage, output / f"TypeLingo-{version}-Linux-x86_64.rpm", version, work)
    assets = sorted(output.iterdir())
    write_file(output / "SHA256SUMS.txt", "".join(f"{digest(p)}  {p.name}\n" for p in assets))
    print(f"Built and hashed {len(assets)} Linux artifacts in {output}")


if __name__ == "__main__":
    main()
