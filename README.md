# DailyArt for Windows

[![Build EXE](https://github.com/Eastman1734/dailyart-desktop/actions/workflows/build.yml/badge.svg)](https://github.com/Eastman1734/dailyart-desktop/actions/workflows/build.yml)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)

**A museum painting on your Windows desktop, a new one every 15 minutes.**

DailyArt for Windows is a small desktop widget: a frameless window that shows one painting at a time, with a
full-screen viewer behind it. It is the desktop companion of [DailyArt for Android](https://github.com/Eastman1734/dailyart).
The whole program is a single C# file.

## Features

- **Frameless, resizable widget** with rounded corners and a caption (title, artist, date). It remembers its position and size.
- **A new painting every 15 minutes**, or flip through them by clicking or with the mouse wheel.
- **Tile-flip transitions**, a random one each time.
- **Full-screen slideshow**: a new painting every 2 minutes with the same transitions; drag or use the arrow keys, click to hide or show the caption and the save button, `Esc` to close.
- **Save** any painting to `Pictures\DailyArt`.
- **Optional autostart** with Windows.
- **Highest available resolution**: originals from The Met and Wikimedia Commons, up to 1686 px wide from Chicago,
  with a smaller copy as a fallback (also for files over 150 MB).
- **Local cache of about 2 GB**: the oldest viewed paintings are removed first.
- **Three sources**: The Met Open Access API, the Art Institute of Chicago API and Wikimedia Commons (found through Wikidata).

The interface is in Russian.

## Controls

![Click zones](docs/img/tap-zones.svg)

Right-click opens the menu:

| Menu item | Action |
| --- | --- |
| Следующая картина | next painting |
| Сохранить в «Изображения» | save to Pictures |
| Автозапуск: вкл/выкл | toggle autostart |
| Закрыть | close |

## Transitions

Squares, triangles, cubes, hexagons, diamonds and Penrose triangles, each shown at 25 %, 50 % and 75 % of the
animation (synthetic artwork, just to show the mechanics).

![Transitions](docs/img/transitions.png)

The Penrose transition uses the Robinson-triangle subdivision (P3 tiling).

![Penrose tiling](docs/img/penrose.png)

## Install

Requirements: **Windows 10 or 11**.

1. Download `DailyArt.exe` from the [latest release](../../releases/latest).
2. Run it. The executable is not signed, so SmartScreen may warn you: *More info* → *Run anyway*.
3. The first gallery takes a few minutes, because the candidate list is assembled first.

## Build

No SDK is needed: run `build.cmd`. It uses the C# compiler that ships with .NET Framework 4.x and starts the app.
CI builds the executable on every push to `main` and attaches it to a GitHub Release.

## Configuration

Data lives in `%LOCALAPPDATA%\DailyArtDesk`.

| What | Where |
| --- | --- |
| SOCKS5 proxy for downloads (optional) | `proxy.txt` in the data folder, `host:port` |
| Error log | `log.txt` in the data folder |
| Artists to search for | `Artists` in `DailyArt.cs` |
| Cache size | `Limit` in `DailyArt.cs` |
| Largest original to download | `MaxFile` in `DailyArt.cs` |
| Widget change interval | `slide` in `DailyArt.cs` |
| Slideshow interval | `timer` in `Open()` |

## Data sources and licensing

Paintings are **not** stored in this repository. The app downloads them at runtime from The Metropolitan Museum of Art,
the Art Institute of Chicago and Wikimedia Commons. Files on Commons have their own licences, which the app does not
check or display, and some artworks may still be protected by copyright in some countries. This source is meant for
personal viewing. This project is not affiliated with or endorsed by any of these institutions.

## License

[MIT](LICENSE) © 2026 Eastman1734. Museum and Wikimedia content is subject to the licences of its providers.
