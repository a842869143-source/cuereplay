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
  <strong>Replay 12 seconds in three frames.</strong><br>
  Ask Skydive about a window or clip. Hear one hint, then try again.
</p>

<p align="center">
  <a href="https://github.com/a842869143-source/cuereplay/releases/latest/download/CueReplay-win-x64.zip"><img src="docs/brand/cta-windows.png" width="174" alt="Download CueReplay for Windows x64"></a>
  <a href="https://a842869143-source.github.io/cuereplay/?lang=en"><img src="docs/brand/cta-flight.png" width="114" alt="Play the six-second flight"></a>
</p>

<p align="center">
  <a href="README.zh-CN.md"><b>简体中文</b></a> &nbsp;·&nbsp;
  <a href="docs/guide.md">Guide</a> &nbsp;·&nbsp;
  <a href="https://github.com/a842869143-source/cuereplay/releases/latest/download/CueReplay.exe">EXE only</a> &nbsp;·&nbsp;
  <a href="https://github.com/a842869143-source/cuereplay/releases/latest">Releases</a>
</p>

<p align="center">
  <a href="https://a842869143-source.github.io/cuereplay/?lang=en">
    <picture>
      <source media="(prefers-reduced-motion: reduce)" srcset="docs/images/area-en.png">
      <img src="docs/brand/replay-en.gif" width="100%" alt="Windows walkthrough. Scrub back, draw around the gate, then cycle through changes in that area.">
    </picture>
  </a>
</p>

<p align="center"><sub>Windows interface with a scripted pointer and a sample reply. &nbsp; <a href="docs/images/board-en.png">Dark</a> · <a href="docs/images/board-light-en.png">Light</a> · <a href="docs/images/preview-en.png">Frame preview</a></sub></p>

## Find the moment you missed

**That warning in the corner was gone before you could read it.** Open a clip, or start buffering one visible window before you try again. The app keeps the most recent 12 seconds in memory.

1. **Freeze** with <kbd>Ctrl</kbd> + <kbd>Alt</kbd> + <kbd>F9</kbd>. Compare the lead-up, a change and the final frame.
2. **Narrow it down.** Choose **Find a change** and draw around the warning. **Next change** shows up to three different moments in that area. Hover to preview a frame, then drag or use the arrow keys to fine-tune your pick.
3. **Ask for one hint.** Cover private details with **Mask**, copy the question and submit it to Skydive yourself. You can also export a PNG to ask a friend. Your answer stays out of the image by default.

[Try the flight in your browser](https://a842869143-source.github.io/cuereplay/?lang=en) · [Use an MP4 or screenshots](docs/guide.md#find-the-moment) · [See where frame selection fails](docs/validation.md#frame-selection)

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

## Behind the project

[Why this exists](docs/research.md) · [Tests and limitations](docs/validation.md) · [Build and contribute](CONTRIBUTING.md) · [Report a moment](https://github.com/a842869143-source/cuereplay/issues/new/choose)

[MIT](LICENSE) · [Artwork and font credits](docs/credits.md) · Independent project, unaffiliated with OpenAI.
