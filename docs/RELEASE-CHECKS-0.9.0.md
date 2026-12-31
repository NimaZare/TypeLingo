# TypeLingo 0.9.0 verification

## Completed in the development environment
- 674 regression checks passed, including actual Persian/English local inference using both downloaded model packs.
- Clean Release publication of the Windows x64 self-contained application succeeded with SDK 10.0.405 and runtime 10.0.16.
- Both GitHub Actions workflow files passed actionlint.
- All PowerShell build scripts parsed successfully.
- Source package excludes generated runtime, EXEs, DLLs, archives, build caches and bin/obj output.
- The separate local Windows portable preview is for acceptance testing only; it is not an official GitHub release asset.

## Pending on Windows and GitHub
- Actual WPF layout at different scaling levels and guide icon direction.
- Compile Inno Setup using the pinned signed compiler and run Windows installer tests on a hosted runner.
- First real tag-triggered GitHub Actions build, provenance and release publication.
- Real app compatibility, resource measurements and cross-version upgrades.

Follow [RELEASE.md](RELEASE.md) to publish. No executable is signed with an Authenticode certificate; do not bypass operating-system protections.
