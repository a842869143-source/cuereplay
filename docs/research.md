# Why CueReplay exists · 为什么做听招

**The question to test** is whether someone can recover a missed cue, ask for a single hint, and return to the original task without leaving a live assistant running throughout. A spoken answer and local review are useful separately. The example is playable without Skydive so the two parts can be evaluated independently.

首轮调研完成于 2026 年 12 月 20 日，最新一轮开源项目复查在 12 月 31 日。以下是对公开发言、产品说明和开源项目的定性分析。没有联系发帖人，没有做代表性抽样。个别帖子只能证明有人遇到过，不能推断所有 Windows 用户都会遇到，也不能推断他们愿意安装新工具。

## 从反馈到产品决定

| 能核实的信号 | 设计判断 | 仍需验证 |
| --- | --- | --- |
| OpenAI 在 12 月 18 日更新 Windows 可用性。官方说明允许打字或说话，Skydive 可以看屏幕并操作应用。[发布说明](https://openai.com/index/meet-skydive/) [帮助中心](https://help.openai.com/en/articles/20001745-using-skydive-on-mac-and-windows) | 提供普通可访问的回答框。用户自行发起和终止请求。屏幕只显示几帧时也能问清楚。 | 真实版本能否稳定找到正确的框、输入并按 Enter。 |
| 一位 Mac 用户公开要求语音回答。另一个项目下有人明确希望在 Windows 使用类似能力。[反馈 #69402](https://github.com/openai/codex/issues/69402) [项目演示与评论](https://www.reddit.com/r/ChatGPT/comments/1ymdzpz/i_made_skydive_talk_back_and_stop_burning_usage/) | 朗读条能脱离复盘板使用。先让用户手工输入试听，再提供可选口令。 | 一直在游戏里的人是否愿意短暂切换输入焦点。 |
| 有人报告做完任务后，背景音乐仍触发交互。中文社区有用户担心额度消耗，还有针对用量归属的单独请求。[背景音乐个案](https://www.reddit.com/r/OpenAI/comments/1ynzbgh/skydive_usage_consumption_is_scary/) [中文讨论](https://linux.do/t/topic/3389152) [反馈 #69469](https://github.com/openai/codex/issues/69469) | 允许先在本机整理好证据再开 Skydive。持续用麦时提醒，保留手动倒计时。不把麦克风活动换算成钱或额度。 | 能否少开一段会话，以及提醒误报率。没有节省百分比的实测。 |
| 两条 Windows 报告分别描述粘贴中文后只出现部分笔画、换行后拼音候选条被遮挡。[反馈 #69506](https://github.com/openai/codex/issues/69506) [反馈 #69449](https://github.com/openai/codex/issues/69449) | 中文界面可复制只含 ASCII 字符的英文提问，仍要求用中文回答。专注复盘把原问题完整显示出来，方便口述和核对。 | 这是备用路径。报告没有确认字符损坏，也没有确认根因或适用范围。 |
| 游戏玩家讨论如何只求一句提示，避免搜索时提前看到解法。另有 Windows 报告提到游戏菜单和实际操控视角时的输入表现不同。[玩家讨论](https://www.reddit.com/r/PlayStation_X/comments/1qa02a7/googling_games_without_ruining_the_fun/) [反馈 #69465](https://github.com/openai/codex/issues/69465) | 默认只问一个观察方向。支持事后复盘、保存不带答案的 PNG。工具不接管鼠标、操作游戏或读取游戏内存。 | “不要剧透”是请求，无法保证模型遵从。事后复盘也可能打断节奏。 |
| Windows 首发反馈还涉及启动、权限和快捷键故障。[反馈 #69290](https://github.com/openai/codex/issues/69290) [反馈 #69307](https://github.com/openai/codex/issues/69307) [中文启动反馈](https://linux.do/t/topic/3393163) | 用户能先离线试玩、复盘、朗读。快捷键冲突时可更换或关闭。不尝试修改 ChatGPT、注册表权限、证书或游戏限制。 | 启动失败的用户仍需要通过官方渠道解决 Skydive 自身的问题。 |

查看过 [OpenAI 仓库的公开反馈列表](https://github.com/openai/codex/issues?q=is%3Aissue%20skydive%20in%3Atitle%20created%3A%3E%3D2026-12-18)。12 月 20 日的一次查询按上述条件返回 37 条标题。这里用它发现具体问题，不用它估算故障率。直接访问 X 原帖和回复受限，能看到的是 [Techmeme 汇编的公开摘录](https://www.techmeme.com/261215/h1340)，包括双手被占用时的教学场景和游戏演示。没有把摘录当作完整评论串，也没有对 X 做情绪或数量统计。

## 同类工具已经解决了哪些问题

- [Jarvis for Skydive](https://github.com/plazatm/skydive-jarvis-voice) 在 Mac 上已经展示了通过输入条朗读、提醒和空闲停止的工作方式。[Skydive Speech](https://github.com/bdjben/Skydive-Speech) 在 Mac 上观察屏幕中的回答。朗读条本身已有先例。听招用 Windows 桌面语音和自己的输入框，用户可以核对和修改。代价是无法自动读取 Skydive 里已经出现的回答。
- [Skydive Meter](https://github.com/zacharyol/skydive-meter) 关注 Windows 上的任务时间、用量来源和估算。听招只提供用麦迹象和倒计时。不读取账号、余额、对话或日志，也无法提供准确的额度分解。
- [OpenGameMate](https://github.com/Remersal/OpenGameMate) 关注边玩边聊。[Steam 游戏录制](https://store.steampowered.com/gamerecording) 和 [Windows Game Bar](https://support.microsoft.com/en-us/accessibility/windows/use-a-screen-reader-to-record-your-screen-with-xbox-game-bar) 已经提供录像路径。听招接收已有录像，也能临时选一个窗口，专门帮用户把刚才几秒里的问题指出来。

这些对照来自公开说明，没有把阅读文档写成对竞品的实机测评。**值得验证的差异**是当一个小提示被大特效抢走注意力时，能否在原来的缓存中圈出位置，找到另一组画面，然后只带着一句话重试。这个过程也适用于教程里的按钮状态、报错提示和需要翻译的字幕。

## 什么结果会让我们改变方向

1. **找回画面。** 先用隔离的合成事件比较固定三帧、全画面和框选。已经看到拥挤区域会明显漏选。[方法与完整负例](validation.md#frame-selection) 下一步看真实授权素材里的手选次数和耗时。若用户总是直接拖动，优先改时间条和缩略图。
2. **拿到一句话。** 分开记录能否找对框、中文能否正确输入、能否按 Enter、答案是否真的有用。只需反馈这些步骤是否成功。若经常写错位置，默认流程应回到手动填入。
3. **重试。** 网页只验证交互。练习关里再次通过不能说明真实游戏表现提升。要比较文字提示、语音和短时置顶是否减少打断，需要取得同意后做交叉体验。
4. **不打扰。** 若提醒在静音、切换设备或进程更新后失真，优先使用手动计时。项目不后台收集这些数据。用户可自愿在 [反馈表](https://github.com/a842869143-source/cuereplay/issues/new/choose) 描述可复现的场景。

## 0.5 版的取舍

2026 年 12 月 31 日，我们设想了两种用法。有人只记得提示里出现过的一个词，有人已经知道问题在哪儿，想把操作讲给队友。我们尚未组织真人对照实验。下表星标为当天从 GitHub 仓库读取的约数。相邻项目和具体问题单提供设计线索，无法证明听招用户也有同样的使用频率。

| 想解决的问题 | 公开线索 | 听招里怎样试 |
| --- | --- | --- |
| 拖动时间轴换了画面，原来的关键帧找不到了 | [OBS Studio](https://github.com/obsproject/obs-studio) 约 8.2 万星。有人提出[回放缓冲区需要保留标记](https://github.com/obsproject/obs-studio/issues/13567)。[LosslessCut](https://github.com/mifi/lossless-cut) 约 4.8 万星，[讨论里用 M 标记位置](https://github.com/mifi/lossless-cut/discussions/2731)。 | 选中画面按 Ctrl+B，书签跟随原采样位置。再次拖动 B，回到步骤单仍能找回原图。时间轴聚焦时也可按 M。 |
| 只记得某句提示，不知道在哪一秒 | [Subtitle Edit](https://github.com/SubtitleEdit/subtitleedit) 约 1.55 万星，有[画面文字识别](https://github.com/SubtitleEdit/subtitleedit/blob/main/docs/features/video-ocr.md)流程。[Windrecorder](https://github.com/yuka-friends/Windrecorder) 将 OCR 检索用于回忆画面。 | 用户主动扫描这一组已遮挡的画面，可限制到字幕区或黄框。相邻重复文字合并。保留识别失败的帧，避免误以为已检查过。关闭窗口即丢弃这次索引。 |
| 跟着步骤操作时要来回切窗口 | [ShareX](https://github.com/ShareX/ShareX) 约 4.29 万星。[置顶截图请求](https://github.com/ShareX/ShareX/issues/8163)描述了把参考图留在眼前的用法。[walkthrough](https://github.com/iambiniyam/walkthrough) 也给出了截图整理成教程的思路。 | 将画面按操作顺序编排。用 Ctrl+P 置顶翻页，返回时恢复编辑位置。可直接[翻看三步示例](https://a842869143-source.github.io/cuereplay/steps-zh.html)。 |
| 发出去的说明需要继续修订 | [Excalidraw](https://github.com/excalidraw/excalidraw) 约 13.8 万星。用户关心[导出文件能否重新打开编辑](https://github.com/excalidraw/excalidraw/issues/6948)以及[回导时丢失内容](https://github.com/excalidraw/excalidraw/issues/9540)。 | 一个 HTML 就能看、打印和回到听招继续编排。只重建可见的图文。新遮挡可以添加，导出前的黑框无法撤销。默认 PNG 便于反复修改，JPEG 适合减小体积。 |
| 希望队友看到一段变化，整段录像太大 | [ScreenToGif](https://github.com/NickeManarin/ScreenToGif) 约 2.82 万星。用户讨论了[只导出选段](https://github.com/NickeManarin/ScreenToGif/issues/745)和[减少帧数时保持时长](https://github.com/NickeManarin/ScreenToGif/issues/47)。 | 在现有回放里设起止、尺寸与速度。每隔一帧取样时保留首尾和设定的总时长。保存前显示实际编码画面、字节数及尺寸。 |
| 网页里想核对同一像素的颜色和改动比例 | [Squoosh](https://github.com/GoogleChromeLabs/squoosh) 约 2.64 万星，用户提到[用自己的两张图对照](https://github.com/GoogleChromeLabs/squoosh/issues/1246)和[放大时保留像素边界](https://github.com/GoogleChromeLabs/squoosh/issues/950)。[pixelmatch 讨论](https://github.com/mapbox/pixelmatch/issues/155)涉及阈值和变化比例的区别。[PowerToys 取色器](https://github.com/microsoft/PowerToys/blob/main/doc/devdocs/modules/colorpicker.md)提供复制颜色值的先例。 | 网页按 M 开双图放大镜，方向键微调、点色值复制。变化比例的分母只取重叠的预览像素。坐标和颜色均来自最长边不超过 1920 像素的预览。 |

我们先检查了几个容易让人误判的结果。示例中搜 Gate 仍可能漏掉一帧。隔帧导出保留的是所设播放速度下的总长，原片没有随之恢复。对反复修改的说明，原先每次导入、保存都经过 JPEG，细字会逐渐模糊。改为默认 PNG 后，测试中没有再丢失板上像素。[本轮验证和适用范围](validation.md)

下一步可用同一段含短暂警告的录像，对照手动拖动与逐帧搜字，记录找到正确画面的时间、漏读和误判。再让另一人根据步骤单完成原操作，观察是否还需要询问出错位置。若文字搜索的校对耗时更长，就保留手动定位作为主入口。

## 0.4 版的取舍

2026 年 12 月 30 日，沿着一次复盘看用户在哪一步卡住。先看 Windows 工具和本地图像项目，再看它们的问题单。星标是当天 GitHub 上的约数，只帮助选样。个别反馈并不能说明需求有多普遍。

| 复盘里遇到的问题 | 从公开项目看到的线索 | 听招的决定 |
| --- | --- | --- |
| 忘了按钮在哪儿 | [PowerToys](https://github.com/microsoft/PowerToys) 约 14.3 万星。用户希望能按名字找到操作，顺便查到快捷键。[#41030](https://github.com/microsoft/PowerToys/issues/41030) · [#44414](https://github.com/microsoft/PowerToys/issues/44414) | 主窗口用 Ctrl+K 搜中英文名称、别名和按键。F1 按任务讲解。只显示当前能用的操作。 |
| 截图已经在剪贴板里，多选文件又容易乱序 | [Umi-OCR](https://github.com/hiroi-sora/Umi-OCR/blob/main/README_en.md) 约 5 万星，支持粘贴图片。[LosslessCut 的讨论](https://github.com/mifi/lossless-cut/discussions/832)记录了拖入文件后用户对顺序的预期。 | 支持粘贴、拖入、追加。多图按文件名中的数字排序，先 2 后 10。文字框仍然粘贴文字。替换失败保留原复盘。 |
| 某个角落一闪而过，自动挑的三张都没看到 | [LosslessCut](https://github.com/mifi/lossless-cut/blob/master/docs/features.md) 约 4.8 万星，允许选定区间。有人希望播完选段就停。[#2557](https://github.com/mifi/lossless-cut/issues/2557) | 回放已有的采样帧。I 和 O 设范围，默认停在末尾，L 再开启循环。用变化柱找位置，能跳到变化最大处，也能手选和恢复。 |
| 切视图后还得重新找角落 | [Immich 的预览反馈](https://github.com/immich-app/immich/issues/21880)和 [img-comparison-slider 的键盘控制](https://github.com/sneas/img-comparison-slider)提示了视角与操作连续性。[pixelmatch](https://github.com/mapbox/pixelmatch) 展示了阈值控制。 | 在分屏、叠影和差异之间切换时保留视角。差异模式只比较重叠画面，任一 RGB 通道的绝对差除以 255 严格超过阈值就标为琥珀色。默认 12%，没有套用 pixelmatch 的感知色差算法。 |
| 想用一张图说明问题，还得开别的软件 | [ShareX](https://github.com/ShareX/sharex.github.io/blob/master/docs/region-capture.md) 约 4.3 万星，[Flameshot](https://github.com/flameshot-org/flameshot) 约 3.2 万星，都强调在原图上快速标注。ShareX 还有用户希望直接按 Ctrl+C 复制成图。[#8536](https://github.com/ShareX/ShareX/issues/8536) | 给单帧、对比图或复盘图加箭头、方框、序号和实心遮盖。预览后复制或另存 PNG。回答默认不进图。要让原始复盘也看不到一块内容，应先在主窗口遮挡。 |
| 只比两张图，能不能不用安装 | [Squoosh](https://github.com/GoogleChromeLabs/squoosh) 约 2.6 万星，展示了浏览器内处理图片的办法。 | 网页和单文件版直接选两张本地图，导出 PNG。内置练习可分享对比位置。处理个人图片时关闭分享入口，链接里不写文件名和像素。 |

这些决定来自公开资料和本项目的测试，代码按 WPF 和浏览器现有能力实现。新版不改默认首选三帧。框选后尝试后续候选时，优先给短暂出现又消失的状态一次机会。在“拥挤角落”的 134 种合成位置里，逐个看完候选能覆盖的位置从 34 增至 99，其中 69 个以前找不到，另有 4 个以前能找到、现在会漏掉。只看最大变化附近的三帧只能覆盖 3 个位置。大幅运动可能盖住小提示，所以始终保留时间轴。[查看全部 12 组对照和局限](validation.md#frame-selection)

## 0.3 版的取舍

2026 年 12 月 29 日，按用途查阅公开仓库、产品说明和问题单。下方的星标量级来自当日 GitHub 仓库信息，用于说明项目的关注度，不能代表实际使用率或具体功能的需求强度。

| 参考 | 观察 | 在听招里的处理 |
| --- | --- | --- |
| [PowerToys](https://github.com/microsoft/PowerToys) 约 14.3 万星，[文字提取器](https://learn.microsoft.com/en-us/windows/powertoys/text-extractor) | 框选图片里的文字需要合适的识别语言。有人希望省去在多个工具间复制、粘贴和朗读的步骤。[问题 #25309](https://github.com/microsoft/PowerToys/issues/25309) 和[关联讨论](https://github.com/microsoft/PowerToys/issues/24734)涉及图片和可选文字两种情况。 | 对定格后的画面框选，先校对，再明确替换或朗读。识别不会自动覆盖正在写的回答。 |
| [Umi-OCR](https://github.com/hiroi-sora/Umi-OCR) 约 5 万星，[ShareX](https://getsharex.com/docs/ocr) 的[仓库](https://github.com/ShareX/ShareX)约 4.3 万星 | 离线识别、选区和识别后的文字操作各有用途。 | 只处理一次复盘里的文字，沿用 Windows 自带识别和语音，保留单个 EXE。代价是依赖本机语言组件，采样后的细小文字也可能丢失。 |
| [LosslessCut](https://github.com/mifi/lossless-cut) 约 4.8 万星，[video-compare](https://github.com/pixop/video-compare) | 前者专门切分媒体，后者把两路画面放在同一位置对比并支持放大。 | 用现有时间轴选两帧，共用视野，保存一张对比图。剪辑、视频重编码和两路实时播放留给专用工具。 |
| [GitHub 图片差异视图](https://docs.github.com/en/repositories/working-with-files/working-with-non-code-files) 与 [img-comparison-slider](https://github.com/sneas/img-comparison-slider) | 分界线适合检查同一位置的明暗和状态，透明度叠加有助于观察位移。键盘可以精确调节。 | 桌面和练习页共用分屏与叠影操作。桌面上框选找变化后可直接定位同一块区域或识别框内文字。网页只分享内置示例的参数。 |

这些功能来自公开材料启发，代码沿用本项目的 WPF 和普通浏览器接口。未把其他项目代码、画面、服务或账号接入听招。判断是否值得继续要看两个可复现任务。其一是找出变化后，在原三帧与放大对比中分别检查一个角落，记录定位错误和完成时间。其二是对不同字号和背景的字幕记录识别、手动纠错和最终朗读的耗时，和手动输入对照。当前只有[小规模功能测试](validation.md)，还没有用户研究。若校对成本过高，应优先改善可读性和取样，保留手动输入。

## Windows implementation references

[Capture one HWND](https://learn.microsoft.com/en-us/windows/win32/api/windows.graphics.capture.interop/nf-windows-graphics-capture-interop-igraphicscaptureiteminterop-createforwindow) · [MediaComposition thumbnails](https://learn.microsoft.com/en-us/uwp/api/windows.media.editing.mediacomposition.getthumbnailsasync) · [Audio session enumeration](https://learn.microsoft.com/en-us/windows/win32/api/audiopolicy/nf-audiopolicy-iaudiosessionmanager2-getsessionenumerator) · [Layered windows](https://learn.microsoft.com/en-us/windows/win32/winmsg/window-features) · [Windows.Media.Ocr](https://learn.microsoft.com/en-us/uwp/api/windows.media.ocr.ocrengine)
