# Working on CueReplay

Start with the built-in flight or generated fixtures. [Report a problem or suggest a change in English or Chinese](https://github.com/a842869143-source/cuereplay/issues/new/choose). Tell us what you hoped to catch, which step got in the way and whether it happens with the example. Leave out private recordings, transcripts, account details, clipboard contents, file paths and logs. Use the [private reporting guidance](SECURITY.md#reporting-a-concern) for security concerns.

欢迎用中文反馈或提交修改。优先用内置飞行示例复现，说明版本、显示缩放、操作步骤和预期结果。请勿提交个人截图、录屏、剪贴板内容、账号或日志。只改网页可以直接看[网页测试](#web-exercise)。

## Build on Windows

In a 64-bit Windows PowerShell, start at the repository root. Windows 11 x64 is the reference environment. The app targets .NET Framework 4.8 and uses the built-in x64 Framework compiler, WPF, System.Speech, Windows Runtime metadata and C# 5 syntax. No NuGet restore is needed.

```powershell
.\build.ps1 -Test -Render
.\build\Checks.exe --study
.\build\CueReplay.exe
```

- `.\build.ps1` alone builds the portable EXE. `-Test` runs the core checks with generated material. Intake and OCR checks exercise synthetic clipboard objects and controlled text results. The core suite needs no OCR pack, live capture or ChatGPT account.
- `-Render` runs the checks and writes WPF screenshots to `build\screens` and sample frames to `build\practice`. Compare both languages, themes and compact layouts. See [design](DESIGN.md) and [artwork and font credits](docs/credits.md). The desktop build embeds `docs\art\canyon.jpg`.
- `--study` compares frame selection strategies. When changing a rule, keep at least one failure case and report the old and new results separately.

### Optional checks

Run these after the build above. Choose the checks that cover your change.

| Command | What it exercises |
| --- | --- |
| `.\build\Checks.exe --inspect-window` | Off-screen WPF inspector, simulated mic hold and session interruption. No desktop capture or global shortcuts. |
| `.\build\Checks.exe --ocr` | Real Windows OCR on generated text. Install an English or Simplified Chinese OCR pack. English also checks the sample flight. Available desktop voices synthesize to memory. |
| `.\build.ps1 -Clips` | Creates 5- and 20-second MP4s in `build\fixtures`. Requires `ffmpeg.exe` with libx264 on PATH and standard Windows media components. |
| `.\build.ps1 -Probe` | Live window, audio and capture checks. Use an unlocked interactive Windows session with a playback endpoint, away from private work. |

The live probe registers and releases three shortcuts, creates test windows, synthesizes WAVs in memory, plays digital silence and captures its own moving window. It does not open an audio recording stream. Run individual parts with `.\build\Checks.exe --windows`, `--sound` or `--desktop --long`. The shorter `--desktop` checks window resizing.

### Package

With Node.js 20 or later on PATH, run the Windows packaging check used in [CI](.github/workflows/check.yml).

```powershell
.\build.ps1 -Test -Render -Package
```

The script checks JavaScript syntax, local documentation links, image sources, version strings and translated UI labels. It builds the offline page and verifies every ZIP entry against its input. `build\CueReplay-win-x64.zip` contains `CueReplay.exe`, `CueReplay-Practice.html`, `START-HERE.txt` and `LICENSE`. `build\SHA256SUMS.txt` covers the EXE, HTML and ZIP. Compiler timestamps and module identifiers can differ across machines. A release hash identifies that specific published build.

## Web exercise

The page uses HTML, CSS, JavaScript and local assets. `tools/offline.cjs` embeds the artwork and font, then hashes the inline script and stylesheet for the Content Security Policy. Rebuild the HTML after changes. Browser tests need Node.js, installed Chrome or Edge and a Simplified Chinese font such as Microsoft YaHei or Noto Sans CJK SC. In a disposable checkout, run from the repository root.

```powershell
npm install --no-save --ignore-scripts --no-audit --no-fund --package-lock=false playwright@1.62.1
node --check docs/play.js
node tools/offline.cjs
node tests/docs.cjs
node tests/web.cjs
node tests/web.cjs --site
node tests/web.cjs --static
```

Chrome is the default. Set `$env:BROWSER_CHANNEL = 'msedge'` before the test commands to use Edge. The three runs check the standalone file, a temporary loopback HTTP server and local files served to a synthetic HTTPS origin. CI runs the first two modes. Use the third as a diagnostic if security software modifies HTTP responses. Keep request and CSP checks enabled. Tests stub clipboard and speech before page load and write screenshots to `build/web`.

## What to verify before a pull request

| Change | Relevant files and checks |
| --- | --- |
| Open, paste or drop | `src/Replay/IntakeFiles.cs`, `src/UI/Intake.cs`, `tests/IntakeChecks.cs`. Keep text paste in text fields. Check cancellation, file limits and whether replacement preserves the prior board on failure. |
| Replay and selection | `src/Replay`, `src/UI/Replay.cs`, `src/UI/Playback.cs`, `tests/Study.cs`. Exercise first and last frames, loop boundaries, masks and restoring an earlier selection. |
| Compare, read or annotate | `tests/DifferenceChecks.cs`, `tests/InspectorChecks.cs`, `tests/MarkChecks.cs`. Verify masked and exported pixels, undo, clipboard scope, reply opt-in, stale OCR results and refusal to overwrite. |
| Voice or prompts | `src/Voice`, `src/Prompts.cs`, `tests/Checks.cs`. Keep the manual entry path and test a pending answer through cancellation and session cleanup. |
| Desktop UI or shortcuts | `src/UI`, `tests/Layout.cs`. Check keyboard focus, action search in either language and short windows. Include only sample screenshots. |
| Browser | `docs/index.html`, `docs/play.css`, `docs/play.js`, `tests/web.cjs`. Check desktop and narrow widths, swapping local images, failed replacements, private URLs and saved PNG pixels. |

Describe the user-visible change, what you ran and anything untested. Update the [English](docs/guide.md) and [Chinese](docs/guide.zh-CN.md) guides and [data handling](SECURITY.md) when behavior changes. Keep generated test files and release binaries out of source commits.
