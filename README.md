# Saintapedia Quote Screensaver

[![GitHub release](https://img.shields.io/github/v/release/Saintapedia/screensaver)](https://github.com/Saintapedia/screensaver/releases)
[![Windows 10/11](https://img.shields.io/badge/Windows-10%20%7C%2011-blue?logo=windows)](https://github.com/Saintapedia/screensaver/releases)
[![.NET 10 bundled](https://img.shields.io/badge/.NET%2010-bundled%20(no%20install%20needed)-purple?logo=dotnet)](https://github.com/Saintapedia/screensaver/releases)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](LICENSE)

An elegant, animated Windows screensaver from **[Saintapedia](https://github.com/Saintapedia)** — built with C# and .NET 10 WinForms.

> **Zero prerequisites** — the .NET 10 runtime is bundled into the single `.scr` file.
> Just download, copy, and go.

Quotes float and bounce around the screen, smoothly fading in and out. **Out of the box it shows Catholic saint quotes** (offline built-ins + a larger set from GitHub). You can also load your own local files or any other GitHub source.

A subtle **Saintapedia** watermark drifts slowly around the lower-right of the screen by default (it keeps moving so it cannot burn into the display); turn it off under **Settings → Appearance**.

---

## 🚀 Quick Install (No build required)

> **Requires Windows 10 (1809+) or Windows 11. No .NET installation needed.**

### Option A — One-line PowerShell (recommended)

Open PowerShell **as Administrator** and run:

```powershell
irm https://raw.githubusercontent.com/Saintapedia/screensaver/main/install.ps1 | iex
```

### Option B — Manual

1. Go to [**Releases**](https://github.com/Saintapedia/screensaver/releases) and download `QuoteScreensaver.scr`
2. Copy it to `C:\Windows\System32\` (requires Administrator)
3. Right-click the `.scr` → **Install**
   *or* open **Settings → Personalization → Lock Screen → Screen saver**
4. Select **Saintapedia Quote Screensaver** and click **Settings...** to configure

---

## ✨ Features

| Feature | Details |
|---|---|
| **No prerequisites** | .NET 10 runtime bundled — works on any Windows 10/11 machine |
| **Smooth animation** | Frames paced by the display refresh (30 FPS by default), double-buffered, anti-aliased text that glides at sub-pixel positions |
| **Bouncing physics** | Edge bounce + inter-sprite elastic collision |
| **Smooth fades** | Configurable fade in/out; never a hard cut |
| **Dynamic font sizing** | Short quotes = big font; long quotes = smaller font. Sizes scale with the screen, so 1080p, 4K and the preview pane look the same |
| **1–3 simultaneous quotes** | Configurable |
| **Catholic Saints by default** | `catholic_saints.csv` from GitHub, with a built-in offline set as fallback |
| **Local files** | `.txt` (one per line) and `.csv` (Quote,Author,Source) |
| **Source citations** | Optional `Source` column, shown after the author (e.g. *— St. Augustine, Confessions I.1*) |
| **No repeats across sets** | A quote that appears in several sets is shown once |
| **GitHub integration** | Raw URL, folder listing via GitHub Contents API |
| **Offline cache** | Cached in `%AppData%\QuoteScreensaver\cache\`; revalidated with ETags; used automatically when the network is down |
| **Multi-monitor** | One window per screen; input on any screen dismisses all of them |
| **Per-monitor DPI** | Manifest declares `PerMonitorV2` awareness |
| **Keyboard shortcuts** | Space / Arrows / P / R / A / H / Esc while running |
| **Settings dialog** | Tabbed GUI — no config file editing required |
| **Saintapedia branding** | Slowly drifting watermark on by default; optional in Appearance |
| **Log file** | Problems are recorded in `%AppData%\QuoteScreensaver\log.txt` |

---

## ⌨️ Keyboard Shortcuts

| Key | Action |
|---|---|
| `Space` / `→` | Next quote |
| `←` | Previous quote |
| `P` | Pause / Resume |
| `R` | Reload quotes from all sources |
| `A` | Toggle author attribution |
| `H` | Show / hide keyboard shortcut overlay |
| `Esc` / any key / mouse move >4 px | Exit screensaver |

---

## 🗂 Project Structure

```
QuoteScreensaver/
├── QuoteScreensaver.csproj      # .NET 10 WinForms, self-contained single-file
├── app.manifest                 # PerMonitorV2 DPI + Windows 10/11 compat
├── .github/workflows/ci.yml     # Tests + build on every push; release on a v* tag
├── build-and-install.ps1        # Developer build script (auto-installs .NET SDK)
├── install.ps1                  # End-user installer (downloads latest release)
├── Program.cs                   # Entry point: /s /p /c arg routing
│
├── Models/
│   ├── Quote.cs                 # Quote { Text, Author, Source, SourceName }
│   ├── QuoteSet.cs              # Named collection from one source file
│   └── AppSettings.cs          # All settings (JSON-serializable + typed defaults)
│
├── Services/
│   ├── SettingsManager.cs      # Load/validate/save %AppData%\QuoteScreensaver\settings.json
│   ├── CsvParser.cs            # RFC 4180-style CSV reader
│   ├── QuoteParser.cs          # .txt and .csv text → quotes
│   ├── LocalQuoteLoader.cs     # Reads quote files from a folder
│   ├── GitHubQuoteLoader.cs    # Download, cache (ETag), URL normalisation, offline fallback
│   ├── QuoteSetManager.cs      # Coordinate sources, de-duplicate, shuffle-bag, history nav
│   └── Log.cs                  # %AppData%\QuoteScreensaver\log.txt
│
├── Animation/
│   ├── FadeState.cs            # Hidden | FadingIn | Visible | FadingOut
│   ├── QuoteSprite.cs          # Physics, fade, shadow rendering
│   ├── TextLayout.cs           # Screen-relative font sizing + cached text measurement
│   ├── FrameClock.cs           # Frame pacing from the display refresh
│   └── AnimationEngine.cs      # Transitions, keyboard actions, watermark, help HUD
│
├── Forms/
│   ├── ScreensaverForm.cs      # Full-screen multi-monitor form (/s and /p preview)
│   └── SettingsForm.cs         # 4-tab settings dialog (/c)
│
├── quotes/                     # Quote packs (GitHub presets)
│   ├── catholic_saints.csv     # Default (~180 saint quotes)
│   ├── western_civilization.csv# Classical West + Catholic heritage
│   ├── church_fathers.csv      # Patristic era
│   ├── scripture.csv           # Bible verses
│   ├── virtues_and_wisdom.csv  # Moral philosophy + Christian virtue
│   └── faith_inspiration.csv   # Scripture + saints + Christian voices
│
├── Resources/
│   ├── sample_quotes.txt       # Sample local .txt (saint quotes)
│   └── sample_quotes.csv       # Sample local .csv (saint quotes)
│
├── docs/
│   ├── QUOTE_FORMATS.md        # File format reference
│   └── ATTRIBUTION_REVIEW.md   # What was changed in the packs, and what to verify
│
└── tests/QuoteScreensaver.Tests/  # Unit tests (run on any OS): dotnet test tests/QuoteScreensaver.Tests
```

---

## ✝ Default quotes (Catholic Saints)

Fresh installs load saint quotes automatically — no configuration required.

| Layer | What you get | When |
|---|---|---|
| **Built-in** | ~30 saint quotes compiled into the `.scr` | Only as a fallback — while no other enabled set has quotes (first run, no network) |
| **GitHub default** | Full set in `quotes/catholic_saints.csv` (~180) | When Source mode is **GitHub** or **Both** (default) and the URL field is empty |

Attributions in the packs were reviewed; quotes without a known source are labelled
*Attributed to …*. See [docs/ATTRIBUTION_REVIEW.md](docs/ATTRIBUTION_REVIEW.md) for what
changed and what still needs checking against primary sources.

**Default source URL:**

```
https://raw.githubusercontent.com/Saintapedia/screensaver/main/quotes/catholic_saints.csv
```

### How to point at that source (or switch sources)

#### In the Settings dialog (recommended)

1. Open **Screen Saver Settings** → select **Saintapedia Quote Screensaver** → **Settings…**  
   (or run `QuoteScreensaver.scr` with no arguments / `/c`)
2. Go to the **Sources** tab
3. Set **Source mode** to **GitHub** or **Both**
4. Either:
   - Leave the GitHub URL **empty** to use the Catholic Saints default, **or**
   - Open the **GitHub presets** dropdown and pick **✝ Catholic Saints (default)**, **or**
   - Paste the raw URL above into the GitHub URL box
5. Click **Test** (optional), then **OK** / save

Other presets in the same dropdown:

| Preset | Pack |
|---|---|
| ✝ Catholic Saints (default) | `quotes/catholic_saints.csv` |
| 🏛 Classical Western Civilization | `quotes/western_civilization.csv` — Greece, Rome, Scripture, Fathers, saints, liberty |
| ✝ Church Fathers | `quotes/church_fathers.csv` |
| 📖 Sacred Scripture | `quotes/scripture.csv` |
| ⚖ Virtues & Wisdom | `quotes/virtues_and_wisdom.csv` |
| ✝ Faith & Inspiration | `quotes/faith_inspiration.csv` |
| 📚 All Saintapedia packs | Entire `quotes/` folder (loads every pack) |
| Stoic / Motivational | Public third-party lists |
| Custom URL… | Any raw `.txt` / `.csv` or GitHub folder URL |

#### From a local file instead

1. Sources → **Local** or **Both**
2. Drop `.txt` / `.csv` files into the default folder, `%AppData%\QuoteScreensaver\quotes`, or point the setting at another folder (see [docs/QUOTE_FORMATS.md](docs/QUOTE_FORMATS.md))
3. Example files: `Resources/sample_quotes.csv` or a copy of `quotes/catholic_saints.csv`

#### Force-reload while the screensaver is running

Press **`R`** to re-fetch all sources (local + GitHub cache refresh).

---

## 🔨 Build from Source

The `build-and-install.ps1` script **automatically installs the .NET 10 SDK** if it isn't
already present, then produces a fully self-contained single `.scr` file.

```powershell
# Clone
git clone https://github.com/Saintapedia/screensaver.git
cd QuoteScreensaver

# Build only (one compressed, self-contained file, .NET bundled)
.\build-and-install.ps1

# Build + install to System32 (run PowerShell as Administrator)
.\build-and-install.ps1 -Install
```

The script uses the official Microsoft `dotnet-install.ps1` to install the SDK to
`%LOCALAPPDATA%\Microsoft\dotnet` — no Administrator rights needed just for the SDK.

### Manual build (if you already have .NET 10 SDK)

```powershell
dotnet publish -r win-x64 -c Release
# Output: bin\Release\net10.0-windows\win-x64\publish\QuoteScreensaver.exe
# Rename to .scr and copy to System32
```

### Tests

The parsers, GitHub cache, settings validation and quote selection have unit tests
that run on Windows, Linux and macOS:

```powershell
dotnet test tests/QuoteScreensaver.Tests
```

### Continuous integration and releases

`.github/workflows/ci.yml` runs the tests and builds the `.scr` on every push and pull
request. Pushing a tag such as `v1.1.0` also publishes the `.scr` as a GitHub Release,
which is what `install.ps1` downloads.

**Code signing (optional).** An unsigned `.scr` triggers a Windows SmartScreen warning.
To have CI sign it, buy a code-signing certificate and add two repository secrets:
`SIGNING_CERT_PFX_BASE64` (the `.pfx` file, base64-encoded) and `SIGNING_CERT_PASSWORD`.
Without them the build still succeeds and the file is simply unsigned.

---

## 📁 Local Quote Files

Put `.txt` or `.csv` files in `%AppData%\QuoteScreensaver\quotes` (the default), or in
any folder you point the **Sources** tab at.

### `.txt` format
```
# Lines starting with # are comments
The only way to do great work is to love what you do.
"Life is short." -- Unknown
A longer quote — Author Name
```

### `.csv` format
```csv
Quote,Author,Source
"Late have I loved You, O Beauty ever ancient, ever new.",St. Augustine,Confessions X.27
"To be or not to be","Shakespeare"
```

`Author` and `Source` are optional. Full rules: [docs/QUOTE_FORMATS.md](docs/QUOTE_FORMATS.md).

---

## 🐙 GitHub Integration

| URL Format | Example |
|---|---|
| **Raw file** | `https://raw.githubusercontent.com/user/repo/main/quotes.txt` |
| **Blob (auto-converted)** | `https://github.com/user/repo/blob/main/quotes.txt` |
| **Tree folder** | `https://github.com/user/repo/tree/main/quotes/` |
| **Repository root** | `https://github.com/user/repo` |
| **Contents API** | `https://api.github.com/repos/user/repo/contents/quotes/` |

Quotes are cached in `%AppData%\QuoteScreensaver\cache\` with a configurable refresh interval.

### Quote packs (Saintapedia) and popular public sources

| Source | URL |
|---|---|
| **Catholic Saints (default)** | `https://raw.githubusercontent.com/Saintapedia/screensaver/main/quotes/catholic_saints.csv` |
| **Classical Western Civilization** | `https://raw.githubusercontent.com/Saintapedia/screensaver/main/quotes/western_civilization.csv` |
| Church Fathers (Patristics) | `https://raw.githubusercontent.com/Saintapedia/screensaver/main/quotes/church_fathers.csv` |
| Sacred Scripture | `https://raw.githubusercontent.com/Saintapedia/screensaver/main/quotes/scripture.csv` |
| Virtues & Wisdom | `https://raw.githubusercontent.com/Saintapedia/screensaver/main/quotes/virtues_and_wisdom.csv` |
| Faith & Inspiration | `https://raw.githubusercontent.com/Saintapedia/screensaver/main/quotes/faith_inspiration.csv` |
| All packs (folder) | `https://github.com/Saintapedia/screensaver/tree/main/quotes` |
| Stoic quotes (public) | `https://raw.githubusercontent.com/shortthirdman/stoic-quotes/main/stoic-quotes.txt` |
| Motivational (public) | `https://raw.githubusercontent.com/akhiltak/inspirational-quotes/master/Quotes.csv` |

**Classical Western Civilization** spans Greek philosophy, Roman statesmanship, Scripture, Church Fathers, medieval and modern saints, and the liberty tradition (Cicero → Aquinas → founders). Pick it from **Sources → GitHub presets**, or paste the raw URL above.

See **Default quotes (Catholic Saints)** for step-by-step Settings instructions.

---

## 🛠 Troubleshooting

| Problem | Fix |
|---|---|
| Screensaver not in Settings | Ensure `.scr` is in `C:\Windows\System32\` |
| Nothing showing | Check Sources tab; built-in Catholic saint quotes are used whenever no other set has quotes |
| Something else is wrong | Look in `%AppData%\QuoteScreensaver\log.txt` |
| Settings behave oddly after hand-editing | Out-of-range values are clamped on load; an unreadable file is renamed `settings.bad.json` and defaults are used |
| GitHub not loading | Use the Test button; check firewall / proxy |
| Exits immediately | Ignore first mouse event — subsequent moves > 4 px exit |
| High CPU | Reduce Max Quotes to 1; lower `TargetFps` in `settings.json` (15–60, default 30) |

---

## 📄 License

MIT — free to use, modify, and distribute. See [LICENSE](LICENSE).
