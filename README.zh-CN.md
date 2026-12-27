<p align="center">
  <a href="https://a842869143-source.github.io/cuereplay/?lang=zh">
    <picture>
      <source media="(max-width: 575px) and (prefers-color-scheme: dark)" srcset="docs/brand/compact-dusk-zh.jpg">
      <source media="(max-width: 575px)" srcset="docs/brand/compact-day-zh.jpg">
      <source media="(prefers-color-scheme: dark)" srcset="docs/brand/cover-dusk-zh.webp">
      <img alt="听招 CueReplay · Skydive 的 Windows 复盘与朗读助手" src="docs/brand/cover-day-zh.webp" width="100%">
    </picture>
  </a>
</p>

<p align="center">
  <strong>回看 12 秒，定格三帧，听一句提示。</strong><br>
  选一个窗口或一段录像，圈出没看清的地方，问问 Skydive。
</p>

<p align="center">
  <a href="https://github.com/a842869143-source/cuereplay/releases/latest/download/CueReplay-win-x64.zip"><img src="docs/brand/cta-windows-zh.png" width="174" alt="下载 Windows x64 免安装包"></a>
  <a href="https://a842869143-source.github.io/cuereplay/?lang=zh"><img src="docs/brand/cta-flight-zh.png" width="114" alt="在线试玩 6 秒飞行"></a>
</p>

<p align="center">
  <a href="README.md"><b>English</b></a> &nbsp;·&nbsp;
  <a href="docs/guide.zh-CN.md">指南</a> &nbsp;·&nbsp;
  <a href="https://github.com/a842869143-source/cuereplay/releases/latest/download/CueReplay.exe">单独 EXE</a> &nbsp;·&nbsp;
  <a href="https://github.com/a842869143-source/cuereplay/releases/latest">发布页</a>
</p>

<p align="center">
  <a href="https://a842869143-source.github.io/cuereplay/?lang=zh">
    <picture>
      <source media="(prefers-reduced-motion: reduce)" srcset="docs/images/area-zh.png">
      <img src="docs/brand/replay-zh.gif" width="100%" alt="听招实机示例。拖动时间条，圈选门环区域，切换到下一处变化。">
    </picture>
  </a>
</p>

<p align="center"><sub>Windows 界面实录，指针按脚本绘制，回答为预写示例。&nbsp; <a href="docs/images/board-zh.png">深色</a> · <a href="docs/images/board-light-zh.png">浅色</a> · <a href="docs/images/preview-zh.png">悬停预览</a></sub></p>

## 闪过的提示怎么找回来？

已有录像就打开 MP4。想在下一次操作时随时回看，就先选一个可见窗口开始采样。听招只在内存里滚动保留最近 12 秒。

1. **定格。** 按 <kbd>Ctrl</kbd> + <kbd>Alt</kbd> + <kbd>F9</kbd>，对照开始、变化和最后一帧。
2. **框选找变化。** 圈住提示出现的位置，点「换一个」切换最多三组候选。在时间轴上悬停预览，再拖动或按方向键微调。
3. **只问一个提示。** 用黑框遮挡隐私，再复制问题，自行发给 Skydive。也可以导出 PNG 发给朋友，默认不附上回答。

[在线试玩六秒飞行](https://a842869143-source.github.io/cuereplay/?lang=zh) · [导入录像或截图](docs/guide.zh-CN.md) · [选帧会在哪些情况下失效](docs/validation.md#frame-selection)

## 提示留在耳边，双手继续操作

<img src="docs/images/bar-zh.png" width="470" alt="听招悬浮朗读条，支持输入一句回答、朗读和置顶">

按 <kbd>Ctrl</kbd> + <kbd>Alt</kbd> + <kbd>F8</kbd> 呼出朗读条。粘贴一句回答，按 <kbd>Enter</kbd> 就能听。点「置顶 30 秒」把它留在屏幕上，鼠标点击可以穿透。按 <kbd>Ctrl</kbd> + <kbd>Alt</kbd> + <kbd>F10</kbd> 重听或停止。

**复盘和朗读可以离线使用。** 需要 AI 解读时请自行启动 Skydive。可以请它在听招的回答框输入一句话，真实会话的自动填框尚未验证，随时可手动粘贴。遇到中文显示异常，试试「复制英文提问 · 中文回答」。

<details>
<summary><b>下载哪个文件，怎么运行？</b></summary>

推荐[免安装 ZIP](https://github.com/a842869143-source/cuereplay/releases/latest/download/CueReplay-win-x64.zip)，解压后运行 `CueReplay.exe`。包内还有双语指南和离线飞行练习。也可[只下载 EXE](https://github.com/a842869143-source/cuereplay/releases/latest/download/CueReplay.exe)。推荐 Windows 11 x64 和 .NET Framework 4.8。程序未签名，可以[核对 SHA-256](https://github.com/a842869143-source/cuereplay/releases/latest/download/SHA256SUMS.txt) 或[自行构建](CONTRIBUTING.md)。

</details>

<details>
<summary><b>屏幕和麦克风会被怎样使用？</b></summary>

选定窗口后才开始采样。请只在允许捕获和使用悬浮窗的应用中使用。黄框只用于比较变化，黑框才会遮住区域。画面中的名字和弹窗可能移动，请逐帧检查。

Skydive 的屏幕共享范围独立。启动前先收起所有显示器上的隐私内容。听招的用麦检测只查询 Windows 会话归属，不读声音。提醒无法统计额度或结束任务。请在 Skydive 中自行停止或静音。[数据说明](SECURITY.md) · [Skydive 官方指南](https://help.openai.com/en/articles/20001745-using-skydive-on-mac-and-windows)

</details>

## 项目背后

[用户反馈与选题](docs/research.md) · [验证结果和局限](docs/validation.md) · [构建和参与](CONTRIBUTING.md) · [提交反馈](https://github.com/a842869143-source/cuereplay/issues/new/choose)

[MIT 开源](LICENSE) · [插画与字体说明](docs/credits.md) · 独立项目，与 OpenAI 无隶属关系。
