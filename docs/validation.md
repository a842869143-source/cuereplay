# What was tested

These checks cover CueReplay 0.5.0 on Windows and in Chrome on December 31, 2026. The packaged app was tested with the built-in example. **No live Skydive task was run.** Nothing here measures game performance, account eligibility or the ability of an external assistant to find and type into the answer field.

[Run the checks](../CONTRIBUTING.md) · [CI by revision](https://github.com/a842869143-source/cuereplay/actions/workflows/check.yml) · [产品取舍](research.md)

## Try the new workflows

1. Open the built-in flight and press `Ctrl+Shift+F`. Choose English, scan and look for `missed`. Verify the warning against the image. Press Enter to jump to the frame and try restoring your picks.
2. Open Steps with `Ctrl+Shift+B`. Use `Ctrl+I` to pick frames and `Ctrl+P` to pin a reference. Save a guide. Drop it back into the board to change a note. The [English](steps-en.html) and [Chinese](steps-zh.html) guides were saved by the Windows exporter.
3. With at least two frames, press `Ctrl+G`. Change the size or sampling, review the preview and save a GIF to a new path. See the [sample export](brand/gate.gif).
4. Paste two test images in the [browser comparison](https://a842869143-source.github.io/cuereplay/?lang=en&local=1), press M and move with the arrow keys. Compare the colors, then save a PNG. Check that the marker and loupes stayed out of the image.

The [step tests](../tests/StepChecks.cs), [reader checks](../tests/GuideInputChecks.cs) and [reference tests](../tests/ReferenceChecks.cs) exercise ordering, restored notes, masks, typed text, import limits and navigation. [OCR tests](../tests/WordChecks.cs) use controlled input so CI needs no language pack. [GIF checks](../tests/GifChecks.cs) decode generated media, check delays and masks and cover interrupted writes. Windows probes use the actual installed language packs.

## Additional local stress checks

These are individual development runs on one Windows PC with generated material, separate from CI. The measurements include the test harness. They are examples, not performance targets.

- **Image fidelity.** Three fixtures including the flight, time labels and small text went through 12 PNG save and reopen cycles. We saw no RGB changes from the sampled board. A separate 12-frame set with extreme aspect ratios also survived three cycles. This checks pixels after sampling and covering. The source files, metadata and pixels behind opaque masks cannot be recovered from a guide.
- **Guide size.** For 12 noise images at 1280 × 800, a PNG guide occupied 46.97 MiB. Writing it took 808 ms, reading it took 1,440 ms and opening the editor took another 293 ms. Compact JPEG occupied 14.59 MiB and took 230 ms to write and 913 ms to read. JPEG is lossy. Both files fit the 56 MiB input limit. Most images compress differently.
- **Motion.** Across 12 exports, two decoders (Windows and FFmpeg) agreed with the expected palette output for 139 frames and 19,342,080 pixels. A separate mask check covered 252 regions in 126 frames. Sampling every other frame of a 48-frame selection at 8 fps retained both endpoints and a six-second duration in 25 frames. Timing refers to the selected GIF rate. These checks do not establish original video fidelity.
- **Recognition.** A full-frame English search for `Gate` matched 12 of 13 practice frames, grouped into five runs. A missed frame and digit errors are reasons to check the image. A targeted region found `Gate missed` in the final frame. A second, synthetic 48-frame scan at 1280 × 800 took 5.4 s and reached a peak working set of 304 MiB. Results depend on graphics, type size, language pack and machine.

## Frame selection

Can a small warning be retrieved when most of the image is in motion? The [study](../tests/Study.cs) places a synthetic event inside 48 frames. For each fixture, events lasting one, two and four samples have 46, 45 and 43 internal start positions. Each table entry counts placements out of 134 where at least one returned frame falls inside the event. Recognition and understanding are outside this test.

- **Even**, **Global** and **Default** each return one set of three frames. Even takes the first, middle and last. Global uses mean color and spacing. Default also checks small patches against both ends.
- **Box first** uses the default score inside the supplied box. The study checks that the first suggestion is identical with and without the new rule. Both versions receive the same box containing the event.
- **0.3 any** and **0.4–0.5 any** measure coverage if the user sees every suggestion, at most three sets per placement. The 0.3 column runs the previous rule in the [same code](../src/Replay/Frames.cs) with the brief-event alternative disabled. Gained and lost count placements covered only with or only without the new rule.
- **Peak** takes one adjacent triplet after jumping to the largest change in the box. It is a separate playback control, independent of ranked suggestions.

| Fixture | Even | Global | Default | Box first | 0.3 any | 0.4–0.5 any | Gained | Lost | Peak | Cases |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Large flash | 7 | 129 | 134 | 134 | 134 | 134 | 0 | 0 | 134 | 134 |
| Small banner | 7 | 67 | 134 | 134 | 134 | 134 | 0 | 0 | 134 | 134 |
| Banner + motion | 7 | 61 | 134 | 134 | 134 | 134 | 0 | 0 | 134 | 134 |
| Competing flash + motion | 7 | 13 | 13 | 134 | 134 | 134 | 0 | 0 | 134 | 134 |
| Tiny indicator | 7 | 16 | 18 | 134 | 134 | 134 | 0 | 0 | 134 | 134 |
| Same-area interference | 7 | 4 | 4 | 4 | 134 | 134 | 0 | 0 | 7 | 134 |
| Busy corner | 7 | 0 | 0 | 0 | 34 | 99 | 69 | 4 | 3 | 134 |
| Ticker + solid | 7 | 39 | 0 | 48 | 134 | 134 | 0 | 0 | 17 | 134 |
| Ticker + translucent | 7 | 7 | 0 | 0 | 118 | 128 | 16 | 6 | 6 | 134 |
| Ticker + lookalike | 7 | 43 | 40 | 48 | 48 | 71 | 23 | 0 | 26 | 134 |
| Fade and progress | 7 | 7 | 7 | 10 | 32 | 127 | 95 | 0 | 13 | 134 |
| Cut and small warning | 7 | 19 | 12 | 75 | 113 | 123 | 11 | 1 | 13 | 134 |

**Rechecked in 0.5.** Across 1,608 synthetic placements, viewing every suggestion covered 1,486 with the 0.4 selector retained in 0.5 and 1,283 with the previous rule. The new rule gained 214 placements and lost 11. In the busy corner, the first box suggestion still missed every event. Cycling through the options found 99 of 134, including 69 new hits and four regressions relative to the earlier result. A jump to peak found only three. Camera cuts and high-contrast motion can dominate small warnings. Keep the filmstrip available.

The last two fixtures were added after fixing the rules. Other fixtures informed development. Placements reuse images, the box is known in advance and browsing all suggestions gives an upper bound. These counts cannot estimate accuracy on real games or the time a person will spend finding a usable frame. No selector can recover an event between samples.

Reproduce with `.\build.ps1 -Test` followed by `.\build\Checks.exe --study`. The study uses no accounts, recordings or model calls.

## Windows checks

| Check | What ran | Limits |
| --- | --- | --- |
| Build and layout | `.\build.ps1 -Test -Render -Clips -Package` passed 588 assertions and six media checks. The package step checked local links, image sources, UI language keys, release versions and every file in the ZIP. [Layout tests](../tests/Layout.cs) cover both languages, day and dusk, narrow windows, focus, hotkeys and scaled renders. | Logical layout checks cannot cover every physical monitor or DPI transition. |
| [Intake](../tests/IntakeChecks.cs) and [playback](../tests/PlaybackChecks.cs) | Numeric file order, orientation, simulated clipboard formats, cancellation and rejected imports, interval endpoints, looping, paused seeking, triplet selection, masked activity, bounded history and restoring previous picks. | Generated files and clipboard objects. No user clipboard contents or personal recordings. |
| [Comparison](../tests/InspectorChecks.cs), [difference](../tests/DifferenceChecks.cs) and [markup](../tests/MarkChecks.cs) | Shared zoom, range controls, overlap and thresholds, masked pixels, undo and redo, pending covers, PNG output, explicit reply inclusion and refusing to overwrite. | Comparisons assume aligned images. A mark covers only the exported image. Review the actual output before sharing. |
| Text and voice | `--ocr` returned “Turn left”, “向左移动” and “Gate missed” using Windows en-US and zh-Hans-CN. Both packs read 9999 below an opaque mask without returning the covered label. Synthesizing the recognized phrases produced two nonempty WAVs in memory. | A few rendered labels, no accuracy estimate. No listening test or external service. |
| MP4 | FFmpeg generated 5 s and 20 s H.264 files. The short clip yielded 20 frames. The longer one yielded ten overview images and 48 samples for a 12 s excerpt or a whole-clip pass. Cancellation was exercised. | Times are requested positions. Windows selects nearby decoded frames. Other codecs, rotation and HDR were not tested. |
| Window capture | `--desktop --long` captured its own visible 1,000 px wide window for 14.810 s. It retained 46 samples from 2.902 to 14.708 s across a color change. The peak working set was 106 MiB including the test source. | One machine, synthetic window with no activation. No user application captured. |
| Native interaction | `--windows` registered and released all three shortcuts, exercised focus, accessibility entry, speech dispatch and non-activating captions. `--inspect-window` tested the player, nested editor, unsaved changes, selected text, mic hold and closing on a simulated lock. | The cleanup handler was invoked directly. No real lock, active Skydive session or external keyboard agent. |
| Audio sessions | `--sound` compared speech rates in memory, rendered silence and checked the test process ID. In this run the test process appeared active after 1.132 s and disappeared 1 ms after stopping. | One observation, dependent on the audio driver. The short timeout seen with 0.4 motivated a six-second observation window. Capture endpoints were enumerated without recording. Skydive was absent. |

A Windows accessibility client launched **the EXE unpacked from the release ZIP**. Using only the sample, it opened action search, chose frames, reset and cancelled a selection, paged through the pinned guide, returned to the editor, previewed a 320 px GIF, went back to its range, ran a 13-frame OCR scan, jumped to peak change, toggled loop, took and restored three frames, switched to Difference at 4×, verified the nested export controls, returned to comparison, recognized the whole practice image and transferred text back to the reply without speaking. It closed the windows. The run left no test windows open. It did not use the system clipboard or save through a native file dialog. Separate tests wrote exports to test directories.

## Browser checks

[Chrome tests](../tests/web.cjs) cover the single-file HTML and local site assets. They check 30 widths from 320 to 1440 px in both languages, light and dark themes, glyph rendering, two flight outcomes, retry, cancellation, keyboard and pointer control, sample deep links and exported pixels. Local-image cases include swap, failed replacement, delayed decoding after clearing, file limits, mismatched aspect ratios, thresholds and privacy of URLs and PNGs. Browser speech and clipboard services are simulated. Touch input was emulated, with no physical phone test.

[Guide checks](../tests/steps.cjs) exercised 30 layouts of generated one-, three- and twelve-step files and ten layouts of published samples. They checked keyboard navigation, comparison, zoom, print mode, the no-script fallback and absence of external requests. The practice checks also compare the offline downloads byte for byte with the two samples. Synthetic paste events, paired loupes, edge coordinates, exact colors on the preview, overlap statistics and private PNGs are covered.

The standalone file and the `--static` fixture passed locally. The fixture serves allowlisted files through the browser test harness. The separate `--site` test against loopback HTTP failed its final network and Content Security Policy assertions on this Windows machine. The browser reported injected requests to a security product's domain and a changed `connect-src` directive. The checks remain strict. [CI](https://github.com/a842869143-source/cuereplay/actions/workflows/check.yml) repeats the file and HTTP tests on Linux. Chinese rendering requires a local CJK font. The [Outfit license](credits.md#fonts) travels with the offline copy.

## Optional hands-on check with Skydive

1. Use only the original example on an otherwise clear desktop. Close private material on all displays. Start a Skydive session only if you have access and understand its usage terms.
2. Select **One hint**, copy and check the visible question. Paste it in Skydive. Watch for an answer in the CueReplay field. If it starts typing anywhere else, stop it.
3. Note whether it could locate the field, enter a short sentence and submit it. If needed, enter a line yourself. Stop Skydive. Check the mic badge independently of the task status.
4. Pin or replay the line and try the practice flight. Report only which steps worked and your app version. Do not include any personal screen, transcript, log or account data.
