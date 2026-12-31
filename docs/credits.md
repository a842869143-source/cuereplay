# Artwork and typography

[Back to CueReplay](../README.md) · [中文主页](../README.zh-CN.md) · [Play the exercise](https://a842869143-source.github.io/cuereplay/)

The white jet, closing gate and canyon make up the original practice flight. The Windows app and the browser exercise share a [static canyon backdrop](art/canyon.jpg) created for CueReplay with OpenAI image generation. [Windows drawing code](../src/Replay/Practice.cs) and the [browser canvas](play.js) draw the jet, gate, arrows and status indicators. The sample answers are written in advance. No user screenshots or recordings appear in the examples.

The [day](art/horizon-day.webp) and [dusk](art/horizon-dusk.webp) panoramas were created for CueReplay with OpenAI image generation, as were the earlier alpine backdrops. The covers combine the [Windows icon](../tools/Icon.cs) with actual [step editor](images/steps-en.png) and [pinned reference](images/reference-en.png) screenshots. The [poster script](../tools/posters.cjs) lays out the type, buttons, and three linked frames from the practice scene. The [social preview](brand/social.jpg) uses the same sources.

The [English](art/read-en.webp) and [Chinese](art/read-zh.webp) readouts show a Windows OCR result from the built-in flight. Run `.\build\Checks.exe --ocr` after a test build with English OCR available to render these views to `build\screens`. The [player](images/playback-en.png) and [export editor](images/export-en.png) also use the synthetic [replay board](images/board-en.png). The sample text in the example card is explicitly included for the demonstration.

The [English guide](steps-en.html), [Chinese guide](steps-zh.html) and [silent GIF](brand/gate.gif) are outputs of the Windows application’s own writers. [Step checks](../tests/StepChecks.cs) select the smaller JPEG option for the public examples. [Word search](images/words-en.png) shows the local OCR engine’s actual results, including its imperfect digit recognition. The [selection panel](images/picker-en.png) and [GIF preview](images/gif-en.png) use the same authored flight.

The [walkthrough](../tests/Walkthrough.cs) steps through the real WPF controls with practice frames and adds a scripted pointer to the renders. It does not operate a real mouse. To reproduce the GIFs on Windows, run `.\build.ps1 -Test` followed by `.\tools\walkthrough.ps1` with FFmpeg on PATH. To refresh the native screenshots, GitHub covers and buttons together, run `.\build.ps1 -Test -Render`, then `.\build\Checks.exe --ocr` and `node tools/posters.cjs --sync-native` with Chrome, Playwright and FFmpeg available. Review the generated images in both languages before committing.

## Fonts

| Typeface | Used for | License |
| --- | --- | --- |
| [Outfit](https://github.com/Outfitio/Outfit-Fonts) | Wordmark, Latin headings and interface | [SIL Open Font License 1.1](type/Outfit-OFL.txt) |

The [Latin font file](https://fonts.gstatic.com/s/outfit/v15/QGYvz_MVcBeNP4NJtEtq.woff2) comes from Google Fonts. The browser loads a copy from this project. The single-file practice build embeds the font and its license notice. Chinese text uses installed system fonts.

## 中文说明

白色飞机、门环和峡谷是听招的原创练习。晨光和暮色两幅山景，以及练习中的静态峡谷背景由 OpenAI 图像生成工具制作。飞机、门环、方向箭头和应用图标由代码绘制。封面使用 Windows 步骤单编辑器和置顶小窗的实际截图，读字结果来自 Windows 对内置示例的真实识别。三张可点击的画面来自内置练习。中英文步骤网页和无声 GIF 由程序实际导出，公开网页示例选用了较小的 JPEG 格式。操作演示由应用实际渲染，指针按脚本绘制，回答为预写示例。画面不含用户桌面或真实的 Skydive 对话。
