# MSFS Flight Launcher

Gets everything ready for a Microsoft Flight Simulator flight in one go. Works with MSFS 2020 and MSFS 2024 (Steam and Microsoft Store / Game Pass) on Windows 10 and 11.

1. Asks what aircraft you're flying and your departure and arrival airports.
2. Makes sure both airports are in your Community folder, copying them in from your airport storage folder if needed.
3. Starts the app your aircraft needs (Fenix, etc.) and the other programs you use every flight, and tells you which ones were already running or sitting in the system tray.
4. Starts MSFS from your own shortcut.
5. After the flight, offers to take the flight's airports back out of Community. They stay in your storage folder.

Every step can be turned off. Settings are edited in a small setup window (`MSFS Flight Launcher Setup.exe`).

## Download

Download the latest zip from the [Releases](../../releases) page. Installation and update instructions are in [package/README.txt](package/README.txt). What changed in each version is in [package/CHANGELOG.txt](package/CHANGELOG.txt).

## What's in this repository

| Path | What it is |
| --- | --- |
| `package/MSFS Flight Launcher.bat` | The launcher. A plain batch script you can read in Notepad. |
| `src/` | Source of the setup tool (`Setup.cs`), its manifest, icon and build script. |
| `package/BUILD.txt` | How the setup tool is built, and how to check a release against the source. |
| `.github/workflows/release.yml` | Builds the release on GitHub and submits it for code signing. |

The setup tool's build is reproducible: the same source and compiler give a byte-identical `.exe`. See [package/BUILD.txt](package/BUILD.txt).

## Code signing policy

Free code signing provided by [SignPath.io](https://about.signpath.io), certificate by [SignPath Foundation](https://signpath.org)

Only files built from the source code in this repository, by the [release workflow](.github/workflows/release.yml) on GitHub-hosted runners, are signed. Every signing request is approved by hand.

Team roles:

- Committers and reviewers: [donaldduck99](https://github.com/donaldduck99)
- Approvers: [donaldduck99](https://github.com/donaldduck99)

## Privacy policy

This program will not transfer any information to other networked systems unless specifically requested by the user or the person installing or operating it.

The launcher and the setup tool make no network connections of their own. They read and write their settings files in their own folder, copy airport folders between the Community and storage folders you choose, and start the programs and MSFS shortcut you choose. They need no administrator rights, don't change the registry and don't start with Windows. To uninstall, delete the folder.

## License

[MIT](LICENSE)
