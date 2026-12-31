<p align="center">
  <a href="https://a842869143-source.github.io/cuereplay/steps-en.html">
    <picture>
      <source media="(max-width: 575px) and (prefers-color-scheme: dark)" srcset="docs/brand/compact-dusk.jpg">
      <source media="(max-width: 575px)" srcset="docs/brand/compact-day.jpg">
      <source media="(prefers-color-scheme: dark)" srcset="docs/brand/cover-dusk.webp">
      <img alt="CueReplay step editor and pinned reference. Open a real three-step export." src="docs/brand/cover-day.webp" width="100%">
    </picture>
  </a>
</p>

<p align="center">
  <strong>Replay the last 12 seconds on Windows.</strong> Find a missed warning and turn it into steps someone can follow.
</p>

<p align="center">
  <a href="https://github.com/a842869143-source/cuereplay/releases/latest/download/CueReplay-win-x64.zip"><img src="docs/brand/cta-windows.png" width="134" alt="Download the Windows x64 ZIP"></a>
  <a href="https://a842869143-source.github.io/cuereplay/?lang=en&amp;local=1"><img src="docs/brand/cta-compare.png" width="110" alt="Compare two of your own images locally in the browser"></a>
</p>

<p align="center">
  <a href="README.zh-CN.md"><b>简体中文</b></a> · <a href="https://a842869143-source.github.io/cuereplay/?lang=en&amp;play=1">Demo</a> · <a href="docs/guide.md">Guide</a> · <a href="https://github.com/a842869143-source/cuereplay/releases/tag/v0.5.0">v0.5.0</a>
</p>

## Turn a replay into a guide

[Open the three-step example](https://a842869143-source.github.io/cuereplay/steps-en.html). Select step 2 and choose **Compare with previous**. Watch the right side of the gate. This is an actual Windows export you can read on a phone or print.

- **Find a word.** Press `Ctrl+Shift+F`, choose English and scan the sample. Search for `missed`, check the image and press Enter to [jump to that frame](docs/guide.md#find-text-across-frames).
- **Keep the moment.** Press `Ctrl+B` to bookmark it. In **Steps**, use `Ctrl+I` to pick more frames, add a note and press `Ctrl+P` to [pin the guide](docs/images/reference-en.png).
- **Share instructions.** Copy a tall image or save one offline HTML file. Drop it back into CueReplay to [edit notes and reorder steps](docs/guide.md#reopen-a-saved-guide).
- **Show motion.** Press `Ctrl+G` with two or more frames. [Trim the range](docs/guide.md#export-an-animated-gif), preview the size and save a silent GIF. [See an export](docs/brand/gate.gif).

<p align="center">
  <a href="docs/images/words-en.png"><img src="docs/art/words-en.webp" width="49%" alt="Search for Gate and review the last match on the timeline"></a>
  <a href="docs/images/picker-en.png"><img src="docs/art/picker-en.webp" width="49%" alt="Choose steps from 13 frames. Teal marks existing steps, amber marks new picks."></a>
</p>

**Mask before sharing.** Check every picture and note. A guide contains just the listed pictures, their labels, your title and notes. The default PNG option preserves the sampled pixels. Choose JPEG for a smaller file. [Guide controls](docs/guide.md#make-a-step-guide) · [GIF preview](docs/images/gif-en.png)

## Already have two screenshots?

[Open the browser comparison](https://a842869143-source.github.io/cuereplay/?lang=en&local=1) and paste them in. Press `M` to magnify the same spot on both pictures. Nudge the point with arrow keys and click either color to copy its hex value. In **Difference**, the threshold sets sensitivity. The percentage beside it shows how many overlapping pixels changed.

Images stay in this tab. Measurements use previews up to 1,920 pixels on the long edge. The loupe and cursor stay out of the saved PNG. [Formats, limits and privacy](docs/guide.md#compare-your-own-images)

## When should you turn?

These are three stills from the practice flight. Open one to inspect it, or [slide between A and B](https://a842869143-source.github.io/cuereplay/?lang=en&compare=AB).

<p align="center">
  <a href="https://a842869143-source.github.io/cuereplay/?lang=en&amp;frame=A"><img src="docs/brand/frame-a.webp" width="32%" alt="Inspect A at −4.80 s. The blue gate is open."></a>
  <a href="https://a842869143-source.github.io/cuereplay/?lang=en&amp;frame=B"><img src="docs/brand/frame-b.webp" width="32%" alt="Inspect B at −2.00 s. An amber shutter covers the right."></a>
  <a href="https://a842869143-source.github.io/cuereplay/?lang=en&amp;frame=C"><img src="docs/brand/frame-c.webp" width="32%" alt="Inspect C at 0.00 s. The jet missed the opening."></a>
</p>

<details>
<summary><b>Reveal the cue and try the flight</b></summary>

**Frame B, two seconds from the end.** The gate turns amber and the shutter covers the right half. Follow the white arrows to the left.

[Highlight the changes](https://a842869143-source.github.io/cuereplay/?lang=en&compare=AB&mode=diff&at=12) · [Blend B and C](https://a842869143-source.github.io/cuereplay/?lang=en&compare=BC&mode=blend&at=58)

Use the arrow keys or drag to steer. At the end you get three frames from your own flight. The exercise uses prepared hints, needs no Skydive account and never captures your screen.

<a href="https://a842869143-source.github.io/cuereplay/?lang=en&amp;play=1"><img src="docs/brand/cta-flight.png" width="112" alt="Try the six-second flight"></a>

</details>

## Find that moment on Windows

[Download the portable ZIP](https://github.com/a842869143-source/cuereplay/releases/latest/download/CueReplay-win-x64.zip), extract it and run `CueReplay.exe`. It opens with the practice flight. Press <kbd>Ctrl</kbd> + <kbd>K</kbd> to look up an action by name or shortcut in English or Chinese.

1. **Get your frames.** Drop in an MP4 or a set of screenshots. Paste images with `Ctrl+V` outside the reply field. For a live window, start sampling first and press `Ctrl+Alt+F9` to freeze the last 12 seconds.
2. **Narrow the search.** Press Play beside the timeline. Mark a range with `I` and `O`, then press `P` to pause at the biggest change. If a camera cut gets in the way, box the scoreboard or warning on the board and try again. Playback uses silent sampled stills.
3. **Bring back three frames.** Choose **Use 3 frames** and press `Ctrl+D` to compare. Split, blend and difference views share the same zoom. Use **Undo picks** to restore your previous selection.

<p align="center">
  <a href="docs/images/playback-en.png"><img src="docs/art/playback-en.webp" width="49%" alt="Play a chosen range with bars showing how much each frame changed"></a>
  <a href="docs/images/diff-en.png"><img src="docs/images/diff-en.png" width="49%" alt="The moving gate, arrows and jet stand out in amber"></a>
</p>

[Playback keys](docs/guide.md#play-sampled-frames) · [Find a brief warning](docs/guide.md#recover-a-brief-warning) · [Command search](docs/images/commands-en.png) · [Light theme](docs/images/board-light-en.png)

<details>
<summary><b>Watch the Windows walkthrough, from scrubbing the timeline to leaving a note</b></summary>

<p align="center">
  <a href="docs/brand/replay-en.gif">
    <picture>
      <source media="(prefers-reduced-motion: reduce)" srcset="docs/images/area-en.png">
      <img src="docs/brand/replay-en.gif" width="100%" alt="Windows walkthrough. Scrub back, draw around the gate, compare two picks, then write a note.">
    </picture>
  </a>
</p>

<p align="center"><sub>Windows interface with a scripted pointer and a sample reply. &nbsp; <a href="docs/images/board-en.png">Dark</a> · <a href="docs/images/board-light-en.png">Light</a> · <a href="docs/images/preview-en.png">Frame preview</a></sub></p>

</details>

## Point out the change

Press `Ctrl+S` on the board or in Compare. Add an arrow, box or numbered step. Cover names and chat, check the preview, then copy the image with `Ctrl+C` or save a new PNG. Review cards usually show the question. This example includes the prepared reply by choice.

[![A numbered sequence. An arrow marks the closing gate in B and a box highlights the warning in C.](docs/art/marked-en.webp)](docs/guide.md#mark-and-export)

## Hear a line you missed

Press `Ctrl+R` and choose C and English. Draw around *Gate missed* on the right. Windows recognizes the words locally using an installed OCR language. Check the result before copying the text or listening to a selection. [See the OCR result](docs/art/read-en.webp) · [Preview a voice and speed](docs/images/settings-en.png)

<img src="docs/images/bar-en.png" width="470" alt="Floating Windows reader with an editable answer, Read and Pin controls">

Press <kbd>Ctrl</kbd> + <kbd>Alt</kbd> + <kbd>F8</kbd> and paste a line. Press <kbd>Enter</kbd> to hear it with a Windows voice. **Pin 30 s** keeps it visible while clicks pass through. <kbd>Ctrl</kbd> + <kbd>Alt</kbd> + <kbd>F10</kbd> repeats or stops speech.

**The reader and replay board work offline.** For AI help, copy a question, start Skydive separately and submit it yourself. The optional [voice instruction](docs/guide.md#just-want-a-spoken-reply) asks Skydive to type into the Answer field. That live handoff is unverified. You can always enter the text yourself.

<details>
<summary><b>Download, verify and run</b></summary>

Use the [portable ZIP](https://github.com/a842869143-source/cuereplay/releases/latest/download/CueReplay-win-x64.zip) for the app, bilingual instructions and an offline practice file. Or run the [standalone EXE](https://github.com/a842869143-source/cuereplay/releases/latest/download/CueReplay.exe). Windows 11 x64 with .NET Framework 4.8 recommended. The executable is unsigned. Check the [SHA-256 values](https://github.com/a842869143-source/cuereplay/releases/latest/download/SHA256SUMS.txt) or [build from source](CONTRIBUTING.md).

</details>

<details>
<summary><b>What happens to my screen and microphone?</b></summary>

Capture starts only after you choose a window. Use it where capture and overlays are allowed. The amber box finds changes. A black mask covers an area across frames. Check moving details before saving or sharing.

Skydive shares your desktop independently. Clear private material from every display before you start it. The optional mic check inspects Windows session ownership and reads no sound. Reminders cannot track your allowance or end a task. Stop or mute Skydive yourself. [Data handling](SECURITY.md) · [Official Skydive guide](https://help.openai.com/en/articles/20001745-using-skydive-on-mac-and-windows)

</details>

## Project notes

[Import clips and screenshots](docs/guide.md#find-the-moment) · [Why this exists](docs/research.md) · [Tests and limitations](docs/validation.md) · [Build and contribute](CONTRIBUTING.md) · [Report a moment](https://github.com/a842869143-source/cuereplay/issues/new/choose)

[MIT](LICENSE) · [Artwork and font credits](docs/credits.md) · Independent project, unaffiliated with OpenAI.
