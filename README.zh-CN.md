<p align="center">
  <a href="https://a842869143-source.github.io/cuereplay/?lang=zh&amp;compare=AB&amp;mode=diff&amp;at=12">
    <picture>
      <source media="(max-width: 575px) and (prefers-color-scheme: dark)" srcset="docs/brand/compact-dusk-zh.jpg">
      <source media="(max-width: 575px)" srcset="docs/brand/compact-day-zh.jpg">
      <source media="(prefers-color-scheme: dark)" srcset="docs/brand/cover-dusk-zh.webp">
      <img alt="听招 CueReplay。Windows 单帧标注与差异对比，点击在网页上查看门环发生的变化。" src="docs/brand/cover-day-zh.webp" width="100%">
    </picture>
  </a>
</p>

<p align="center">
  <strong>听招</strong> 把一闪而过的画面留下来。对比两帧，标出变化，再听一句提示。
</p>

<p align="center">
  <a href="https://github.com/a842869143-source/cuereplay/releases/latest/download/CueReplay-win-x64.zip"><img src="docs/brand/cta-windows-zh.png" width="140" alt="下载 Windows x64 免安装包"></a>
  <a href="https://a842869143-source.github.io/cuereplay/?lang=zh&amp;local=1"><img src="docs/brand/cta-compare-zh.png" width="115" alt="在浏览器内对比自己的两张图片"></a>
</p>

<p align="center">
  <a href="README.md"><b>English</b></a> &nbsp;·&nbsp;
  <a href="https://a842869143-source.github.io/cuereplay/?lang=zh&amp;play=1">试飞 6 秒</a> &nbsp;·&nbsp;
  <a href="docs/guide.zh-CN.md">使用指南</a> &nbsp;·&nbsp;
  <a href="https://github.com/a842869143-source/cuereplay/releases/tag/v0.4.0">v0.4.0</a>
</p>

## 手上已经有两张截图？

[在浏览器里打开对比](https://a842869143-source.github.io/cuereplay/?lang=zh&local=1)，把两张图拖进去。拖分界线看前后，切到「差异」找漏看的细节。调低阈值，细微的颜色变化也会亮起来。

图片只在当前页面处理。可以自己保存 PNG，网页不会把你的图片写进分享链接。[格式、尺寸与隐私](docs/guide.zh-CN.md#在浏览器里对比自己的图片)

## 试试这道题，什么时候该左转？

下面三帧来自内置的飞行练习。点任意一帧放大，或[拖动对比 A 和 B](https://a842869143-source.github.io/cuereplay/?lang=zh&compare=AB)。

<p align="center">
  <a href="https://a842869143-source.github.io/cuereplay/?lang=zh&amp;frame=A"><img src="docs/brand/frame-a.webp" width="32%" alt="放大 A 帧，结束前 4.80 秒，蓝色门环完全打开"></a>
  <a href="https://a842869143-source.github.io/cuereplay/?lang=zh&amp;frame=B"><img src="docs/brand/frame-b.webp" width="32%" alt="放大 B 帧，结束前 2 秒，右侧出现琥珀色门板"></a>
  <a href="https://a842869143-source.github.io/cuereplay/?lang=zh&amp;frame=C"><img src="docs/brand/frame-c.webp" width="32%" alt="放大 C 帧，结束时，飞机错过了左侧开口"></a>
</p>

<details>
<summary><b>看答案，自己飞一次</b></summary>

**B 帧，结束前 2 秒。** 门环从蓝色变成金色，右侧已被挡住，这时该跟着白箭头往左靠。

[看变化高亮](https://a842869143-source.github.io/cuereplay/?lang=zh&compare=AB&mode=diff&at=12) · [把 B 和 C 叠起来看](https://a842869143-source.github.io/cuereplay/?lang=zh&compare=BC&mode=blend&at=58)

用方向键或手指拖动，飞完就能对比自己的三帧。练习使用预写提示，无需 Skydive，也不采集屏幕。

<a href="https://a842869143-source.github.io/cuereplay/?lang=zh&amp;play=1"><img src="docs/brand/cta-flight-zh.png" width="112" alt="在线试玩 6 秒飞行"></a>

</details>

## 用 Windows 版找回那一刻

[下载免安装包](https://github.com/a842869143-source/cuereplay/releases/latest/download/CueReplay-win-x64.zip)，解压运行 `CueReplay.exe`。第一次打开就有飞行示例。按 <kbd>Ctrl</kbd> + <kbd>K</kbd> 查找操作，中英文和快捷键都能搜。

1. **放入自己的画面。** 拖入 MP4 或一组截图，也可以在回答框外按 `Ctrl+V` 连续粘贴。要看刚才的操作，先选定一个可见窗口开始采样，再按 `Ctrl+Alt+F9` 定格最近 12 秒。
2. **缩小查找范围。** 点时间轴左侧的播放键，用 `I`、`O` 选起点和终点，按 `P` 跳到变化最大处。若总是跳到镜头切换，先在复盘板用黄框圈住比分、提示或菜单，再回放。回放按采样帧播放，不含原声。
3. **取相邻三帧。** 按 `Ctrl+D` 对比，分屏、叠影、差异三种模式都能同步放大。看完可以恢复先前选帧。

<p align="center">
  <a href="docs/images/playback-zh.png"><img src="docs/art/playback-zh.webp" width="49%" alt="回放中用柱高查看相邻帧的变化，指定一段范围循环"></a>
  <a href="docs/images/diff-zh.png"><img src="docs/images/diff-zh.png" width="49%" alt="门环、箭头和飞机发生变化的地方亮成琥珀色"></a>
</p>

[回放与快捷键](docs/guide.zh-CN.md#回放采样画面) · [怎么找一闪而过的提示](docs/guide.zh-CN.md#找一闪而过的提示) · [操作搜索](docs/images/commands-zh.png) · [浅色界面](docs/images/board-light-zh.png)

<details>
<summary><b>看 Windows 动图，拖时间轴、框选、对比、看差异</b></summary>

<p align="center">
  <a href="docs/brand/replay-zh.gif">
    <picture>
      <source media="(prefers-reduced-motion: reduce)" srcset="docs/images/area-zh.png">
      <img src="docs/brand/replay-zh.gif" width="100%" alt="听招实机示例。拖动时间轴，圈出门环，在同一位置分屏对比两帧。">
    </picture>
  </a>
</p>

<p align="center"><sub>Windows 界面实录，指针按脚本绘制，回答为预写示例。&nbsp; <a href="docs/images/board-zh.png">深色</a> · <a href="docs/images/board-light-zh.png">浅色</a> · <a href="docs/images/preview-zh.png">悬停预览</a></sub></p>

</details>

## 标好位置，发给队友

在复盘板或对比窗口里按 `Ctrl+S`，加箭头、方框和序号。用黑色遮盖挡住姓名和聊天，检查预览后按 `Ctrl+C` 复制图片，或另存为新 PNG。复盘图默认带提问，下面这张示例选择了「用回答替换问题」。

[![三帧标注图，B 的箭头指向关上的右半边，C 框出错过门环的提示。回答为预写示例。](docs/art/marked-zh.webp)](docs/guide.zh-CN.md#标注与导出)

## 让提示读出来

按 `Ctrl+R` 进入「框选读字」，选 C 图和英语，框住右侧的 *Gate missed*。用 Windows 已安装的 OCR 语言在本机识别，校对后可以复制全文或选一句朗读。[看实际识别结果](docs/art/read-zh.webp) · [调整声音和语速](docs/images/settings-zh.png)

<img src="docs/images/bar-zh.png" width="470" alt="听招悬浮朗读条，支持输入一句回答、朗读和置顶">

按 <kbd>Ctrl</kbd> + <kbd>Alt</kbd> + <kbd>F8</kbd> 呼出朗读条。粘贴一句回答，按 <kbd>Enter</kbd> 就能听。点「置顶 30 秒」把它留在屏幕上，鼠标点击可以穿透。按 <kbd>Ctrl</kbd> + <kbd>Alt</kbd> + <kbd>F10</kbd> 重听或停止。

**复盘和朗读可以离线使用。** 需要 AI 解读时，复制问题，自行启动 Skydive，核对后发送。可以请它在听招的回答框输入一句话，真实会话的自动填框尚未验证，随时可手动粘贴。遇到中文显示异常，试试「复制英文提问 · 中文回答」。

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
