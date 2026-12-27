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
  <strong>听招</strong> 为 Skydive 提供窗口回放和语音朗读，也可直接打开本地录像。
</p>

<p align="center">
  <a href="https://github.com/a842869143-source/cuereplay/releases/latest/download/CueReplay-win-x64.zip"><img src="docs/brand/cta-windows-zh.png" width="150" alt="下载 Windows x64 免安装包"></a>
  <a href="https://a842869143-source.github.io/cuereplay/?lang=zh&amp;play=1"><img src="docs/brand/cta-flight-zh.png" width="98" alt="在线试玩 6 秒飞行"></a>
</p>

<p align="center">
  <a href="README.md"><b>English</b></a> &nbsp;·&nbsp;
  <a href="docs/guide.zh-CN.md">指南</a> &nbsp;·&nbsp;
  <a href="https://github.com/a842869143-source/cuereplay/releases/latest">版本记录</a>
</p>

## 什么时候该左转？

点图放大，找出门环变黄的那一帧。

<p align="center">
  <a href="https://a842869143-source.github.io/cuereplay/?lang=zh&amp;frame=A"><img src="docs/brand/frame-a.webp" width="32%" alt="放大 A 帧，结束前 4.80 秒，蓝色门环完全打开"></a>
  <a href="https://a842869143-source.github.io/cuereplay/?lang=zh&amp;frame=B"><img src="docs/brand/frame-b.webp" width="32%" alt="放大 B 帧，结束前 2 秒，右侧出现琥珀色门板"></a>
  <a href="https://a842869143-source.github.io/cuereplay/?lang=zh&amp;frame=C"><img src="docs/brand/frame-c.webp" width="32%" alt="放大 C 帧，结束时，飞机错过了左侧开口"></a>
</p>

<details>
<summary><b>看答案，再飞一次</b></summary>

**B 帧。** 距离结束还有 2 秒，门环从蓝色变成金色，右半边已经被挡住了。这时顺着白箭头往左靠。

[试飞 6 秒，看看自己的三帧](https://a842869143-source.github.io/cuereplay/?lang=zh&play=1) · 用方向键或拖动画面。练习只用内置场景，无需 Skydive，也不读取屏幕。

</details>

## 用自己的画面复盘

[下载免安装包](https://github.com/a842869143-source/cuereplay/releases/latest/download/CueReplay-win-x64.zip)，解压后运行 `CueReplay.exe`。打开 MP4，或选择可见窗口开始采样。听招在内存里滚动保留最近 12 秒的画面。

1. **定格三帧**　按 <kbd>Ctrl</kbd> + <kbd>Alt</kbd> + <kbd>F9</kbd>，对照变化前后和最后一帧。
2. **圈出没看清的地方**　点「框选找变化」，用黄框圈住区域。点「换一个」切换候选，再拖动时间轴微调。
3. **征求提示**　用黑框遮挡隐私，检查每一帧。复制问题，自己发给 Skydive。也可以导出 PNG 请朋友看看，默认不附回答。

<details>
<summary><b>看实机演示，拖动时间轴、框选、换帧</b></summary>

<p align="center">
  <a href="docs/brand/replay-zh.gif">
    <picture>
      <source media="(prefers-reduced-motion: reduce)" srcset="docs/images/area-zh.png">
      <img src="docs/brand/replay-zh.gif" width="100%" alt="听招实机示例。拖动时间条，圈选门环区域，切换到下一处变化。">
    </picture>
  </a>
</p>

<p align="center"><sub>Windows 界面实录，指针按脚本绘制，回答为预写示例。&nbsp; <a href="docs/images/board-zh.png">深色</a> · <a href="docs/images/board-light-zh.png">浅色</a> · <a href="docs/images/preview-zh.png">悬停预览</a></sub></p>

</details>

## 边操作，边听提示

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

## 了解项目

[导入录像和截图](docs/guide.zh-CN.md) · [用户反馈与选题](docs/research.md) · [验证结果和局限](docs/validation.md) · [构建和参与](CONTRIBUTING.md) · [提交反馈](https://github.com/a842869143-source/cuereplay/issues/new/choose)

[MIT 开源](LICENSE) · [插画与字体说明](docs/credits.md) · 独立项目，与 OpenAI 无隶属关系。
