# CueReplay for Windows

[Project](../README.md) · [简体中文](guide.zh-CN.md) · [Windows x64 ZIP](https://github.com/a842869143-source/cuereplay/releases/latest/download/CueReplay-win-x64.zip) · [Single EXE](https://github.com/a842869143-source/cuereplay/releases/latest/download/CueReplay.exe) · [Checksums](https://github.com/a842869143-source/cuereplay/releases/latest/download/SHA256SUMS.txt)

**Two screenshots?** [Compare them in the browser](https://a842869143-source.github.io/cuereplay/?lang=en&local=1). For a recording or a live window, unzip the Windows build and run `CueReplay.exe`. It opens a practice flight. Use the built-in frames to try the board before opening your own material.

| What do you have? | Start here |
| --- | --- |
| Two versions of an image | [Paste and inspect pixels](#compare-your-own-images) in the browser or [compare two frames](#compare-two-frames) on Windows. |
| An MP4 or a live window | [Load a clip or start capture](#find-the-moment), then [replay a short range](#play-sampled-frames). |
| A warning that disappeared | [Find it by the words you remember](#find-text-across-frames) or [by where it appeared](#recover-a-brief-warning). |
| A guide saved earlier | [Reopen the exported HTML file](#reopen-a-saved-guide) to edit instructions or add masks. |
| A fix to explain | [Collect steps in order](#make-a-step-guide), [save a short GIF](#export-an-animated-gif) or [annotate a PNG](#mark-and-export). |
| A line to hear aloud | [Read one frame](#read-text-in-a-frame), [type a reply](#just-want-a-spoken-reply) or [ask Skydive](#ask-once). |

**Try it on Windows.** On the practice board press `Ctrl+Shift+B`. Select step 2 and write “Move left when the ring turns amber.” Click **Save HTML…**, then open the saved file in a browser. [Open the example in a browser](https://a842869143-source.github.io/cuereplay/steps-en.html).

![Windows replay board with three flight frames, a filmstrip and a prewritten answer](images/board-en.png)

Windows 11 x64 with .NET Framework 4.8 is recommended. No installer, administrator privileges, API key, Python or FFmpeg is needed to run the app. The executable is unsigned. Windows may show a SmartScreen warning. Check the SHA-256 against the release or [build from source](../CONTRIBUTING.md).

Capture starts only when you choose a window and start buffering. The board and reader work without ChatGPT. CueReplay does not read your chats. **Automatic answer entry in a live Skydive session is unverified.** [Test coverage](validation.md)

## Compare your own images

1. [Open the two-image view](https://a842869143-source.github.io/cuereplay/?lang=en&local=1). Offline, open `CueReplay-Practice.html` from the ZIP and choose **Compare my images**. Paste two screenshots one at a time with `Ctrl+V` (`⌘V` on Mac), drop two files together or tap the A and B slots to choose them.
2. Drag across **Split** or **Blend**. Choose **Difference** to measure what changed. The threshold sets the minimum color change to highlight. The percentage beside the pixel count tells you how much of the overlapping area changed. Lower the threshold to see smaller changes. Borders around differently sized pictures do not count.
3. Choose **Inspect pixels** (`M`). Drag the crosshair to see the same spot in both pictures at 2×, 4× or 8×. With the crosshair focused, arrows move one pixel, `Shift` with arrows moves ten, and `Enter` recenters it. Click a color to copy its hex code. Coordinates and colors refer to the fitted previews.
4. Check for private details before **Save PNG**. The PNG includes the comparison and labels. The lens, crosshair and source filenames stay out. To replace a picture, press `A` or `B` before pasting, or tap the slot. The swap button reverses the order.
5. **Clear & return** discards the pair. `Esc` closes the lens first, then leaves the comparison on the next press.

Use still PNG, JPEG or WebP files up to 20 MiB, 24 megapixels and 8,192 pixels per side each. The preview fits within 1,920 pixels on the longer side, with transparency over a dark background. Images stay in this tab. The page never uploads them or generates a link to them. Use [Windows masks](#recover-a-brief-warning) to hide private details before sharing.

## Try it in a minute

1. [Open the flight](https://a842869143-source.github.io/cuereplay/?lang=en&play=1), press **Start 6-second run** and let the plane fly without steering. Compare A, B and C. Which side of the ring closed first?
2. Press **Hear the tip**, or read the prewritten tip if your browser lacks a matching local voice. Fly again. Hold Left or drag left when the ring turns amber.
3. **Reset example** restores the built-in frames. Only this example supports **Copy view link**, which includes language, pair, mode and percentage. After your own flight, save a comparison PNG instead. Neither includes your edited answer.

## Find an action on Windows

Press `Ctrl+K` or click the magnifier. Search `OCR`, `GIF`, `step` or `差异` in either language, choose with `↑` / `↓`, then press `Enter`. `Esc` closes the list. In a narrow window some tools show only an icon. **Compare** and **Export GIF** need two frames. **Find a change** and timeline playback need four.

![Action search on the Windows replay board](images/commands-en.png)

Use the sun or moon to switch between dark and [light](images/board-light-en.png). `F1` opens help. In [Voice and reminders](images/settings-en.png), **Preview** reads a built-in sentence at the selected rate. Changing settings or closing the dialog stops it. If speech or mic monitoring blocks a preview, retry when available.

## Find the moment

| Source | How to open it |
| --- | --- |
| Two screenshots | Click **Paste** or press `Ctrl+V` on the board. Paste a second screenshot and choose **Add to end**. Inside the reply field `Ctrl+V` pastes text. |
| A set of pictures | Drop files, paste copied files, or choose **Open** (`Ctrl+O`). Each batch of 1–12 PNG or JPEG files follows numeric filename order, such as `1.png`, `2.png`, `10.png`. |
| A CueReplay guide | Open, drop or paste one local `.html` file exported by CueReplay, up to 56 MiB. [Resume editing](#reopen-a-saved-guide). |
| A recording | Open one local MP4 on its own, up to 5 minutes and 1 GiB. H.264 is recommended. For longer clips, click a thumbnail or drag the slider to center a 12-second sample. **Entire clip** spreads 48 samples across the recording. Timestamps show requested positions. |
| A visible window | Use **Choose window** and **Start buffering** before the event. Press `Ctrl+Alt+F9` to freeze up to 12 seconds in memory at up to four stills per second. Use **Freeze** in the app if the shortcut is busy. Sampling stops. The source keeps running. |

Save your guide before starting capture. The new capture replaces the board, steps and reply. Sampling ends automatically after 10 minutes or when the window closes. An event that happened before capture began cannot be recovered.

Image files are limited to 32 MiB, 32 megapixels and 12,000 pixels per side. If import fails, copy the file to a regular local folder and try again. `Esc` cancels a picture import. The Windows app fits samples within 1,280 × 800 and re-encodes them as JPEG. A single-frame export uses this sampled image.

**Add to end** is available for an unedited picture board with its original selection, no masks, no search region, no reply and at most 12 pictures after adding. Appending preserves existing steps. **Cancel** keeps your work. **Replace** discards the old board, steps and reply.

### Recover a brief warning

- With more than three frames, choose **Find a change** (`Ctrl+F`). Outline where the warning appeared. **Next change** cycles through up to three suggestions. Look for a short flash in the alternatives. **Undo picks** restores up to 12 earlier selections from area searches, playback or jumps that replaced a frame. Privacy masks stay in place. Use `Ctrl+F` or the box icon to draw in a new location. Cancelling keeps the old search region.
- [Hover over the strip](images/preview-en.png) to preview a sample without moving a pick. Choose A, B or C and drag the strip. With a frame or the strip focused, use `A`, `B` or `C` to select and `←` or `→` to step. Double-click a frame to enlarge it. Press `Esc` to return.

![Search area around the gate in all three frames](images/area-en.png)

**An amber outline hides nothing.** Use **Mask** on the board for private details. Each black box covers the same relative position on all frames, including earlier bookmarks, thumbnails, OCR input and exports. Check moving names and notifications frame by frame. **Undo mask** removes the last rectangle.

### Find text across frames

1. Press `Ctrl+Shift+F` on the board. Choose the language **in the image**. Try English and `Gate` on the practice flight. Choose **Whole frame**, **Bottom third** for subtitles or **Marked area** for an existing amber box. Search starts with the marked area selected if you drew one.
2. Click **Scan** or type a word in the filter and press `Enter`. Windows OCR reads up to 48 sampled frames on this PC, including frames outside A/B/C. Filter while it works. **Stop** keeps completed results available. Changing the language or area clears the results and requires a new scan.
3. Consecutive frames with identical text share a row. Use `F3` or `Shift+F3` to check each matching frame, including repetitions. `Ctrl+F` focuses the filter. Matching ignores case. Try a shorter part of the word if OCR missed a letter.
4. **Go to frame** brings the exact sample back to the board. Press `Ctrl+B` there to keep it as a step. To keep the words, use `Ctrl+Shift+C` before leaving search. It copies selected text or the current frame’s result. The reply stays unchanged.

Closing search clears its results. Scanning requires an installed Windows OCR language. For a missing language, corrections or speech, see [Read text in a frame](#read-text-in-a-frame).

### Play sampled frames

With four or more frames, click play beside the timeline or focus it and press `Space`. Playback is silent. Choose 1, 2, 4 or 8 stills per second (default 4), independent of the source speed.

| To do this | Use |
| --- | --- |
| Pause, resume or step | `Space` to pause or resume, `←` / `→` to step, `Home` / `End` for the range endpoints. |
| Repeat part of the sequence | `I` and `O` set the start and end. `L` toggles **Loop**. **Full range** resets the interval. |
| Find a sudden change | `P` pauses on the second frame of the biggest change in range. The earliest pair wins a tie. Negligible changes disable the button. |
| Focus on a detail | Draw an amber search box on the board first. Only that area counts toward the change bars. `Z` toggles **Box only**. Masks still apply. |

The bars use low-resolution color samples. A cut or flash can dominate. Step through manually if you miss a detail.

**Use 3 frames** returns the current frame and its neighbors, or the nearest three at an edge. Keep the cursor within a range of at least three. The board receives full frames with the search area preserved. **Undo picks** restores the previous set. `Esc` or **Back** exits without changing it.

![Sampled frames with a loop range and playback rate](images/playback-en.png)

### Export an animated GIF

1. On a board with at least two frames, press `Ctrl+G`. The first preview uses all sampled frames, including those between A, B and C. **Edit range** (`Esc`) returns to playback. Set the first and last frames with `I` and `O`, then press `G` to preview that interval.
2. If you drew an amber box, **Box only** (`Z`) crops the GIF to that area when enabled. Turn it off to include the full frame. Check the compressed preview frame by frame. Black board masks apply either way.
3. Set the longest edge to 320, 640 or 960 pixels, choose 1, 2, 4 or 8 samples per second and check **Loop**. Review the size and duration. **Use every other frame** keeps both ends and the same duration at the selected speed. It can skip a brief warning.
4. Press `Ctrl+S` in the preview to save a new GIF. It contains sampled pictures without sound. The first picture sets the canvas. Other shapes may have black borders. For a smaller file, shorten the range or choose a smaller size.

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

## Make a step guide

Show the warning, the setting to change and the result. [Sample HTML file](steps-en.html)

1. **Collect as you go.** Select a frame on the board and press `Ctrl+B`, or click the bookmark on that frame. You can change A/B/C afterward. A bookmark keeps its original sample. Click a numbered bookmark to edit that step.
2. **Choose your starting point.** Press `Ctrl+Shift+B` to open **Steps**. A new guide previews the displayed frames. Keep them or start adding notes if they tell the story you want.
3. **Pick from all samples.** Press `Ctrl+I`. The initial preview is selected in amber. Click an amber thumbnail to deselect it or use **Clear selection** to start from scratch. Teal numbers mark steps already in the guide. Click thumbnails in the order you want, check the numbers and press `Ctrl+Enter` to add them. `Esc` cancels this selection. A guide holds up to 12 distinct frames.
4. **Write one action per step.** Give the guide a title, select each row and add a short note. Use the arrows to reorder steps. The undo arrow restores a removal while the editor is open. **Show on board** returns to the selected source frame.
5. **Follow along.** Click the pin or press `Ctrl+P` for a small always-on-top reference. With that window focused, use `←` / `→` or `Page Up` / `Page Down` to change steps, `Home` / `End` for the first or last, and `↑` / `↓` or the wheel to scroll the note. `Esc` or `Ctrl+P` returns to editing. These keys control the reference window only.

| To share | Choose |
| --- | --- |
| Instructions you can paste | **Copy notes** for the title, step numbers, times or picture numbers and notes. |
| A single tall picture | **Copy as image** for the listed frames and notes in order. |
| A file someone can open offline | **Save HTML…** with a new name. Open it in a browser, step through with `←` / `→`, compare with the previous step, click an image to enlarge it or print every step. |

**Save before replacing the board, locking Windows or exiting.** Check every picture and note. The reply and OCR fields are never added automatically.

### Reopen a saved guide

1. Save your current work first. On the Windows board press `Ctrl+O` and select the original `.html` exported by **Save HTML…**. You can also drop the file or copy it in File Explorer and press `Ctrl+V` on the board. Use one local file up to 56 MiB. A page URL, copied HTML text or the offline practice page will not work.
2. The guide replaces the current board. If prompted, choose **Replace** to continue or **Cancel** to keep the current board. The editor opens with the saved title, notes and pictures in guide order. Canceling or opening an invalid file leaves the board intact.
3. Edit the notes or reorder steps. To add screenshots or masks, return to the board. [Append screenshots](#find-the-moment) before drawing any new masks, then press `Ctrl+Shift+B` to reopen **Steps**. Pick any new frames with `Ctrl+I` and save under a new name.

The board treats each saved picture as a screenshot. Visible time or picture labels stay with their frames. They do not set playback timing. Existing masks are part of the saved pixels and cannot be undone. The guide cannot restore omitted frames, original filenames, OCR data, replies or edit history. The default **Preserve detail (PNG)** option keeps the current sampled pixels during later edits. Choose **Smaller file (JPEG)** for sharing when size matters. Repeated JPEG export can soften fine text. Keep original material if you need the full source resolution.

CueReplay reads the guide data locally without launching a browser or running page scripts. Avoid double-clicking unfamiliar HTML. [How import and sharing work](../SECURITY.md#before-sharing)

## Mark and export

1. Press `Ctrl+S` on the board or in Compare. The board offers the **Review card** or selected frame. The card shows your question unless you choose **Use reply instead of question**. Compare exports the current view, labels and settings. Single frames and comparisons omit reply and OCR fields.
2. Drag an **Arrow** (`1`) or **Box** (`2`), click for a **Number** (`3`) or draw an opaque **Cover** (`4`) on this export only. Focus the preview to aim with arrows, fine-tune with `Shift` and start or finish with `Space`. Undo with `Ctrl+Z` and redo with `Ctrl+Y`.
3. Verify the preview. `Ctrl+C` copies the image. `Ctrl+S` saves a new PNG without overwriting. `Esc` cancels a mark in progress. Redraw a failed cover or explicitly cancel it with `Esc` before exporting.

The card and frame each hold up to 64 marks while open. Export each separately. **Back** or `Esc` prompts about unsaved marks in either format. Closing discards the edit history and leaves the board and source files intact.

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
- **Storage is local.** **Clear reply** leaves the frames and steps. **Clear board and reply**, session lock and exit discard the board and guide. Preferences are saved when changed. Clearing the board leaves exported files, the clipboard and any clipboard history intact. [Data handling and disclosure](../SECURITY.md)

## Build

Run in 64-bit Windows PowerShell from the repository root.

```powershell
.\build.ps1 -Test
.\build\CueReplay.exe
```

The build calls the .NET Framework C# compiler, WPF and Windows metadata shipped with Windows. There is no NuGet restore. [Build options, tests and contributions](../CONTRIBUTING.md) · [Research and related tools](research.md) · [Report a reproducible moment](https://github.com/a842869143-source/cuereplay/issues/new/choose)

MIT licensed. See [artwork and font credits](credits.md). CueReplay is an independent open source project with no affiliation to OpenAI.
