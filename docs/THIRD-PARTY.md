# Third-party components and notices

The TypeLingo application source is MIT licensed. Dependencies, platform marks, fonts, and downloaded models keep their own licensing terms. See the notices shipped inside the Windows release and upstream project documentation.

| Component | Version | License / reference |
|---|---|---|
| .NET and WPF | 10.0.16 runtime | MIT and third-party notices from actual restored runtime packages |
| CPython embedded Windows x64 | 3.11.9 | PSF license, bundled runtime/LICENSE.txt |
| CTranslate2 | 4.6.0 | MIT, engine/NOTICE-ctranslate2.txt |
| SentencePiece | 0.2.1 | Apache 2.0, engine/NOTICE-sentencepiece.txt |
| NumPy | 1.26.4 | BSD and bundled dependency notices |
| PyYAML | 6.0.2 | MIT |
| setuptools | 75.8.0 | MIT and bundled notices |
| Microsoft VC++ runtime | 14.44.35112 package, selected DLL | Microsoft runtime redistribution terms; see [supported VC redistributables](https://learn.microsoft.com/en-us/cpp/windows/latest-supported-vc-redist) |
| Vazirmatn | bundled font | SIL Open Font License (src/TypeLingo.App/Assets/OFL.txt) |
| Inno Setup | 6.7.4 build compiler | [Inno Setup license and project](https://jrsoftware.org/inno-setup), compiler only, not stored in this repository |
| Argos Translate model packages | 1.5 fa_en / en_fa | Separate pinned upstream packages, notices and model metadata delivered by each package; not redistributed in the app or Git repository |

Platform names and symbols are used for informational compatibility labels; their respective owners retain trademark rights. Provider services (Google, MyMemory, Proton web) have independent terms and privacy policies. No API credentials are included.

Linux uses system GTK and AT-SPI accessibility libraries and Python. Its local offline dependencies are installed separately into a user-owned environment; consult the [Linux guide](../linux/README.md) and individual dependency licenses. The distribution packages do not assign the MIT application license to external dependencies or model files.
