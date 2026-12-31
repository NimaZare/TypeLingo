# Contributing

Thanks for improving TypeLingo. Keep changes focused, describe the problem and test the user-facing entry point. Preserve the Aurora Glass Windows design and bilingual UI; Linux is a separate backend and must keep its scope honest.

1. Fork the repository and create a feature branch.
2. Windows: use .NET SDK 10.0.405 and the documented Python 3.11.9 runtime inputs. Run `python engine/prepare.py` as needed, then `dotnet run --project tests/Tests.csproj -c Release`.
3. Linux: install GTK3, PyGObject and AT-SPI as described in [linux/README.md](linux/README.md), then run `python3 -m unittest discover -s linux/tests` and the native smoke test in an isolated desktop session.
4. Test the [Windows matrix](COMPATIBILITY.md) or Linux guide for affected platform behavior using only synthetic inputs.
5. Submit a pull request with the observed results, platform/session versions, test commands, and anything you could not verify.

Never commit executable builds, dependency/runtime caches, downloaded model packs, credentials, typing history, or screenshots with private data. GitHub Actions generates official assets from tags after both platform checks pass. Report vulnerabilities privately via [SECURITY.md](SECURITY.md). See [architecture](docs/ARCHITECTURE.md) for the source modules and [release procedure](docs/RELEASE.md) for the maintainer workflow.
