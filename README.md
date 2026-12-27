<p align="center">
  <a href="https://a842869143-source.github.io/cuereplay/?lang=en">
    <picture>
      <source media="(max-width: 575px) and (prefers-color-scheme: dark)" srcset="docs/brand/compact-dusk.jpg">
      <source media="(max-width: 575px)" srcset="docs/brand/compact-day.jpg">
      <source media="(prefers-color-scheme: dark)" srcset="docs/brand/cover-dusk.webp">
      <img alt="CueReplay · Replay and voice for Skydive on Windows" src="docs/brand/cover-day.webp" width="100%">
    </picture>
  </a>
</p>

<p align="center">
  <strong>Replay and voice for Skydive on Windows.</strong> Review a window or a local clip.
</p>

<p align="center">
  <a href="https://github.com/a842869143-source/cuereplay/releases/latest/download/CueReplay-win-x64.zip"><img src="docs/brand/cta-windows.png" width="150" alt="Download CueReplay for Windows x64"></a>
  <a href="https://a842869143-source.github.io/cuereplay/?lang=en&amp;play=1"><img src="docs/brand/cta-flight.png" width="98" alt="Play the six-second flight"></a>
</p>

<p align="center">
  <a href="README.zh-CN.md"><b>简体中文</b></a> &nbsp;·&nbsp;
  <a href="docs/guide.md">Guide</a> &nbsp;·&nbsp;
  <a href="https://github.com/a842869143-source/cuereplay/releases/latest">Releases</a>
</p>

## When should you turn?

Open a frame to spot the closing gate.

<p align="center">
  <a href="https://a842869143-source.github.io/cuereplay/?lang=en&amp;frame=A"><img src="docs/brand/frame-a.webp" width="32%" alt="Inspect A at −4.80 s. The blue gate is open."></a>
  <a href="https://a842869143-source.github.io/cuereplay/?lang=en&amp;frame=B"><img src="docs/brand/frame-b.webp" width="32%" alt="Inspect B at −2.00 s. An amber shutter covers the right."></a>
  <a href="https://a842869143-source.github.io/cuereplay/?lang=en&amp;frame=C"><img src="docs/brand/frame-c.webp" width="32%" alt="Inspect C at 0.00 s. The jet missed the opening."></a>
</p>

<details>
<summary><b>See the clue and fly again</b></summary>

**Frame B.** Two seconds before the finish, the rim turns amber and the shutter covers the right half. Follow the white arrows to the left.

[Fly for six seconds and see your own three frames](https://a842869143-source.github.io/cuereplay/?lang=en&play=1) using the arrow keys or a drag. The practice scene runs without screen capture or Skydive.

</details>

## Replay your own clips

[Download the portable ZIP](https://github.com/a842869143-source/cuereplay/releases/latest/download/CueReplay-win-x64.zip), extract it and run `CueReplay.exe`. Open an MP4, or choose one visible window to start keeping the last 12 seconds in memory.

1. **Freeze** with <kbd>Ctrl</kbd> + <kbd>Alt</kbd> + <kbd>F9</kbd>. Compare the lead-up, the change and the final frame.
2. Choose **Find a change** and draw around the area you missed. Use **Next change** to cycle through up to three candidates. Scrub the strip to fine-tune your pick.
3. **Ask for a hint.** Add a black mask over private details and check every frame. Copy the question and send it to Skydive yourself. You can also save a PNG for a friend. The answer stays out of the export by default.

<details>
<summary><b>Watch the Windows walkthrough</b></summary>

<p align="center">
  <a href="docs/brand/replay-en.gif">
    <picture>
      <source media="(prefers-reduced-motion: reduce)" srcset="docs/images/area-en.png">
      <img src="docs/brand/replay-en.gif" width="100%" alt="Windows walkthrough. Scrub back, draw around the gate, then cycle through changes in that area.">
    </picture>
  </a>
</p>

<p align="center"><sub>Windows interface with a scripted pointer and a sample reply. &nbsp; <a href="docs/images/board-en.png">Dark</a> · <a href="docs/images/board-light-en.png">Light</a> · <a href="docs/images/preview-en.png">Frame preview</a></sub></p>

</details>

## Hear the answer while you retry

<img src="docs/images/bar-en.png" width="470" alt="Floating Windows reader with an editable answer, Read and Pin controls">

Press <kbd>Ctrl</kbd> + <kbd>Alt</kbd> + <kbd>F8</kbd> and paste a line. Press <kbd>Enter</kbd> to hear it with a Windows voice. **Pin 30 s** keeps it visible while clicks pass through. <kbd>Ctrl</kbd> + <kbd>Alt</kbd> + <kbd>F10</kbd> repeats or stops speech.

**The reader and replay board work offline.** For AI help, start Skydive separately. The optional [voice instruction](docs/guide.md#just-want-a-spoken-reply) asks Skydive to type into the Answer field. That live handoff is unverified. You can always enter the text yourself.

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
