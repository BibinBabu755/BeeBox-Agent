<p align="center"><img src="agent/BeeBox.Agent/beeboxagent.ico" width="72" alt="BeeBox Agent icon"></p>

<h1 align="center">BeeBox Agent</h1>

<p align="center"><b>BeeBox Agent — strict offline edition</b><br>
Local clock, computer metrics, media controls, and shortcuts on an Android panel, connected over USB only.<br>
No online widgets, cloud integrations, Wi-Fi pairing, or automatic update checks.</p>

<p align="center">
  <a href="#quick-start"><b>Build and install this branch</b></a> ·
  <a href="PRIVACY.md"><b>Offline and privacy policy</b></a>
</p>

<p align="center">
  <a href="LICENSE"><img src="https://img.shields.io/badge/license-MIT-blue" alt="MIT license"></a>
</p>

This branch is a source-modified offline edition of the upstream project. **Do not use the upstream release APK,
release downloads, or setup scripts**: those install the full online-enabled BeeBox Agent, not this offline build.

## What you can do

The settings page allows local time, system metrics, process monitoring, media controls, local photos, volume, shortcuts,
notes, checklists, counters, and other built-in local widgets. Internet-dependent widgets and integrations are excluded from the supported catalog and removed from the
active configuration at load. Updates must be installed manually from a trusted source; the agent does not check or
download releases. Shortcuts can launch other programs: BeeBox Agent does not block those programs' own network access
(for example, Spotify may connect when opened).

This is an application-level offline policy, not a replacement for an operating-system firewall. It blocks the agent’s
HTTP clients and the panel’s external WebView requests, but it does not prevent other programs you launch from using
the network. For a machine-wide no-network guarantee, also disconnect networking or use an OS firewall.

## Quick start

You need an Android 5+ phone, a USB data cable, .NET 10 SDK, JDK 17, Android SDK Platform 35, and Android Platform-Tools
(`adb` available in `PATH`).
The build may need internet access once to restore dependencies; the resulting BeeBox Agent runtime blocks external panel
requests and agent HTTP connections.

Enable USB debugging, connect the phone, and accept its authorization prompt before installing.
Build this branch from the repository root in PowerShell:

```powershell
.\scripts\build.ps1
$apk = Get-ChildItem .\dist\BeeBoxAgent-*.apk | Sort-Object LastWriteTime -Descending | Select-Object -First 1
$agentZip = Get-ChildItem .\dist\BeeBoxAgent-*-win-x64.zip | Sort-Object LastWriteTime -Descending | Select-Object -First 1
Expand-Archive -LiteralPath $agentZip.FullName -DestinationPath "$env:LOCALAPPDATA\BeeBoxAgentOffline" -Force
adb install -r $apk.FullName
& "$env:LOCALAPPDATA\BeeBoxAgentOffline\BeeBoxAgent.exe"
```

Keep the agent running. Settings open at <http://127.0.0.1:8765>.
Only use artifacts built from this branch; automatic updates and Wi-Fi pairing are intentionally unavailable.

For build prerequisites and development checks, see the [development guide](docs/DEVELOPMENT.md). The upstream
[installation guide](docs/SETUP.md) describes the online edition; its download, Wi-Fi and update instructions do not
apply to this branch.

## Local dashboard

The default page shows a clock and local CPU, GPU, memory, disk and network metrics. The settings editor also exposes Local controls and Personal templates for the computer's media session, volume,
calendar, configured shortcuts, notes, checklists, counters, breathing exercises, and phone battery. Internet widgets
and remote integrations are not available in this edition; upstream guides linked below may describe features that
have been removed here.
For migration compatibility, the retained upstream source metadata still contains **142 widgets** and **32 templates**;
this build exposes only Home, Local controls, Personal, and the offline-approved widgets.

## Platform support

| | Windows | Linux | macOS |
|---|---|---|---|
| Release builds | x64 | x64 / ARM64, glibc | Apple silicon / Intel |
| CPU, RAM, disks, network, processes | ✓ | ✓ | ✓ |
| GPU data | Windows counters; NVIDIA via `nvidia-smi`; extra sensors via [LibreHardwareMonitor](docs/SETUP.md#librehardwaremonitor-on-windows) | NVIDIA / AMD; Intel clock | Apple silicon, when exposed by macOS |
| Media | System media sessions | `playerctl` | `nowplaying-cli`; Spotify / Music fallback |
| Volume | Native | `wpctl` / `pactl` | System output; availability varies by device |
| Agent interface | Tray icon + browser settings | Browser settings | Browser settings |

Widgets depend on the host's hardware, installed tools and permissions. Advanced Control Deck features have
[their own platform requirements](docs/CONTROL-DECK.md). Windows on ARM requires Windows 11.
Musl Linux (such as Alpine) has no release build. See the [full compatibility table](docs/SETUP.md#what-works-where).

## Documentation

| Guide | Contents |
|---|---|
| [Installation and connections](docs/SETUP.md) | Upstream install guide; not applicable to this offline branch |
| [User guide](docs/GUIDE.md) | Template gallery, widgets, AI integrations, editor, Claude Code prompts, webhooks and automation rules |
| [Appearance](docs/APPEARANCE.md) | Fonts, surfaces, presets, inheritance and live preview |
| [Control Deck](docs/CONTROL-DECK.md) | Audio, media, OBS, shortcuts, tasks, protocols, dependencies and platform limits |
| [Discord widget](docs/DISCORD.md) | Creating the Discord application, connecting it, controls and troubleshooting |
| [Development](docs/DEVELOPMENT.md) | Architecture, local demo, builds, tests, widget sources and isolated agent runs |
| [Contributing](CONTRIBUTING.md) | Contribution scope, review expectations, privacy and required checks |
| [Changelog](CHANGELOG.md) | Release history and unreleased changes |
| [Release checklist](docs/RELEASING.md) | Maintainer build, signing and publication workflow |

The [UMIDIGI BISON extras](extras/umidigi-bison) contain the reversible, no-root tune-up used on the original development phone.

## Security & privacy

The desktop settings server listens on `127.0.0.1:8765`. The Android app reaches the agent only through USB
(`adb reverse`) on a loopback port, with pinned TLS and an app key. The agent blocks external HTTP; the phone WebView
accepts bundled assets and the local agent bridge only. There are no update checks, telemetry, analytics, accounts,
or cloud integrations in this branch. While running, the agent has two loopback-only listeners: the fixed settings
port `127.0.0.1:8765` and a temporary, dynamically assigned TLS port for the USB tunnel. It does not open its
optional Wi-Fi/LAN listener.

This application-level policy does not constrain other applications launched by the user. For machine-wide network
isolation, disconnect network interfaces or use the operating system firewall.
The [privacy policy](PRIVACY.md) describes the offline policy and identifies which later sections are upstream-only.
To report a vulnerability, follow [SECURITY.md](SECURITY.md).

## Development

The agent uses **.NET 10**; the Android app uses **Kotlin and a WebView** with plain JavaScript widgets. The
optional iOS app is SwiftUI + `WKWebView` and reuses the Android panel assets; see
[ios/BeeBox Agent/README.md](ios/BeeBox Agent/README.md).
For Android builds, install **JDK 17** and **Android SDK Platform 35** (the SDK the app is built with; the app itself
runs on Android 5.0, API 21, and later).
Preview the panel and editor from source with Python 3, using simulated data:

```sh
python tools/demo-server.py
```

Open <http://127.0.0.1:8790/panel/> or <http://127.0.0.1:8790/settings/>.
See [development commands](docs/DEVELOPMENT.md#development) for running the agent, building the APK and testing changes.
Contributions are welcome; start with [CONTRIBUTING.md](CONTRIBUTING.md).

## Code signing policy

Free code signing provided by [SignPath.io](https://about.signpath.io/), certificate by
[SignPath Foundation](https://signpath.org/).

- **Windows agent:** SignPath Foundation accepted the project and a test-signed build passed; releases stay unsigned
  until the Foundation's release certificate is issued.
  The intended signing target is `BeeBoxAgent.exe` in the `win-x64` and `win-arm64` release zips, built by the
  [release workflow](.github/workflows/release.yml). Every signing request requires manual approval.
  Bundled runtime and library notices are in [THIRD-PARTY-NOTICES.txt](agent/BeeBox.Agent/THIRD-PARTY-NOTICES.txt).
- **Android app:** release APKs use the project's own signing key, independently of SignPath.
- **Maintainer:** [BibinBabu755](https://github.com/BibinBabu755).
  Pull requests from other contributors are reviewed before merging.
- **Privacy:** see the [privacy policy](PRIVACY.md).

## Thanks

People who tested BeeBox Agent on their own hardware:

- [anandyakshit](https://github.com/anandyakshit): Android 7 support, on an Android 7.1.1 phone ([#73](https://github.com/ersinkoc/phonebox/issues/73)).

## Sponsor

<!-- sponsor: WrongStack -->
<p align="center">
  <a href="https://wrongstack.com">
    <img src="docs/sponsors/wrongstack.svg" width="900" alt="Sponsored by WrongStack — open-source AI coding with durable memory and multi-agent workflows. Explore wrongstack.com.">
  </a>
</p>
<p align="center">
  <strong>Supported by <a href="https://wrongstack.com">WrongStack</a></strong> ·
  An open-source AI coding agent that remembers your codebase.<br>
  <a href="https://wrongstack.com"><strong>Explore WrongStack →</strong></a> ·
  <a href="https://github.com/wrongstack/wrongstack"><strong>View on GitHub &amp; give it a star ★</strong></a>
</p>
<!-- /sponsor: WrongStack -->

## Star History

<a href="https://www.star-history.com/#BibinBabu755/BeeBox-Agent&Date">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="https://api.star-history.com/svg?repos=BibinBabu755/BeeBox-Agent&type=Date&theme=dark">
    <source media="(prefers-color-scheme: light)" srcset="https://api.star-history.com/svg?repos=BibinBabu755/BeeBox-Agent&type=Date">
    <img alt="Star history of BibinBabu755/BeeBox-Agent" src="https://api.star-history.com/svg?repos=BibinBabu755/BeeBox-Agent&type=Date">
  </picture>
</a>

## License

[MIT](LICENSE)
