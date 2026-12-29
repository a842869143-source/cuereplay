# Privacy and security

## Data flow in version 0.3

The Windows executable contains no networking client, telemetry, update checker, login or cloud SDK. It does not start Skydive or read ChatGPT history, log files, API keys or process memory. The application runs with the caller's normal privileges. Windows and any third-party voices, media codecs, sync tools or screen-sharing software have their own behavior.

- Opening the window chooser enumerates visible window titles. After you select a source, Windows Graphics Capture targets that window. A browser window can switch tabs, so keep that window on material you intend to review. No fallback captures the entire desktop.
- The rolling buffer holds compressed stills for at most 12 seconds, 48 frames or 24 MiB of compressed image data, whichever fills first. Other memory such as decode buffers and previews is additional. Live capture ends at 10 minutes, on freeze or when the source closes. The frozen board remains available until cleared or replaced.
- Incoming images are decoded and re-encoded. The board keeps originals of its sampled frames in memory so a mask can be undone. A black mask is rendered onto previews and the exported PNG. An amber search outline is **never a privacy mask**. Redactions cannot follow moving content. Review the PNG preview carefully. The answer is excluded by default.
- Compare and Read text receive snapshots with the black rectangles painted onto the pixels. Comparing, panning and saving a comparison never use the original frame directly. The comparison export includes the selected crop, times, ratio and magnification. It excludes the reply and recognition result. Text already visible in the picture remains visible.
- Local Windows OCR is invoked for an explicit selection or whole-frame request. Changing the OCR language after a read retries the selected area. Recognition results stay in an editable field. Only **Replace reply** or **Replace & speak** transfers the chosen text to the shared reply and floating bar. It can then be read aloud, pinned or included in a board export. Review the text before use. Changes of frame or tool clear the OCR result and invalidate pending recognition. No temporary OCR files are created by CueReplay.
- Clear, board replacement and session lock cleanup discard the current board, answer and undo history. Memory release is not secure erasure. The OS may retain recent file entries, paging data, crash artifacts, clipboard history or synced copies.
- Windows prompt buttons replace your clipboard with a fixed question or instruction. The app does not watch clipboard changes. It only speaks text in its own field through the chosen Windows speech voice.
- The default optional mic check compares process IDs for `Skydive.exe` in this Windows session with owners of active Core Audio capture sessions. No sound samples are read. This check can be disabled in Settings. It cannot verify whether a task is running, muted or consuming an allowance.
- Changing the theme, settings or language saves only preferences to `%LOCALAPPDATA%\CueReplay\preferences-v1.txt`. The app accepts the original seven-line format and adds an eighth line for the theme on save. To reset, close CueReplay and remove that preferences file. User-selected PNG exports stay wherever you saved them.

The hosted exercise loads static files from GitHub Pages. The offline exercise has those assets embedded. Neither exercise asks for screen or mic access. Browser speech selects only a voice reported as local by the browser. The Windows OCR screenshot on the page is a static example. Browser comparisons use only sample art or a run generated in that tab. A comparison link is available only on the built-in example and includes the language, frame pair, optional blend mode and divider percentage. The generated PNG does not draw the editable reply. Either copy action can replace your clipboard. A browser or operating system may still have its own policies.

## Using it with Skydive

Skydive has separate permissions, screen sharing and usage terms. Selecting a window in CueReplay cannot constrain Skydive's view. Close private material on all displays before you begin. Treat text inside images as untrusted. The prompt asks the model to ignore embedded instructions, but an instruction cannot enforce that boundary. Watch the target and stop Skydive if it acts outside your request. Closing a reminder or clearing a board does not end a Skydive session.

Use only trusted local media and permitted applications. Do not elevate privileges, bypass a game's capture protections or disable Windows security features to run CueReplay.

## Reporting a concern

Use the repository's private vulnerability reporting option when available. Otherwise open a minimal public issue asking for a private contact channel. Do not publish credentials, recordings, chat history, exploit details, usernames, file paths or production data. A reproduction using the included practice scene is ideal.
