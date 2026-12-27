# Artwork and typography

[Back to CueReplay](../README.md) · [中文主页](../README.zh-CN.md) · [Play the exercise](https://a842869143-source.github.io/cuereplay/)

The white jet, closing gate and canyon make up the original practice flight. The Windows app and the browser exercise share a [static canyon backdrop](art/canyon.jpg) created for CueReplay with OpenAI image generation. [Windows drawing code](../src/Replay/Practice.cs) and the [browser canvas](play.js) draw the jet, gate, arrows and status indicators. The sample answers are written in advance. No user screenshots or recordings appear in the examples.

The two alpine illustrations in [art](art) were created for this project with OpenAI image generation. The Windows [app icon](../tools/Icon.cs) is drawn in code. The cover wordmark, waveform, typography and download graphics are laid out separately by [the poster script](../tools/posters.cjs). The title artwork is illustrative. The screenshots and walkthroughs show the Windows interface.

The [walkthrough](../tests/Walkthrough.cs) steps through the real WPF controls with practice frames and adds a scripted pointer to the renders. It does not operate a real mouse. To reproduce the GIFs on Windows, run `.\build.ps1 -Test` followed by `.\tools\walkthrough.ps1` with FFmpeg on PATH. To render the GitHub covers and buttons, use `node tools/posters.cjs` with Chrome, Playwright and FFmpeg available.

## Fonts

| Typeface | Used for | License |
| --- | --- | --- |
| [Outfit](https://github.com/Outfitio/Outfit-Fonts) | Wordmark, Latin headings and interface | [SIL Open Font License 1.1](type/Outfit-OFL.txt) |

The [Latin font file](https://fonts.gstatic.com/s/outfit/v15/QGYvz_MVcBeNP4NJtEtq.woff2) comes from Google Fonts. The browser loads a copy from this project. The single-file practice build embeds the font and its license notice. Chinese text uses installed system fonts.

## 中文说明

白色飞机、门环和峡谷是听招的原创练习。封面插画和练习中的静态峡谷背景使用 OpenAI 图像生成工具制作。飞机、门环、方向箭头、应用图标由代码绘制，封面标志、声波和文字另行排版。Windows 演示由应用实际渲染，指针按脚本绘制，使用内置示例和预写回答。画面不含用户桌面或真实的 Skydive 对话。
