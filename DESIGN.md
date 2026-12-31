---
name: "CueReplay"
description: "Local frame review and spoken replies on Windows."
colors:
  amber: "#FFCC76"
  on-amber: "#281B08"
  danger: "#B83239"
  focus-ink: "#9CCAFF"
  paper: "#101720"
  chrome: "#18222F"
  field: "#0B111A"
  raised: "#253243"
  edge: "#425268"
  rule: "#2C3A4C"
  saved-step: "#80E0D5"
  saved-wash: "#19393D"
  saved-flag: "#73E1D3"
  harbor: "#F4F7FB"
  muted: "#C5CFDE"
  dim: "#A5B3C6"
  stage: "#070C12"
  daylight-paper: "#F1F5FA"
  daylight-chrome: "#FFFFFF"
  daylight-saved: "#006861"
  daylight-saved-wash: "#D5F3EF"
  daylight-harbor: "#152032"
  daylight-accent: "#864704"
  daylight-accent-border: "#BB6A0D"
  daylight-focus-ink: "#205FB1"
typography:
  web:
    fontFamily: "Outfit, Segoe UI, Microsoft YaHei UI"
    fontSize: "16px"
  web-title:
    fontFamily: "Outfit, Segoe UI, Microsoft YaHei UI"
    fontSize: "56px"
    fontWeight: 760
  title:
    fontFamily: "Segoe UI Variable Display, Segoe UI, Microsoft YaHei UI"
    fontSize: "22px"
    fontWeight: 600
  body:
    fontFamily: "Segoe UI Variable Text, Segoe UI, Microsoft YaHei UI"
    fontSize: "14px"
  label:
    fontFamily: "Segoe UI Variable Text, Segoe UI, Microsoft YaHei UI"
    fontSize: "13px"
  timestamp:
    fontFamily: "Cascadia Mono, Consolas, Segoe UI"
    fontSize: "13.5px"
rounded:
  button: "7px"
  note: "8px"
  shot: "11px"
  voice-bar: "15px"
spacing:
  shot-gap: "12px"
  narrow-gutter: "18px"
  gutter: "27px"
components:
  primary:
    backgroundColor: "{colors.amber}"
    textColor: "{colors.on-amber}"
    rounded: "{rounded.button}"
    padding: "6px 13px"
  control:
    backgroundColor: "{colors.raised}"
    textColor: "{colors.harbor}"
    rounded: "{rounded.button}"
    padding: "6px 13px"
  plain:
    textColor: "{colors.muted}"
    rounded: "{rounded.button}"
    padding: "4px 9px"
  stop:
    backgroundColor: "{colors.danger}"
    textColor: "#FFFFFF"
    rounded: "{rounded.button}"
  note:
    backgroundColor: "{colors.field}"
    textColor: "{colors.harbor}"
    rounded: "{rounded.note}"
    padding: "7px 12px"
---

# CueReplay for Windows

## Overview

Keep the footage easy to compare and the reply within reach. As the window grows, give the extra space to the frames. Keep the timeline and voice controls below.

- Match each frame letter to a marker on the timeline.
- Keep one reply in sync between the board and the 498-unit floating voice bar.

## Colors

Graphite is the default. Use the brushes in [Theme.xaml](src/UI/Theme.xaml) and the daylight overrides in [Appearance.cs](src/UI/Appearance.cs). The stage behind the images stays dark.

**The selection rule.** Fill the selected letter badge and its timeline marker with amber. Use `AccentBorder` around the selected frame. Tab moves a 2-unit `FocusInk` ring between badges. With B selected, tabbing to C leaves B highlighted.

## Typography

Use `Face` for controls and `Numbers` for timestamps and counts. Set reply text to 16 on the board and 15 in the bar. Read `px` as WPF device-independent units. Padding lists vertical then horizontal insets.

## Layout

Keep A, B and C in one row and preserve the aspect ratio of each image. [FitContents](src/UI/Replay.cs) narrows the gutters below 990 units of client width. Below 635 units of height, it trims the header and reply field. Below 555, it hides the ruler but keeps the sample strip.

## Shapes

Use the hand-drawn paths in `Glyph`. Buttons scale a 24-unit drawing to 17 units with round line caps. Use `Glyph.Icon` for a localized tooltip and automation name. Give secondary buttons muted labels and preserve the blue keyboard focus ring.

## Components
- **Command search.** Keep the magnifier within the header. Collapse the label below 904 units. Use short names and show only actions available in the current context. The shortcut label belongs beside the action.
- **Timeline.** Show the strip when editing more than three frames. Space samples by index and label them with recorded times. Hover to preview a sample. Drag to change the selected frame.
- **Playback.** Use white for the playhead and amber edges for the inclusive range. Show a bar for each transition, anchored to the later sample. Reserve amber for the largest eligible change. Supply a text action and a keyboard equivalent.
- **Compare.** Use one centered view for both frames. Keep the divider and timestamps at screen size while zooming. The left frame owns the displayed percentage. In blend mode the number controls opacity. Exports put timestamps outside the image and leave the draggable handle out.
- **Read text.** Keep the image visible above the language, correction field and explicit copy, replace and speech actions. The amber box marks a crop. A black mask is already baked into its pixels. Use the existing voice settings and retain the original reply until the user accepts.
- **Difference.** Use the same threshold on both surfaces. Amber shows differences. Masked areas remain black. Leave letterbox bars out of the comparison.
- **Mark and export.** Draw in export pixels. Amber, aqua and coral identify user marks. Covers are opaque black. Preview, copy and save the same flattened image. Each format keeps its own history.
- **Dialogs.** Keep the title and action row visible as the body scrolls. Separate the footer with a thin divider.
- **Voice.** Keep Read aloud beside the reply. Press Enter to start. The button says Play now while waiting for microphone release. During speech, it turns red and says Stop.
- **Find a change.** The amber outline marks the area to compare. Keep this reminder in the heading even when the toolbar hint no longer fits.
- **Step editor.** Keep the time next to each thumbnail. Number selected frames in reading order. Use mint for saved positions on the timeline, amber for the frame being edited and a visible focus ring for keyboard navigation. A time label and a number must still identify the frame without color.
- **Pinned guide.** Give the image the largest area. Keep the current step, note, previous and next buttons readable while the editor is hidden. Return focus to the same step on exit.
- **Text search.** Keep the region and language near Start. Group consecutive hits with their times, show progress during a scan and preserve the correction field when copying a result.
- **GIF preview.** Show the actual encoded result along with its frame count, dimensions, duration and byte size. Keep crop, timing and repeat controls outside the image.
- **Browser comparison.** Couple the two loupes to a single point. Put color values and comparison coverage outside the canvas used for saving.

## Do's and Don'ts
- Do check English and Simplified Chinese in both themes at normal and compact sizes.
- Don't use a search outline to hide private details. Only Mask paints opaque black over the same area in every frame, preview and PNG export.
