# Working on CueReplay

Start with the original practice flight or generated fixtures. There is no need to share real recordings, transcripts, account details or application logs. [Feedback in English or Chinese](https://github.com/a842869143-source/cuereplay/issues/new/choose) is welcome. Please say what you wanted to find and which step got in the way.

## Windows UI

See the [design reference](DESIGN.md) for the two palettes, typography, shot selection and keyboard focus. `-Render` writes the real English and Chinese control trees to `build\screens`. Use the sample frames for screenshots. Keep private content out of previews, exports and pull requests.

## Build on Windows

Use a 64-bit Windows PowerShell in the repository root. The app is a .NET Framework 4.8 WPF executable. It targets x64 and uses the built-in Framework compiler, WPF, System.Speech, Windows Runtime metadata and C# 5 syntax. No package restore is needed. Windows 11 x64 is the reference development environment.

```powershell
.\build.ps1
.\build.ps1 -Test -Render
.\build\Checks.exe --study
```

- `-Test` runs deterministic checks on generated material. `-Render` also renders the WPF layouts to `build\screens` and practice frames to `build\practice`. The desktop build embeds the static background from `docs\art\canyon.jpg`. See [artwork and typography](docs/credits.md) for sources.
- `.\build\Checks.exe --ocr` exercises real Windows recognition on generated text and, with English installed, on the practice flight. Install an English or Simplified Chinese OCR pack for the probe. Installed SAPI voices are used to synthesize to memory. Standard CI uses controlled recognition results for cancellation and selection checks, so it needs no language packs for OCR.
- `.\build\Checks.exe --inspect-window` exercises an off-screen WPF dialog and a simulated mic hold and session interruption. It uses no desktop capture or global shortcuts.
- `-Package` runs the checks, validates JS, creates a self-contained exercise, verifies every ZIP entry and writes `build\SHA256SUMS.txt`. It requires Node.js 20 or later. The EXE alone needs neither Node.js nor the HTML file.
- `-Clips` creates two test MP4s in `build\fixtures` using FFmpeg with libx264 and exercises the Windows decoder. Use standard Windows media components.
- `-Probe` runs opt-in live tests in the current Windows session. It briefly registers and releases three shortcuts, creates test windows, synthesizes WAVs to memory, plays digital silence and captures a moving test window owned by the check process. It needs an interactive unlocked desktop and a playback endpoint. It does not open a recording stream. Avoid running it during sensitive work.
- `.\build\Checks.exe --desktop` runs the shorter window-resize check. `--desktop --long` runs the ring-buffer check. `--sound` and `--windows` run the audio and UI probes separately.

Local builds may differ byte for byte due to compiler timestamps and module identifiers. A release hash identifies that specific published build.

## Web exercise

The runtime uses only local HTML, CSS, JavaScript and procedural artwork. `node tools/offline.cjs` embeds the assets and hashes the script and stylesheet for the offline Content Security Policy. Browser tests require Playwright and an installed Chrome or Edge. In a disposable checkout, run the following commands.

```powershell
npm install --no-save --ignore-scripts --no-audit --no-fund --package-lock=false playwright@1.62.1
node tools/offline.cjs
node tests/web.cjs
node tests/web.cjs --site
node tests/web.cjs --static
```

Set `$env:BROWSER_CHANNEL = 'msedge'` to use Edge. Browser tests require an installed Simplified Chinese font, such as Microsoft YaHei or Noto Sans CJK SC. The second run uses a temporary loopback server with an allowlist of site assets. The third run uses the same files from disk at a synthetic HTTPS origin, useful for isolating browser middleware. It retains the request and CSP checks. Tests replace the clipboard and speech interfaces before loading the exercise.

## Source map

| Location | Responsibility |
| --- | --- |
| `src/Replay` | Single-window capture, MP4 sampling, frame selection, region comparison, local OCR, opaque masking, exercise art |
| `src/Voice` | Local speech, session-owner checks and reminder timing |
| `src/UI` | WPF views, hotkey handling, field synchronization, caption, comparison surface, text inspector and preview |
| `src/Prompts.cs` | Fixed bilingual questions and optional voice instructions |
| `tests` | Controlled images, transcript-free checks, native probes and browser flows |
| `docs` | Public practice page, screenshots, evidence and design notes |

When changing the selection rule, keep a negative example and show the old and new results. For a UI change, verify English and Chinese and the small layout. For privacy-related changes, check [data handling](SECURITY.md) and the export tests. Keep release assets limited to the files named by the packaging script.
