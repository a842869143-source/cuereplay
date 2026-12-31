# Privacy and security

[中文要点](#中文要点) · [User guide](docs/guide.md) · [Reporting a concern](#reporting-a-concern)

## What CueReplay 0.5 handles

The Windows app uses normal user privileges. It contains no network client, account login, telemetry, update checker or cloud SDK. It does not launch Skydive or read ChatGPT history, API keys, log files or process memory. Windows, file pickers, media codecs, voices, clipboard managers and screen-sharing services have their own behavior.

### Windows inputs

- **Screenshots and files.** The board accepts explicitly opened, dropped or pasted local media. File import rejects URLs, UNC paths, network drives, offline files and reparse points. Copy files to a regular local folder if needed. CueReplay keeps re-encoded samples on the board. Use trusted media.
- **Reopening a step guide.** Use one local `.html` file up to 56 MiB exported directly from CueReplay. Import reads the visible title, notes, labels and embedded PNG or JPEG images. It neither launches a browser nor runs page scripts or fetches linked images. It loads only the listed pictures as re-encoded screenshots in step order. Old masks are flattened into those pictures. You can add new masks, change notes and reorder steps. Original paths, omitted frames, the reply, OCR results and undo history are absent. Save changes to a new file.
- **Clipboard.** The board reads the offered bitmap or file list when you choose **Paste** or press `Ctrl+V`. Inside a text field, normal text paste applies. There is no clipboard watcher. Copying a question, instruction, OCR result, step notes or a flattened image replaces the system clipboard. Other programs, history and sync may retain that content.
- **Window capture.** The chooser lists visible window titles. Once you pick a window and start buffering, Windows Graphics Capture targets that window. There is no desktop fallback. Switching tabs in a captured browser window can expose another tab. Freeze stops sampling, while the source keeps running.
- **Buffer.** The rolling limit is 12 seconds, 48 stills or 24 MiB of compressed frames, whichever fills first. Decoding and previews require additional memory. Capture ends on freeze, when the source closes or after 10 minutes. Frame playback uses those stills without audio.
- **Mic reminders.** The optional check is on by default. It compares `Skydive.exe` process IDs in this Windows session with active Core Audio capture-session owners. It reads no sound samples. Disable it in Settings. The result cannot confirm whether Skydive is working, muted or using an allowance.

### Before sharing

| Action | Scope |
| --- | --- |
| **Find a change** | The amber outline selects an area for comparison, OCR or cropping a GIF. It leaves the board pixels visible. |
| **Mask** on the board | Black rectangles cover the same relative position in every frame. Playback, comparison, OCR, step thumbnails, the pinned step viewer and exports use the current masks, even for earlier bookmarks. Undo applies to masks added on this board. An imported guide has no pixels behind earlier masks. Check moving details in every frame. |
| **Read text** | Windows OCR runs on a selected area or frame. Changing the language after a read retries the area. Switching frames or tools clears unaccepted text and invalidates a pending result. CueReplay creates no OCR temp files. |
| **Search frame text** | Scanning starts on request. Windows OCR reads the chosen area across the sampled frames. Stopping keeps completed results visible. Closing search or changing its language or area clears the results. Going to a match selects a frame and leaves the reply alone. No search index is saved to disk. |
| **Replace reply** or **Replace & speak** | Transfers the chosen OCR text into the shared answer and voice bar. It can then be spoken, pinned or included on an exported card. Check the words first. Copying OCR text alone leaves the answer unchanged. |
| **Cover** in Mark & export | Hides an area on the current export only. The card, single frame and comparison have separate marks. Closing the editor discards its history. An unsaved mark prompts before closing, except during session cleanup. An unfinished or rejected cover blocks exporting until redrawn or explicitly dismissed. A cover cannot hide anything on the board or in other exports. |
| **Copy image** or **Save PNG** | Flattens the visible export. The review card includes the question by default. The reply takes its place only by explicit choice. Single frames and comparisons omit both the reply and OCR field. A comparison includes its view, frame labels and settings. Words in the picture itself remain visible. |
| **Export GIF** | The range may include many frames beyond A/B/C. **Box only** crops to the amber selection while enabled. Inspect the entire preview. The file contains compressed, masked pictures and animation timing. It omits sound, source paths, reply text and OCR results. |
| **Steps** | Each bookmark refers to one sampled frame. A pinned guide can appear in screen sharing. **Copy notes** includes the title, step numbers, times or picture numbers and notes. **Copy as image** and **Save HTML** also include the listed pictures. The reply, OCR fields, source paths and unlisted frames are excluded. |

**Treat a saved guide like a set of screenshots.** The HTML embeds all listed images and notes. Anyone with the file can see every step, including those hidden while navigating. The file works offline and includes local code for navigation, comparison, zoom and printing. Opening HTML in a browser can run scripts. Avoid double-clicking unfamiliar HTML. A file that imports successfully is no guarantee of its origin. Applying a mask later leaves earlier files and clipboard copies unchanged. Check text you typed as well as the pictures.

### What remains

- Clearing or replacing a board discards its frames, masks, reply, current draft and undo history. You can reopen an exported guide to edit the saved steps. Appending screenshots preserves existing steps. Clearing just the reply keeps the board. Windows lock, disconnect, logoff or suspend notifications trigger session cleanup. Releasing memory cannot securely erase copies in paging files or crash artifacts.
- Changing preferences writes `%LOCALAPPDATA%\CueReplay\preferences-v1.txt`. It contains language, reminder interval, mic check, speech wait, voice, rate, shortcut group and theme. Older seven-line files are accepted. To reset, close CueReplay and remove that preferences file.
- Saving a PNG, GIF or HTML guide from Windows creates a temporary file in your chosen folder, then renames it to a new file without overwriting an existing name. A crash or failed cleanup may leave a `.cuereplay-*.tmp` file in that folder. Choose a private local folder if you do not want automatic syncing.
- **Clearing the board does not remove saved files, clipboard contents or history.** Check the clipboard, pinned items, recent files and any shared folders separately.

## Browser and offline HTML

GitHub Pages receives ordinary page requests for the hosted practice page. The offline `CueReplay-Practice.html` embeds the assets. Neither practice page requests screen or microphone access. The flight and its replies are examples. Browser speech uses only voices the browser labels as local. The OCR example is a screenshot.

- Opening, dropping or pasting pictures gives the page those images for processing in the current tab. Pasting uses image files supplied by the browser in the paste event. The page never polls the clipboard, uploads these images or generates links to them. **Clear & return** releases the local pair. `Esc` closes the lens first if open.
- **Inspect pixels** reports the colors of the fitted previews. Clicking a color copies its hex code. Copying an example link or a question also replaces clipboard text. Only the built-in flight offers a comparison link. It encodes language, frame pair, mode and percentage.
- A saved PNG contains the visible comparison and labels. It omits the lens, crosshair, source filenames and edited reply. Check the pictures themselves before sharing. To cover private details, use the Windows app.

## Using it with Skydive

Skydive has separate permissions, screen sharing and usage terms. Selecting a window in CueReplay cannot constrain Skydive's view. Close private material on all displays before starting it. Treat instructions in images as untrusted. Watch where Skydive types and stop it if it acts outside your request. Clearing a board or closing a reminder cannot stop Skydive. Use only permitted apps and capture methods. Keep Windows security features enabled.

## Reporting a concern

Use the repository's private vulnerability reporting option when available. Otherwise open a minimal public issue asking for a private contact channel. Keep exploit details, credentials, recordings, personal exports, OCR results, chats, usernames, file paths and production data out of public issues. A reproduction with the included practice scene is ideal.

## 中文要点

- **采样与语音。** 选定窗口并开始采样后才会捕获该窗口。浏览器切换标签页可能露出其他内容。缓存最多 12 秒、48 张或 24 MiB 的压缩画面，先到哪项就按哪项限制。用麦提醒默认开启，只查活动会话，不读取声音。Skydive 需要单独停止或静音。开始共享前请收起所有显示器上的隐私内容，包括置顶小窗。
- **剪贴板。** Windows 复盘板只在主动粘贴时读取截图或文件列表，文本框内仍可粘贴文字。复制问题、识别结果、步骤说明或图片会替换系统剪贴板。历史记录、同步功能和其他应用可能保留副本。
- **遮挡和识别。** 黄框选择范围，不能隐藏内容。复盘板的黑色「遮挡」可撤销，作用于所有采样图、回放、识别输入、已收藏步骤的后续预览与导出。本次新增遮挡前的采样图仍在内存中。「标注与导出」里的「遮盖」只影响当前导出图。逐帧搜字由你启动，Windows 在本机识别。点停止后仍可看已完成的结果。切换语言、范围或关闭搜字窗口会清空结果，听招不把索引写到磁盘。
- **动图和步骤单。** GIF 可能包含 A、B、C 之外的画面。开启「只看黄框」会裁切动图。请逐帧核对。复制步骤文字包含标题、步骤编号、时间或图片序号和说明。长图和离线 HTML 还嵌入列出的全部画面。翻到哪一步都不影响别人查看其余步骤。回答和识别结果不会自动加入。请检查自己输入的文字，只打开来源可信的 HTML。
- **重新导入步骤单。** 单独打开听招直接导出的一份本地 `.html` 文件，最大 56 MiB。听招只读取可见的标题、说明、标签和内嵌的 PNG 或 JPEG 图片，按步骤顺序重新编码成截图，不启动浏览器、不运行网页脚本、不加载外部图片。已有遮挡已和图片合为一体，不能撤销。可以调整顺序、修改说明、添加遮挡，再另存新文件。未列出的帧、原文件名、回答、识别结果和撤销历史都不会恢复。导入成功也不能证明来源可信，请勿双击来历不明的 HTML。
- **保存与清理。** Windows 版保存 PNG、GIF 或 HTML 时先在目标文件夹写临时文件，再改为新文件名，不覆盖已有文件。意外退出可能残留含导出内容的 `.cuereplay-*.tmp`。留意同步文件夹。「清空回答」会保留画面和步骤，追加截图会保留已有步骤。清空或替换复盘板、锁屏、退出会丢弃当前未保存的修改。之后的遮挡和清理不会更改已导出的文件、剪贴板或历史记录。
- **网页和离线练习页。** 选择、拖入或粘贴图片后只在当前标签页处理。粘贴只接收浏览器在本次操作中提供的图片，不监视剪贴板，不上传，也不生成个人图片的分享链接。点色值会复制预览图上的色码。PNG 不带放大镜、十字线、源文件名或编辑过的回答。「清空并返回」不会删除已保存的图片。[中文使用指南](docs/guide.zh-CN.md)
- **报告安全问题。** 请优先私下报告。没有私密报告入口时，可在公开议题中只询问联系渠道。请勿公开漏洞细节、账号信息、日志、真实录屏、私人步骤单、识别结果或聊天记录。
