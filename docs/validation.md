# What was tested

CueReplay 0.3.0 was tested locally on December 29, 2026. Earlier desktop probes are marked separately. The app uses an ordinary Windows text field as a handoff. **No live Skydive task was run for this release.** The results below cover the local components, not successful interaction with a particular account, game, or Skydive version.

## Frame selection

A question behind the design was whether a user can retrieve a brief warning when a much larger part of the picture is moving. The [experiment](../tests/Study.cs) places one colored event into a 48-frame synthetic sequence. It sweeps all internal positions for events lasting one, two and four samples. There are 46 + 45 + 43 = 134 placements per row. A hit means that at least one displayed frame contains a marked event time. It says nothing about whether a human or a model understood it.

| Synthetic fixture | Fixed start, middle, end | First global algorithm | Current default | Marked area, first pick | Marked area, any of up to 3 picks |
| --- | ---: | ---: | ---: | ---: | ---: |
| Large flash | 7 | 129 | 134 | 134 | 134 |
| Small banner | 7 | 67 | 134 | 134 | 134 |
| Banner with motion elsewhere | 7 | 61 | 134 | 134 | 134 |
| Competing flash plus motion | 7 | 13 | 13 | 134 | 134 |
| Tiny indicator | 7 | 16 | 18 | 134 | 134 |
| Second alert in the same place | 7 | 4 | 4 | 4 | 134 |
| Busy corner with six states | 7 | 0 | 0 | 0 | 34 |

These are local Windows results. The first six fixtures informed development. The busy corner was added after the selection rules were fixed. Each marked box is supplied in advance and contains the event. The last column gives the user more than one opportunity. It is an upper bound for browsing the suggestions. The rows reuse images and placements. They are neither independent user trials nor measured accuracy on games.

- The original selector combined mean RGB differences with frame spacing. A brief, small banner could lose to an unrelated flash.
- The current selector keeps the last frame and scores earlier pairs. It also checks a 2×2 patch on a 24×14 color grid against both ends and reduces the spacing preference on near-static scenes.
- **Find a change** applies the same ranking to a user-selected region of the masked preview. **Next change** can show up to two other states with high minimum color distance to already seen states. It intentionally skips near duplicates.
- In the busy corner, checking every suggestion still missed **100 of 134** placements. Use the filmstrip. No algorithm can recover events that happened between captured frames.

Reproduce after `.\build.ps1 -Test` with `.\build\Checks.exe --study`. No recordings, accounts, external model calls or GPU benchmark are involved.

## Windows checks

| Check | Evidence | Boundary |
| --- | --- | --- |
| Core logic and WPF | `.\build.ps1 -Test -Render` passed 152 assertions. The checks include ordered frame choices, timers, stale and unknown mic state, speech cancellation, localized prompts, region search, undo, masks and PNG pixel comparisons. | Layout checks cover 1140×666, 844×504 and 836×496 logical units, including a 150% render. Real mixed-DPI desktops may differ. |
| Comparison | [Inspector checks](../tests/InspectorChecks.cs) exercise all three pairs with both effects, masked pixels in each half, 1% adjustments, the accessibility range provider, zoom anchoring, panning limits, an out-of-bounds drag, retained focus area and the export preview. | Synthetic input. Matching positions have meaning only for aligned frames. 1080×712 and 758×466 inspector renders include both languages. |
| Text recognition | `.\build\Checks.exe --ocr` read "Turn left", "向左移动" and the practice label "Gate missed" through local Windows en-US and zh-Hans-CN packs. Both languages produced empty text over an opaque mask and preserved an unmasked 9999 below it. The recognized English and Chinese phrases produced nonempty WAVs in memory. | A few generated cases, no accuracy estimate. The English engine initially missed the digits in an enlarged image. A retry at native size recovered them. The system voices needed a normal Windows session outside the development sandbox. Nothing was played through speakers. |
| Read text workflow | Controlled delayed tasks check frame changes, stale responses, edits, missing OCR, long results and closure. `.\build\Checks.exe --inspect-window` exercised an off-screen modal, selected passage, both replace actions, simulated mic hold and lock cleanup. | No actual lock or live Skydive mic activity. The real sample OCR read is separate from the delay and modal tests. |
| MP4 | `-Clips` passed six checks using 5 s and 20 s H.264 clips generated with FFmpeg. The shorter file yielded 20 frames. The longer one yielded a ten-frame overview and 48 samples for either a 12 s excerpt or a whole-clip pass. | Clip labels show requested sample times. Windows chooses nearby decoded frames. Other codecs, rotation, protected files and HDR have no coverage here. |
| Graphics capture (0.2 baseline) | A separate probe captured its own changing Windows Forms window. A short run saw a 320 to 360 pixel width change. Two 14.8 s runs on a 960 to 1000 pixel wide window retained 45 samples (3.029–14.522 s) and 44 samples (3.016–14.703 s). Peak process working set was about 106 MiB including the source window. | A fully off-screen source initially produced black pixels. The probe was rerun on a visible window without activation. There was no capture of a user's applications. No general performance guarantee follows. |
| Local speech and session ownership (0.2 baseline) | The Windows development probe produced nonempty English and Chinese WAVs in memory. A silent test on a playback endpoint identified its own process and rejected an empty set of owners. Capture endpoints were enumerated without reading samples. | The ownership test used a render stream. Positive detection of actual Skydive microphone use and audible quality on speakers remain untested. |
| Windows interaction (0.2 baseline) | A development probe resized the native window, switched themes, checked keyboard focus on and off a selected frame in both palettes, stepped a frame using the right arrow, registered and released the three default shortcuts, checked the no-activate layered caption flags, wrote through a WPF accessibility peer, raised Enter, and invoked the same cleanup method used on lock. | This tests our own UI path. It does not verify an external agent's ability to select the right field. |

The [layout tests](../tests/Layout.cs) also check hover without changing picks, masks on preview pixels, clearing the cached preview, theme switching, footer buttons at 392 logical units of dialog height and export sizing for one or two frames. During the 0.2 checks the native app was opened locally at 150% scaling using only the shipped exercise. The search, cancel, mask and question controls were exercised through Windows accessibility. This work used the sample reply, never a private recording. CI runs the portable build, core checks and generated-image comparison. Desktop probes are opt-in because they require an interactive desktop and audio services.

A separate smoke test unpacked the 0.3 ZIP and launched its shipping EXE on Windows. Using only the built-in example, a Windows accessibility client found the comparison slider at 50%, invoked Blend and 4×, opened and cancelled the save preview, read the whole practice image, and transferred text back to the answer field without playback. It closed the test windows. No other application was used as capture input.

## Browser checks

Manual review of the first CI screenshots caught missing Chinese glyphs on the Linux runner even though the text assertions passed. The browser job now installs a CJK font on that runner and verifies four distinct rendered glyphs before running the exercise. The site bundles the Latin subset of Outfit. Chinese text uses installed system fonts. The [font license](credits.md#fonts) also travels inside the one-file build.

[Browser tests](../tests/web.cjs) exercise the one-file HTML and the static site using generated canyon art. They cover a failed flight, keyboard and pointer success, retry and cancel, language switching, automatic and manual day/night themes, zoom, viewport widths down to 320 px, button clipping and question copying. Speech and the clipboard are simulated. The test verifies that a remote-only Chinese voice is rejected. It does not measure browser voice quality. See [CI runs](https://github.com/a842869143-source/cuereplay/actions/workflows/check.yml) for the result on each revision.

In 0.3 the [web checks](../tests/web.cjs) also cover the split, blend, arrow keys, pointer drag, allowlisted example links, clipboard fallback and generated PNGs. Two exports with different edited replies had identical bytes. The browser tests exercise real rendering and simulated clipboard and speech services. A separate Chrome run emulated a touch viewport and moved the divider in both directions. No physical phone was tested.

The local single-file build and `--static` passed. The development machine's HTTP listener completed the interaction checks, then failed the strict request and CSP assertions because endpoint software injected a script and rewrote policy directives. The test remains strict. The CI job separately runs `--site` against an HTTP listener on Linux. The static fixture uses the same allowlisted assets through browser request fulfillment without an HTTP listener.

## Optional hands-on check with Skydive

1. Use only the original example on an otherwise clear desktop. Close private material on all displays. Start a Skydive session only if you have access and understand its usage terms.
2. Select **One hint**, copy and check the visible question. Paste it in Skydive. Watch for an answer in the CueReplay field. If it starts typing anywhere else, stop it.
3. Note whether it could locate the field, enter a short sentence and submit it. If needed, enter a line yourself. Stop Skydive. Check the mic badge independently of the task status.
4. Pin or replay the line and try the practice flight. Report only which steps worked and your app version. Do not include any personal screen, transcript, log or account data.
