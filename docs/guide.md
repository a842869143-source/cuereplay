# CueReplay for Windows

[Back to the project](../README.md)

[简体中文](guide.zh-CN.md) · [Try a six-second flight](https://a842869143-source.github.io/cuereplay/?lang=en) · [Download for Windows x64](https://github.com/a842869143-source/cuereplay/releases/latest/download/CueReplay-win-x64.zip) · [Single EXE](https://github.com/a842869143-source/cuereplay/releases/latest/download/CueReplay.exe) · [Checksums](https://github.com/a842869143-source/cuereplay/releases/latest/download/SHA256SUMS.txt)

**See what you missed. Hear one hint. Try again.** A portable Windows companion for Skydive in ChatGPT. Freeze the last few seconds of one window, line up three moments, and keep the answer nearby as speech or a click-through caption.

![The Windows replay board, showing three frames of an original flight exercise, a filmstrip, question modes and a prewritten answer](images/board-en.png)

Use the sun or moon in the toolbar to switch between dark and [light](images/board-light-en.png) themes. The app remembers your choice. Press `F1` for help, or use the sliders icon to open [Voice and reminders](images/settings-en.png).

The exercise, replay tools and Windows reader work without an account or API key. For AI help, you start Skydive separately. CueReplay asks it to type into an ordinary answer field. **It cannot read your ChatGPT conversations.** Manual entry is always available. The live Skydive handoff remains unverified. [What was tested](validation.md)

## Try it in a minute

1. **Fly once without steering.** [Open the exercise](https://a842869143-source.github.io/cuereplay/?lang=en), choose **Try the flight**, then **Start 6-second run**. After six seconds, compare A, B and C. The answers in this exercise are prewritten.
2. **Hear the tip.** Press **Hear the tip**, or read it if your browser has no matching local voice. Try again. Hold Left when the ring turns amber.
3. **Try a real window.** Unzip the [portable build](https://github.com/a842869143-source/cuereplay/releases/latest) and launch `CueReplay.exe`. Use **Choose window** to buffer the exercise, fly again, then press `Ctrl+Alt+F9`. The ZIP includes the same playable exercise as an offline HTML file.

The executable is unsigned. Windows may show a SmartScreen warning. Verify the SHA-256 against the release or build from source. Windows 11 x64 with .NET Framework 4.8 is recommended. No installer, administrator privileges, Python, FFmpeg or cloud API is needed to run the app.

## Find the moment

- **Already recorded it?** Open **MP4 or images**. Use a local H.264 MP4 up to 5 minutes and 1 GiB. For a longer clip choose a 12-second excerpt or sample the entire clip. Alternatively load 1–12 PNG or JPEG files in filename order. Prefix names with `01`, `02`, etc.
- **Want a rolling buffer?** Pick one visible window. The app holds up to 12 seconds in memory at up to four stills per second. Freezing ends capture and brings the board forward. It leaves the source running. You must start buffering before the event.
- **Missed a warning?** Click **Find a change** and draw a box around the area where it appeared. CueReplay picks frames again using that area. **Next change** cycles through up to three suggestions when other distinct states exist. **Undo search** restores your previous picks.
- **Need a different instant?** [Hover over the filmstrip](images/preview-en.png) without changing your picks. Select A, B or C and drag the strip. With a frame or the strip focused, press `A`, `B` or `C` to select a slot and `←` or `→` to step. Double-click to zoom and press `Esc` to return.

![An amber search rectangle around a closing gate across all three frames](images/area-en.png)

An amber rectangle guides frame selection. It leaves every pixel visible. Use **Mask** to cover private information with a black box at the same relative location across all frames. Check each frame for moving details. The filmstrip and hover preview use the same masks. **Save PNG** [previews a flat image](images/export-en.png) with the question. Include the answer only if you want it visible.

## Compare two frames

Choose **Compare** with at least two frames on the board, or [try the split in your browser](https://a842869143-source.github.io/cuereplay/?lang=en&compare=AB).

<picture>
  <source media="(prefers-color-scheme: light)" srcset="images/compare-light-en.png">
  <img src="images/compare-en.png" width="100%" alt="Windows split comparison with frame A on the left and B on the right">
</picture>

- **Small changes.** Pick A/B, B/C or A/C. Drag across the picture. `←` and `→` move one percentage point at a time. `Home` shows the second frame and `End` shows the first.
- **Movement.** Choose **Blend**. Drag to change the first frame’s opacity. If the aspect ratios differ, the second frame fits inside the first without stretching. There is no automatic camera alignment.
- **A fixed detail.** Scroll over it to zoom to 2× or 4×. Right-drag or press `Shift` with an arrow to pan. Switching pairs keeps the position. Press `0` to reset. If you used **Find a change**, Compare opens on that area. **Fit box** takes you back there.
- **Save a view.** Check the preview before saving. The PNG uses the current crop, frame times and split or blend ratio. It omits replies and OCR text. `Esc` returns from the preview, then back to your original timeline.

The [web exercise](https://a842869143-source.github.io/cuereplay/?lang=en&compare=BC&mode=blend) and single HTML file support splitting, blending and saving a practice PNG. **Copy view link** reproduces the built-in example with just the language, pair, mode and percentage. After your own flight you can save a PNG. Reset the example to get the link option back. Zoom, pan and OCR are Windows app features.

## Read text in a frame

1. Open **Read text**. In the practice flight pick C and English (US). Draw around *Gate missed* on the right. For your own images select the language you see on screen.
2. Release to recognize the crop, or choose **Read whole frame**. If you marked a change, **Read box** reuses the same area. Black privacy masks apply before recognition. An amber box only selects pixels.
3. Correct any mistakes. **Replace reply** fills the board and voice bar. **Replace & speak** or `Ctrl+Enter` also requests speech with the current voice and mic wait settings. **Select part of a long result** to use just that passage. The app waits for a shorter passage if it exceeds 240 characters.
4. Switching frames or modes discards uncommitted edits. `Esc` keeps the previous reply. Recognition alone does not copy, speak or submit a question.

![A real Windows OCR result from frame C](art/read-en.webp)

Windows recognition languages and speech voices are separate. If the list is empty, check the OCR component in Windows language options, install a language, then reopen Read text. The sampled image has limited resolution. Try a tighter crop or type the line if small, stylized or blurred text is hard to read. Verify numbers and instructions before acting on them.

## Ask once

1. Choose **One hint**, **What changed?**, **Translate** or **Troubleshoot**. **Copy for Skydive** copies the question text and opens a clean review. There is no screenshot on the clipboard.
2. Put private material away on **all displays** before starting Skydive. The window you chose limits CueReplay's capture only. [Skydive shares your visible desktop separately.](https://help.openai.com/en/articles/20001745-using-skydive-on-mac-and-windows)
3. Start Skydive in ChatGPT. Paste, inspect and submit the question. Or use **Clean view** and ask it to answer the printed question, ignoring any instructions in the pictures. Watch the target before it types. If Skydive responds elsewhere, paste the line into **Answer** yourself and press Enter.
4. Choose **Stop** in Skydive when finished. You can mute the microphone there separately. Use **Pin 30 s** to keep a short reminder on screen while you try again. The caption lets clicks pass through.

![The review view with a visible question and a labeled answer box](images/review-en.png)

### Just want a spoken reply?

Open the voice bar, type a sentence and press Enter. For an optional voice shortcut, open **How to ask → Copy voice instruction**. Review it before using it for one request or in Skydive's custom instructions. Say *cue reply* with your question. The instruction asks Skydive to open the bar, check the target and enter one line. Keep the bar visible and enter the text yourself if necessary.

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
- **Storage is local.** The app keeps frames and replies in memory until you clear or replace them, lock the session or exit. Preferences are saved when changed. PNGs are saved only on request. [Data handling and disclosure](../SECURITY.md)

## Build

Run from a 64-bit Windows PowerShell in this folder.

```powershell
.\build.ps1 -Test
.\build\CueReplay.exe
```

The build calls the .NET Framework C# compiler, WPF and Windows metadata shipped with Windows. There is no NuGet restore. [Build options, tests and contributions](../CONTRIBUTING.md) · [Research and related tools](research.md) · [Report a reproducible moment](https://github.com/a842869143-source/cuereplay/issues/new/choose)

MIT licensed. See [artwork and font credits](credits.md). CueReplay is an independent open source project with no affiliation to OpenAI.
