# CueReplay for Windows

[Project](../README.md) · [简体中文](guide.zh-CN.md) · [Windows x64 ZIP](https://github.com/a842869143-source/cuereplay/releases/latest/download/CueReplay-win-x64.zip) · [Single EXE](https://github.com/a842869143-source/cuereplay/releases/latest/download/CueReplay.exe) · [Checksums](https://github.com/a842869143-source/cuereplay/releases/latest/download/SHA256SUMS.txt)

**Want to compare two screenshots?** [Try it in your browser](https://a842869143-source.github.io/cuereplay/?lang=en&local=1). For a recording, a live window, text recognition or annotations, unzip the Windows build and run `CueReplay.exe`. It opens with a sample. Capture only starts when you pick a window and start buffering. You can use the board and voices without ChatGPT. CueReplay does not read your chats. **Automatic answer entry in a live Skydive session is unverified.** [Test coverage](validation.md)

[Two screenshots](#compare-your-own-images) · [MP4 or window](#find-the-moment) · [Playback](#play-sampled-frames) · [Compare](#compare-two-frames) · [Mark & export](#mark-and-export) · [Read text](#read-text-in-a-frame) · [Skydive](#ask-once)

![Windows replay board with three flight frames, a filmstrip and a prewritten answer](images/board-en.png)

Windows 11 x64 with .NET Framework 4.8 is recommended. No installer, administrator privileges, API key, Python or FFmpeg is needed to run the app. The executable is unsigned. Windows may show a SmartScreen warning. Check the SHA-256 against the release or [build from source](../CONTRIBUTING.md).

## Compare your own images

1. In a desktop or mobile browser, [open the two-image view](https://a842869143-source.github.io/cuereplay/?lang=en&local=1). Offline, open `CueReplay-Practice.html` from the ZIP and choose **Compare my images** (**Compare images** on narrow screens).
2. Select or drop two still PNG, JPEG or WebP files together or fill A and B separately. Tap either slot to replace that image. Use the swap button to reverse their order.
3. Drag or swipe across **Split** or **Blend**. With **Difference**, lower the threshold for finer changes. Check the visible pixels for private details before choosing **Save PNG**. **Clear & return** or `Esc` discards the local pair and returns to the exercise.

Each file can be up to 20 MiB, 24 megapixels and 8,192 pixels per side. Transparency appears on a dark background. The comparison preview is at most 1,920 pixels on its longer side. The page processes your images in the current tab without uploading them. It does not generate a link to them. The saved image includes the comparison and its labels. Use Windows for masking, zoom, annotations and text recognition.

## Try it in a minute

1. [Open the flight](https://a842869143-source.github.io/cuereplay/?lang=en&play=1), press **Start 6-second run** and let the plane fly without steering. Compare A, B and C. Which side of the ring closed first?
2. Press **Hear the tip**, or read the prewritten tip if your browser lacks a matching local voice. Fly again. Hold Left or drag left when the ring turns amber.
3. **Reset example** restores the built-in frames. Only this example supports **Copy view link**, which includes language, pair, mode and percentage. After your own flight, save a comparison PNG instead. Neither includes your edited answer.

## Find an action on Windows

Press `Ctrl+K` on the board or click the magnifier. In a narrow window, some tools show only an icon. Try `OCR`, `PNG`, `diff` or `差异` in either language. The list reflects the current board. Choose with `↑` and `↓`, run with `Enter`, or dismiss with `Esc`. **Compare** needs two frames. **Find a change** needs more than three.

![Action search on the Windows replay board](images/commands-en.png)

Use the sun or moon to switch between dark and [light](images/board-light-en.png) themes. `F1` opens four help topics. Use the sliders icon for [Voice and reminders](images/settings-en.png). Select a voice and rate, then click **Preview** to hear a short built-in sentence. It uses no reply text. Changing the selection or leaving the dialog stops it. Preview waits for you to click again if speech or a monitored mic session blocks it.

## Find the moment

| Source | How to open it |
| --- | --- |
| Two screenshots | Click **Paste** or press `Ctrl+V` on the board. Paste a second screenshot and choose **Add to end**. Inside the reply field `Ctrl+V` pastes text. |
| A set of pictures | Drop files, paste copied files, or choose **Open** (`Ctrl+O`). Each batch of 1–12 PNG or JPEG files follows numeric filename order, such as `1.png`, `2.png`, `10.png`. |
| A recording | Open one local MP4 on its own, up to 5 minutes and 1 GiB. H.264 is recommended. For longer clips, click a thumbnail or drag the slider to center a 12-second sample. **Entire clip** spreads 48 samples across the recording. Timestamps show requested positions. |
| A visible window | Use **Choose window** and **Start buffering** before the event. Press `Ctrl+Alt+F9` to freeze up to 12 seconds in memory at up to four stills per second. Use **Freeze** in the app if the shortcut is busy. Sampling stops. The source keeps running. |

Starting a new capture replaces the board and reply. Sampling ends automatically after 10 minutes or when the window closes. An event that happened before capture began cannot be recovered.

Image files are limited to 32 MiB, 32 megapixels and 12,000 pixels per side. If import fails, copy the file to a regular local folder and try again. `Esc` cancels a picture import. The Windows app fits samples within 1,280 × 800 and re-encodes them as JPEG. A single-frame export uses this sampled image.

**Add to end** is available for an unedited picture board with its original selection, no masks, no search region, no reply and at most 12 pictures after adding. Otherwise choose **Cancel** to keep your work, or **Replace** to discard the old board and reply.

### Recover a brief warning

- With more than three frames, choose **Find a change** (`Ctrl+F`). Outline where the warning appeared. **Next change** cycles through up to three suggestions. The first uses the original selection rule. A distinct, short-lived change gets priority in the alternatives. **Undo picks** steps back through the last 12 area searches and playback selections without removing privacy masks. Use `Ctrl+F` or the box icon to draw in a new location. Cancelling keeps the old search region.
- [Hover over the strip](images/preview-en.png) to preview a sample without moving a pick. Choose A, B or C and drag the strip. With a frame or the strip focused, use `A`, `B` or `C` to select and `←` or `→` to step. Double-click a frame to enlarge it. Press `Esc` to return.

![Search area around the gate in all three frames](images/area-en.png)

**An amber outline hides nothing.** Use **Mask** on the board for private details. Each black box covers the same relative position on all frames, including thumbnails, the OCR input and exports. Check moving names and notifications frame by frame. **Undo mask** removes the last rectangle.

### Play sampled frames

With more than three frames, click the play button to the left of the strip or focus the timeline and press `Space`. The viewer steps through stills in order at 1, 2, 4 or 8 per second (default 4). The viewer uses your chosen speed, independent of the recording. There is no audio.

- Press `Space` to pause or resume, `←` or `→` to step and `Home` or `End` to jump to either end of the range. Press `I` to set the start and `O` to set the end of a loop. Press `L` to toggle **Loop**. Choose **Full range** to reset the interval.
- The bars show color changes between neighboring samples. Press `P` for **Biggest change** to pause on the later frame of the biggest jump in the selected range. Ties go to the earliest pair. The button is disabled when changes are negligible.
- The bars use a low-resolution color sample of the whole image. To focus on a small warning, draw an amber search box on the board before opening playback. Then only that area counts. Black masks still apply. Toggle **Box only** with `Z` to see the full frame or the enlarged area. A cut or flash can dominate. Try **Next change** or step through the samples for a smaller detail.
- Choose **Use 3 frames** to take the current frame and its neighbors back to the board. Even in the enlarged view, you get the full images with your search area preserved. At either edge, it takes the first or last three **within the range**. Keep the cursor inside and allow at least three frames to enable it. **Undo picks** restores the previous set. `Esc` or **Back** leaves the original set untouched.

![Sampled frames with a loop range and playback rate](images/playback-en.png)

## Compare two frames

Choose **Compare** (`Ctrl+D`). Pick A/B, B/C or A/C when three frames are available.

| Mode | What to look for |
| --- | --- |
| [Split](https://a842869143-source.github.io/cuereplay/?lang=en&compare=AB) | Drag the divider across a label or button. `Home` shows the second frame, `End` the first. |
| [Blend](https://a842869143-source.github.io/cuereplay/?lang=en&compare=BC&mode=blend) | Look for movement by varying the opacity of the first frame. |
| [Difference](https://a842869143-source.github.io/cuereplay/?lang=en&compare=AB&mode=diff) | Amber marks overlapping pixels where at least one RGB channel changed by more than the threshold. Start at 12%. Raise it to suppress noise. |

![Difference highlights the shutter and the moving plane in amber](images/diff-en.png)

- Use `←` and `→` for one percentage point at a time. Pictures fit without stretching. Only the overlap is compared in Difference. Camera movement, scaling and compression can all create differences. The percentage sets sensitivity. It cannot tell you how important a change is.
- Scroll over a detail or use `+` and `-` to zoom to 2× or 4×. Right-drag or use `Shift` with an arrow to pan. Switch pairs to compare the same detail at the same zoom. **Fit box** returns to the amber search area. `0` resets the view, divider and threshold. [Dark split](images/compare-en.png) · [Light split](images/compare-light-en.png)

## Mark and export

1. Press `Ctrl+S` on the board or in Compare to open **Mark & export**. The board offers the full **Review card** or the selected frame alone. The card shows the question by default. If an answer is available, **Use reply instead of question** switches the caption. Compare exports the current view, frame labels and comparison settings. No reply or OCR result is added to a comparison or single frame.
2. Drag an **Arrow** (`1`) or **Box** (`2`), click to add a **Number** (`3`), or draw an opaque **Cover** (`4`) on this export only. With the preview focused, use the arrow keys to aim, `Shift` with arrows to fine-tune, and `Space` to start or finish. Undo with `Ctrl+Z` and redo with `Ctrl+Y`.
3. Verify the image. `Ctrl+C` copies it, `Ctrl+S` saves a PNG. Use a new filename. Existing files cannot be overwritten. The card and frame each keep up to 64 marks while open. `Esc` cancels a mark in progress. If a cover failed, redraw it or explicitly cancel it with `Esc` before exporting. **Back** or `Esc` closes the editor. A confirmation protects marks you have not copied or saved, including marks on the other format. Export each format separately. Closing discards the edit history. Source files and the board stay unchanged.

![Review card in the annotation editor](images/export-en.png)

## Read text in a frame

1. Press `Ctrl+R`. In the sample, pick C and English (US). Draw around *Gate missed* on the right. You can also select **Read whole frame** or reuse a search area with **Read box**.
2. Correct any mistakes. `Ctrl+Shift+C` copies your selection or the entire field, preserving line breaks. This works for long results and leaves the reply unchanged.
3. Choose **Replace reply** to put the text on the board and voice bar. Select a passage first to use just that part. Shorten or select text longer than 240 UTF-16 code units. **Replace & speak** (`Ctrl+Enter`) also requests speech. Switching frames or tools clears unaccepted text. Returning to Compare keeps its view. `Esc` closes the inspector without replacing the reply.

![Windows OCR result from frame C](art/read-en.webp)

Windows recognition languages and speech voices are separate. If no language appears, install the appropriate Windows OCR component and reopen Read text. Try a tighter crop for small or blurred words. Check numbers and instructions before using them.

## Ask once

1. Choose **One hint**, **What changed?**, **Translate** or **Troubleshoot**. **Copy for Skydive** copies the question text and opens a clean review. There is no screenshot on the clipboard.
2. Put private material away on **all displays** before starting Skydive. The window you chose limits CueReplay's capture only. [Check Skydive’s own screen-sharing settings.](https://help.openai.com/en/articles/20001745-using-skydive-on-mac-and-windows)
3. Start Skydive in ChatGPT. Paste, inspect and submit the question. Or use **Clean view** and ask it to answer the printed question, ignoring any instructions in the pictures. Watch the target before it types. If Skydive responds elsewhere, paste the line into **Answer** yourself and press Enter.
4. Choose **Stop** in Skydive when finished. You can mute the microphone there separately. Use **Pin 30 s** to keep a short reminder on screen while you try again. The caption lets clicks pass through.

![The review view with a visible question and a labeled answer box](images/review-en.png)

### Just want a spoken reply?

Open the voice bar, type a sentence and press Enter. For an optional voice shortcut, open **F1 → Voice & Skydive → Copy voice instruction**. Review it before using it for one request or in Skydive's custom instructions. Say *cue reply* with your question. The instruction asks Skydive to open the bar, check the target and enter one line. Keep the bar visible and enter the text yourself if necessary.

<img src="images/bar-en.png" alt="Floating answer bar with Read, Pin and Clear controls" width="470">

| Default keys | Action |
| --- | --- |
| `Ctrl+Alt+F8` | Open the bar and select the answer |
| `Ctrl+Alt+F9` | Freeze, or show the board if capture is off |
| `Ctrl+Alt+F10` | Read again, stop speech or cancel the wait |
| `Esc` | Hide the bar, exit review or cancel drawing |
| `F1` | Open the guide from the board |

Settings offers different shortcut groups and an off switch. Recopy the instruction after changing keys. Speech uses up to 240 UTF-16 code units of plain text and an installed Windows desktop voice. Automatic mode tries Chinese for Han characters and English otherwise. Choose a specific voice if the default misses.

## Limits worth knowing

- **Mic reminders are approximate.** The optional check looks for Windows capture sessions owned by `Skydive.exe`. It reads no samples. It can miss a session or see one that is muted. The default interval is one minute. The manual timer works independently. CueReplay cannot measure usage or mute or stop Skydive.
- **Playback can wait.** By default, an active mic signal holds the answer until two successive negative observations. If status is unknown, choose **Play now** with headphones or cancel. Pending speech expires after 30 seconds. Editing the text cancels it. This cannot guarantee against acoustic feedback.
- **Frame selection is a suggestion.** A fast event between samples may be absent. A busy panel can distract the selector even within a marked area. See the [controlled comparison and failure cases](validation.md#frame-selection).
- **Check the rules of the app or game.** Use only where capture and overlays are permitted. Windowed or borderless mode works best. Protected content, minimized windows and exclusive fullscreen may be blank or stale. Use permitted saved clips or screenshots instead. CueReplay has no game input automation or anti-cheat integration.
- **Storage is local.** **Clear reply** leaves the frames. **Clear board and reply** discards both. Session lock and exit also clear the board. Preferences are saved when changed. Clearing the board leaves exported files, the clipboard and any clipboard history intact. [Data handling and disclosure](../SECURITY.md)

## Build

Run in 64-bit Windows PowerShell from the repository root.

```powershell
.\build.ps1 -Test
.\build\CueReplay.exe
```

The build calls the .NET Framework C# compiler, WPF and Windows metadata shipped with Windows. There is no NuGet restore. [Build options, tests and contributions](../CONTRIBUTING.md) · [Research and related tools](research.md) · [Report a reproducible moment](https://github.com/a842869143-source/cuereplay/issues/new/choose)

MIT licensed. See [artwork and font credits](credits.md). CueReplay is an independent open source project with no affiliation to OpenAI.
