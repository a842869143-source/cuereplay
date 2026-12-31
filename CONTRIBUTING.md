# Working on CueReplay

Start with the built-in flight or generated fixtures. [Report a problem or suggest a change in English or Chinese](https://github.com/a842869143-source/cuereplay/issues/new/choose). Tell us what you hoped to catch, which step got in the way and whether it happens with the example. Use the [English](docs/steps-en.html) or [Chinese](docs/steps-zh.html) sample to discuss a guide. Leave out private recordings, exports, recognized text, account details, clipboard contents, file paths and logs. Use the [private reporting guidance](SECURITY.md#reporting-a-concern) for security concerns.

欢迎用中文反馈或提交修改。优先用内置飞行示例复现，说明版本、显示缩放、操作步骤和预期结果。步骤单可用[内置示例](docs/steps-zh.html)说明。请勿提交个人截图、录屏、导出文件、识别文字、剪贴板内容、账号或日志。只改网页可以直接看[网页测试](#web-exercise)。

**按改动选测试。** Windows 版先运行下方构建命令。基础测试使用合成素材，无需安装 OCR 语言。改识别流程时，用 `--inspect-window` 验证窗口关闭和锁屏清理，再按需用 `--ocr` 实测。改步骤单时，先用 `-Test -Render` 构建，再按[步骤单测试](#step-guide-tests)检查导出和重新导入。只测仓库中的两份示例可用 `node tests/steps.cjs --examples`。改动图时，逐帧核对遮挡、首尾画面和时长。提交时请写明已运行的测试和未验证的部分。

## Build on Windows

In a 64-bit Windows PowerShell, start at the repository root. Windows 11 x64 is the reference environment. The app targets .NET Framework 4.8 and uses the built-in x64 Framework compiler, WPF, System.Speech, Windows Runtime metadata and C# 5 syntax. No NuGet restore is needed.

```powershell
.\build.ps1 -Test -Render
.\build\Checks.exe --study
.\build\CueReplay.exe
```

- `.\build.ps1` alone builds the portable EXE. `-Test` runs the core checks with generated material. The checks use synthetic clipboard objects and controlled OCR results. They also decode sample GIFs and verify the guide’s frame order, mask handling and offline HTML. The core suite needs no OCR pack, live capture or ChatGPT account.
- `-Render` runs the checks and writes WPF screenshots to `build\screens` and sample frames to `build\practice`. Compare both languages, themes and compact layouts. Inspect the generated `build\screens\guide-en.html` and `guide-zh.html` in a browser. Check navigation, enlarged images and print preview. Use the supplied sample frames when updating the published examples. See [design](DESIGN.md) and [artwork and font credits](docs/credits.md). The desktop build embeds `docs\art\canyon.jpg`.
- `--study` compares frame selection strategies. When changing a rule, keep at least one failure case and report the old and new results separately.

### Optional checks

Run these after the build above. Choose the checks that cover your change.

| Command | What it exercises |
| --- | --- |
| `.\build\Checks.exe --inspect-window` | Off-screen WPF inspector, text search and step editor. Checks include pending work during session interruption and a simulated mic hold. No desktop capture or global shortcuts. |
| `.\build\Checks.exe --ocr` | Real Windows OCR on generated text. Install an English or Simplified Chinese OCR pack. English also checks a search across the sample flight and a masked region. Available desktop voices synthesize to memory. |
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

The practice page uses HTML, CSS, JavaScript and local assets. `tools/offline.cjs` embeds the artwork and font, then hashes the inline script and stylesheet for the Content Security Policy. Rebuild the HTML after changes. Browser tests need Node.js, installed Chrome or Edge and a Simplified Chinese font such as Microsoft YaHei or Noto Sans CJK SC. In a disposable checkout, run from the repository root.

```powershell
npm install --no-save --ignore-scripts --no-audit --no-fund --package-lock=false playwright@1.62.1
node --check docs/play.js
node tools/offline.cjs
node tests/docs.cjs
node tests/web.cjs
node tests/web.cjs --site
node tests/web.cjs --static
```

Chrome is the default. Set `$env:BROWSER_CHANNEL = 'msedge'` before the test commands to use Edge. The three runs check the standalone file, a temporary loopback HTTP server and local files served to a synthetic HTTPS origin. CI runs the first two modes. Use the third as a diagnostic if security software modifies HTTP responses. Keep request and CSP checks enabled. Tests stub clipboard and speech before page load and write screenshots to `build/web`. The step guide has a separate template in `src/Replay/Steps.html`.

### Step guide tests

Use the same Playwright and browser setup as the web exercise. On Windows, regenerate the fixtures before testing the exported HTML.

```powershell
.\build.ps1 -Test -Render
node tests/steps.cjs
```

The test opens one-, three- and twelve-step files in both languages. It checks small screens, keyboard navigation, comparison, zoom, print layout, masked pixels and external requests. The sample also needs to be readable with JavaScript disabled.

To check only [steps-en.html](docs/steps-en.html) and [steps-zh.html](docs/steps-zh.html), run `node tests/steps.cjs --examples`. Linux CI uses this command without a WPF build.

Also reopen a generated guide through **Open** in CueReplay. Check step order, labels, title and notes. Original masks must remain part of the picture. Add a new mask, reorder two steps, save under a new name and reopen it. Canceling a replacement or importing an invalid guide should leave the board intact.

## What to verify before a pull request

| Change | Relevant files and checks |
| --- | --- |
| Open, paste or drop | `src/Replay/IntakeFiles.cs`, `src/UI/Intake.cs`, `tests/IntakeChecks.cs`. Keep text paste in text fields. Check cancellation, file limits and whether replacement preserves the prior board on failure. |
| Replay and selection | `src/Replay`, `src/UI/Replay.cs`, `src/UI/Playback.cs`, `tests/Study.cs`. Exercise first and last frames, loop boundaries, masks and restoring an earlier selection. |
| Compare, read or annotate | `tests/DifferenceChecks.cs`, `tests/InspectorChecks.cs`, `tests/MarkChecks.cs`. Verify masked and exported pixels, undo, clipboard scope, reply opt-in, stale OCR results and refusal to overwrite. |
| Search all frames | `src/Replay/WordIndex.cs`, `src/UI/WordSearch.cs`, `tests/WordChecks.cs`. Test duplicate groups, gaps, filtering, cancellation, a late result after lock and jumping to the exact source sample. |
| Steps and sharing | `src/Replay/StepBook.cs`, `StepDocument.cs`, `StepStrip.cs`, `Steps.html`, `src/UI/StepWindow.cs`, `tests/StepChecks.cs`. Check pick order, remove and restore, pin and return, masks added after bookmarking and notes containing HTML characters. Exports must exclude unrelated frames and the reply. |
| Reopen a guide | `src/Replay/GuideInput.cs`, `src/Replay/IntakeFiles.cs`, `src/UI/Intake.cs`, `tests/GuideInputChecks.cs`. Accept one local export up to 56 MiB. Keep import independent of browser execution and remote resources. Verify the visible labels in guide order, the PNG round trip pixel by pixel and the compact JPEG masks. |
| Animated GIF | `src/Replay/GifClip.cs`, `src/UI/ClipExport.cs`, `tests/GifChecks.cs`. Decode the result and check both endpoints, delays, loop behavior, mixed shapes, crop and every masked frame. |
| Voice or prompts | `src/Voice`, `src/Prompts.cs`, `tests/Checks.cs`. Keep the manual entry path and test a pending answer through cancellation and session cleanup. |
| Desktop UI or shortcuts | `src/UI`, `tests/Layout.cs`. Check keyboard focus, action search in either language and short windows. Include only sample screenshots. |
| Browser | `docs/index.html`, `docs/play.css`, `docs/play.js`, `tests/web.cjs`. Check desktop and narrow widths, rapid pastes, replacing either slot, failed imports, overlap counts, lens controls and saved PNG pixels. Keep private images and filenames out of links. |

Describe the user-visible change, what you ran and anything untested. Update the [English](docs/guide.md) and [Chinese](docs/guide.zh-CN.md) guides and [data handling](SECURITY.md) when behavior changes. Keep generated test files and release binaries out of source commits.
