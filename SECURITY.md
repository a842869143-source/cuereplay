# Privacy and security

[中文要点](#中文要点) · [User guide](docs/guide.md) · [Reporting a concern](#reporting-a-concern)

## What CueReplay 0.4 handles

The Windows app uses normal user privileges. It contains no network client, account login, telemetry, update checker or cloud SDK. It does not launch Skydive or read ChatGPT history, API keys, log files or process memory. Windows, file pickers, media codecs, voices, clipboard managers and screen-sharing services have their own behavior.

### Windows inputs

- **Screenshots and files.** The board accepts explicitly opened, dropped or pasted local media. File import rejects URLs, UNC paths, network drives, offline files and reparse points. Copy files to a regular local folder if needed. CueReplay keeps re-encoded samples on the board. Use trusted media.
- **Clipboard.** The board reads the offered bitmap or file list when you choose **Paste** or press `Ctrl+V`. Inside a text field, normal text paste applies. There is no clipboard watcher. Copying a question, instruction, OCR text or flattened image replaces the system clipboard. Other programs, history and sync may retain that content.
- **Window capture.** The chooser lists visible window titles. Once you pick a window and start buffering, Windows Graphics Capture targets that window. There is no desktop fallback. Switching tabs in a captured browser window can expose another tab. Freeze stops sampling, while the source keeps running.
- **Buffer.** The rolling limit is 12 seconds, 48 stills or 24 MiB of compressed frames, whichever fills first. Decoding and previews require additional memory. Capture ends on freeze, when the source closes or after 10 minutes. Frame playback uses those stills without audio.
- **Mic reminders.** The optional check is on by default. It compares `Skydive.exe` process IDs in this Windows session with active Core Audio capture-session owners. It reads no sound samples. Disable it in Settings. The result cannot confirm whether Skydive is working, muted or using an allowance.

### Before sharing

| Action | Scope |
| --- | --- |
| **Find a change** | The amber outline selects a search area. Every pixel remains visible. |
| **Mask** on the board | Black rectangles cover the same relative position in every frame. Playback, comparison, OCR and export receive masked views. Sampled originals remain in memory for undo. Check moving details in every frame. |
| **Read text** | Windows OCR runs on a selected area or frame. Changing the language after a read retries the area. Switching frames or tools clears unaccepted text and invalidates a pending result. CueReplay creates no OCR temp files. |
| **Replace reply** or **Replace & speak** | Transfers the chosen OCR text into the shared answer and voice bar. It can then be spoken, pinned or included on an exported card. Check the words first. Copying OCR text alone leaves the answer unchanged. |
| **Cover** in Mark & export | Hides an area on the current export only. The card, single frame and comparison have separate marks. Closing the editor discards its history. An unsaved mark prompts before closing, except during session cleanup. An unfinished or rejected cover blocks exporting until redrawn or explicitly dismissed. A cover cannot hide anything on the board or in other exports. |
| **Copy image** or **Save PNG** | Flattens the visible export. The review card includes the question by default. The reply takes its place only by explicit choice. Single frames and comparisons omit both the reply and OCR field. A comparison includes its view, frame labels and settings. Words in the picture itself remain visible. |

### What remains

- Clearing or replacing a board discards the current frames, masks, reply and undo history. Clearing just the reply keeps the board. Windows lock, disconnect, logoff or suspend notifications trigger session cleanup. Releasing memory cannot securely erase copies in paging files or crash artifacts.
- Changing preferences writes `%LOCALAPPDATA%\CueReplay\preferences-v1.txt`. It contains language, reminder interval, mic check, speech wait, voice, rate, shortcut group and theme. Older seven-line files are accepted. To reset, close CueReplay and remove that preferences file.
- Saving a PNG creates a temporary file in your chosen folder, then renames it to a new file without overwriting an existing name. A crash or failed cleanup may leave a `.cuereplay-*.tmp` file in that folder. Choose a private local folder if you do not want automatic syncing.
- **Clearing the board does not remove saved files, clipboard contents or history.** Check the clipboard, pinned items, recent files and any shared folders separately.

## Browser and offline HTML

GitHub Pages serves the hosted site and receives ordinary page requests. The offline HTML embeds its assets. Neither page requests screen or microphone access. The flight and its replies are examples. Browser speech uses only voices the browser labels as local. The OCR example is a screenshot.

Selected or dropped images are decoded in the current tab. CueReplay does not upload them, read the clipboard, generate a link to them or include source filenames in a PNG. **Clear & return** or `Esc` releases the local pair. A downloaded comparison still contains the visible pixels. Review them before sharing. Use the Windows app if you need masks.

Copying an example link or question can replace clipboard text. Only the built-in example offers a comparison link. It encodes language, frame pair, mode and percentage. Neither a comparison PNG nor its link includes the edited reply.

## Using it with Skydive

Skydive has separate permissions, screen sharing and usage terms. Selecting a window in CueReplay cannot constrain Skydive's view. Close private material on all displays before starting it. Treat instructions in images as untrusted. Watch where Skydive types and stop it if it acts outside your request. Clearing a board or closing a reminder cannot stop Skydive. Use only permitted apps and capture methods. Keep Windows security features enabled.

## Reporting a concern

Use the repository's private vulnerability reporting option when available. Otherwise open a minimal public issue asking for a private contact channel. Keep exploit details, credentials, recordings, chats, usernames, file paths and production data out of public issues. A reproduction with the included practice scene is ideal.

## 中文要点

- 复盘板只在主动粘贴时读取截图或文件列表。回答框内正常粘贴文字。复制问题、识别文字或图片会替换系统剪贴板内容。清空回答会保留画面，清空复盘板也不会删除导出文件或剪贴板历史。
- 选取窗口并开始采样后才捕获该窗口。浏览器切换标签页可能露出其他内容。用麦提醒默认开启，只查询会话状态，不读取声音。需要自行停止或静音 Skydive。开始前请收起所有显示器上的隐私内容。
- 黄框只查找变化。复盘板的黑色「遮挡」影响所有帧、回放、读字与导出，可撤销。「标注与导出」中的「遮盖」只影响当前导出图。分享前逐帧检查移动的信息。
- Windows 版保存 PNG 时先在目标文件夹写临时文件，再换成新文件名，不覆盖已有文件。意外退出时，目录中可能残留含图片的 `.cuereplay-*.tmp`。对隐私敏感时，请避开自动同步文件夹。
- 网页和离线 HTML 都在当前标签页处理所选图片，不上传，也不生成本地图片的分享链接。「清空并返回」不影响已保存的文件。[中文使用指南](docs/guide.zh-CN.md)
- 安全问题请优先私下报告。没有私密报告入口时，可在公开议题中只询问联系渠道。请勿公开漏洞细节、账号信息、日志、真实录屏或聊天记录。
