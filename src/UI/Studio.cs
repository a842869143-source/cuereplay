using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;

namespace CueReplay
{
    internal sealed partial class Studio
    {
        public readonly Window Main = UI.Load<Window>("Main.xaml");
        public readonly Window Bar = UI.Load<Window>("Bar.xaml");
        private readonly Preferences prefs;
        private readonly DispatcherTimer timer = new DispatcherTimer();
        private readonly Stopwatch clock = Stopwatch.StartNew();
        private readonly Reader reader = new Reader();
        private readonly TextBox answer, line;
        private readonly Button[] modes = new Button[4];
        private Timing timing = new Timing();
        private Shortcuts shortcuts;
        private MicProbe probe;
        private bool done, dialog, sync, closingBar, positioned;
        private int goal, generation;
        private string normal = "";
        private string popup = "";
        private long popupUntil;
        private Window alert, activeDialog;

        public Studio(Preferences settings)
        {
            prefs = settings;
            Appearance.Apply(prefs.LightTheme);
            Main.SourceInitialized += delegate { Appearance.Caption(Main, prefs.LightTheme); };
            On("Theme", SwitchTheme);
            Main.Icon = Find<Image>("Logo").Source = Find<Image>("BarLogo").Source = UI.Logo();
            UI.Fit(Main);
            answer = Find<TextBox>("Reply");
            line = Find<TextBox>("Line");
            answer.TextChanged += delegate { Mirror(answer, line); };
            line.TextChanged += delegate { Mirror(line, answer); };
            answer.PreviewKeyDown += Submit;
            line.PreviewKeyDown += Submit;
            Bar.PreviewKeyDown += delegate(object o, KeyEventArgs e)
            {
                if (e.Key == Key.Escape) { HideBar(); e.Handled = true; }
            };
            Bar.Closing += delegate(object o, System.ComponentModel.CancelEventArgs e)
            {
                if (!closingBar) { e.Cancel = true; HideBar(); }
            };
            Find<DockPanel>("Drag").MouseLeftButtonDown += delegate(object o, MouseButtonEventArgs e)
            {
                if (e.LeftButton == MouseButtonState.Pressed) Bar.DragMove();
            };
            On("Read", Speak); On("Say", Speak);
            On("Bar", () => ShowBar(true)); On("OpenBar", () => ShowBar(true));
            On("Expand", () => { HideBar(); ShowMain(); });
            On("Close", HideBar);
            On("Pin", TogglePin); On("BarPin", TogglePin);
            On("BarCancel", () => { if (timing.Waiting || reader.Speaking) StopVoice(); else ClearAnswer(); });
            On("CancelVoice", StopVoice); On("DeleteReply", ClearAnswer);
            On("Ask", () => Ask(false));
            On("AskLatin", () => Ask(true));
            On("Timer", ToggleTimer);
            On("Guide", ShowGuide);
            On("Settings", ShowSettings);
            On("Language", () =>
            {
                prefs.Chinese = !prefs.Chinese;
                latinQuestion = false;
                if (sample && (answer.Text == Cue(false) || answer.Text == Cue(true)))
                    answer.Text = Cue(prefs.Chinese);
                Language();
                if (!prefs.Save()) Message(T("Language changed for this run.", "本次已切换语言。"));
            });
            for (int k = 0; k < modes.Length; ++k)
            {
                int index = k;
                var button = UI.Button("", "Plain", () => { goal = index; ModeLabels(); HelpText(); });
                modes[k] = button;
                button.Margin = new Thickness(1, 0, 1, 0);
                Find<StackPanel>("Choices").Children.Add(button);
            }
            reader.Finished += ok => Main.Dispatcher.BeginInvoke(new Action(() =>
            {
                if (done || reader.Speaking || timing.Waiting) return;
                if (!ok) NoVoice();
                VoiceUi();
            }));
            Main.Closing += delegate(object o, System.ComponentModel.CancelEventArgs e) {
                if (!done && !closingSession && Main.IsVisible && steps.Dirty(cover) && !ConfirmStepExit())
                { e.Cancel=true; return; }
                Shutdown();
            };
            Find<Grid>("Root").SizeChanged += delegate { SizeStudio(); };
            Main.PreviewKeyDown += EditorKey;
            SetupReplay();
            InitializeIntake();
            SetupActions();
            Demo();
            Language();
        }

        private TControl Find<TControl>(string key) where TControl : class
        {
            return (TControl)(Main.FindName(key) ?? Bar.FindName(key));
        }
        private Button Btn(string name) { return Find<Button>(name); }
        private TextBlock Label(string name) { return Find<TextBlock>(name); }
        private void On(string name, Action call) { Btn(name).Click += delegate { call(); }; }
        private string T(string en, string zh) { return prefs.Text(en, zh); }
        private long Now { get { return clock.ElapsedMilliseconds; } }

        public void Start()
        {
            Main.SourceInitialized += delegate
            {
                shortcuts = new Shortcuts(new WindowInteropHelper(Main).Handle, Hotkey);
                Configure();
                timer.Interval = TimeSpan.FromMilliseconds(250);
                timer.Tick += delegate { Pulse(); };
                timer.Start();
            };
            SystemEvents.SessionSwitch += Switch;
            SystemEvents.PowerModeChanged += Power;
        }

        private void Switch(object sender, SessionSwitchEventArgs e)
        {
            if (e.Reason == SessionSwitchReason.SessionLock || e.Reason == SessionSwitchReason.RemoteDisconnect ||
                e.Reason == SessionSwitchReason.ConsoleDisconnect || e.Reason == SessionSwitchReason.SessionLogoff)
                Main.Dispatcher.BeginInvoke(new Action(Lock));
        }

        private void Power(object sender, PowerModeChangedEventArgs e)
        {
            if (e.Mode == PowerModes.Suspend) Main.Dispatcher.BeginInvoke(new Action(Lock));
        }

        private bool closingSession;

        private void Lock()
        {
            if (done) return;
            closingSession = true;
            try
            {
                if (nestedExport != null) nestedExport.Close();
                if (activeDialog != null) activeDialog.Close();
            }
            finally { closingSession = false; }
            StopCapture();
            StopVoice();
            HideBar();
            EndAlert();
            timing = new Timing();
            if (!prefs.Monitor) timing.Observe(Mic.Disabled, Now, prefs.Seconds);
            Clear();
            Message(T("Session interrupted. Cleared the board.", "会话已中断，复盘板已清空。"));
        }

        private void Shutdown()
        {
            if (done) return;
            done = true;
            steps.Clear();
            timer.Stop();
            SystemEvents.SessionSwitch -= Switch;
            SystemEvents.PowerModeChanged -= Power;
            if (shortcuts != null) shortcuts.Dispose();
            if (probe != null) probe.Dispose();
            StopCapture();
            Unpin();
            reader.Dispose();
            closingBar = true;
            Bar.Close();
            EndAlert();
        }

        private void Configure()
        {
            generation++;
            if (probe != null) { probe.Dispose(); probe = null; }
            int expected = generation;
            timing = new Timing();
            if (prefs.Monitor)
                probe = new MicProbe(signal =>
                {
                    if (Main.Dispatcher.HasShutdownStarted) return;
                    long at = Now;
                    Main.Dispatcher.BeginInvoke(new Action(() =>
                    {
                        if (done || expected != generation) return;
                        timing.Observe(signal, at, prefs.Seconds);
                        CheckHeldReply();
                        VoiceUi();
                        SignalUi();
                    }));
                });
            else timing.Observe(Mic.Disabled, Now, prefs.Seconds);
            Language();
            if (shortcuts != null)
            {
                var taken = shortcuts.Set(prefs.Hotkey);
                if (taken.Count > 0) Message(T("Shortcut busy. Change in Settings. ", "快捷键被占用，可在设置里更换。") +
                    string.Join(", ", taken.Select(i => prefs.Chord(i))), 14000);
            }
            HelpText();
        }

        private void SwitchTheme()
        {
            SetTheme(!prefs.LightTheme);
            if (!prefs.Save()) Message(T("Appearance changed for this run.", "本次已切换外观。"));
        }

        private void SetTheme(bool light)
        {
            prefs.LightTheme = light;
            Appearance.Apply(prefs.LightTheme);
            Appearance.Caption(Main, prefs.LightTheme);
            ThemeLabel();
            SignalUi();
            RefreshMarks();
            Ticks();
            Status();
        }

        private void ThemeLabel()
        {
            Glyph.Icon(Btn("Theme"), prefs.LightTheme ? "moon" : "sun",
                prefs.LightTheme ? T("Use dark theme", "切换到深色") : T("Use light theme", "切换到浅色"));
        }

        private void Language()
        {
            Main.Title = T("CueReplay  ·  Voice & replay for Skydive", "听招 CueReplay  ·  Skydive 朗读与复盘");
            Btn("Language").Content = T("中文", "English");
            ThemeLabel();
            Glyph.Icon(Btn("Settings"), "settings", T("Settings", "设置"));
            Glyph.Icon(Btn("Guide"), "help", T("Using CueReplay  ·  F1", "使用方法  ·  F1"));
            Glyph.Set(Btn("Timer"), "clock");
            Glyph.Set(Btn("Ask"), "copy");
            Glyph.Set(Btn("Pin"), "pin");
            Glyph.Set(Btn("BarPin"), "pin");
            Glyph.Set(Btn("Bar"), "bar");
            Glyph.Set(Btn("OpenBar"), "bar");
            Glyph.Set(Btn("Import"), "folder");
            Glyph.Set(Btn("Card"), "annotate");
            Glyph.Set(Btn("Paste"), "paste");
            Glyph.Set(Btn("Commands"), "search");
            Label("CommandText").Text = T("Find an action", "查找操作");
            Btn("Commands").ToolTip = T("Find an action   Ctrl+K", "查找操作   Ctrl+K");
            AutomationProperties.SetName(Btn("Commands"), Label("CommandText").Text);
            AutomationProperties.SetAcceleratorKey(Btn("Commands"),"Ctrl+K");
            Glyph.Set(Btn("Focus"), "expand");
            Glyph.Set(Btn("Return"), "back");
            Glyph.Set(Btn("Edit"), "mask");
            Glyph.Set(Btn("Undo"), "undo");
            Glyph.Set(Btn("Alternative"), "cycle");
            Label("ModesLabel").Text = T("Ask", "提问");
            Btn("Timer").ToolTip = T("Manual reminder only. Does not control Skydive.", "只设置本地提醒，不会控制 Skydive。");
            Btn("Ask").Content = T("Copy for Skydive", "复制给 Skydive");
            Btn("AskLatin").Content = "复制英文提问 · 中文回答";
            Label("AnswerLabel").Text = T("Answer", "回答");
            UI.Visible(Btn("AskLatin"), prefs.Chinese);
            Glyph.Icon(Btn("DeleteReply"), "close", T("Clear reply", "清空回答"));
            Btn("Bar").Content = T("Voice bar", "悬浮朗读条");
            Btn("Bar").ToolTip = prefs.Chord(0);
            Btn("OpenBar").Content = T("Show voice bar", "打开悬浮朗读条");
            Glyph.Icon(Btn("Expand"), "panel", T("Open board", "打开复盘板"));
            Glyph.Icon(Btn("Close"), "close", T("Hide bar  ·  Esc", "隐藏朗读条  ·  Esc"));
            AutomationProperties.SetName(Btn("Close"), T("Hide voice bar", "隐藏朗读条"));
            Label("Placeholder").Text = T("Answer · Type or paste a line, then press Enter", "回答 · 在这里输入或粘贴一句话，按 Enter 朗读");
            Label("BarHint").Text = T("Answer · Enter to speak", "回答 · 按 Enter 朗读");
            AutomationProperties.SetName(answer, T("CueReplay answer", "CueReplay 回答"));
            AutomationProperties.SetName(line, T("CueReplay answer", "CueReplay 回答"));
            Btn("CancelVoice").Content = T("Cancel", "取消等待");
            popupUntil = 0;
            ReplayLabels();
            ModeLabels();
            HelpText();
            VoiceUi();
            SignalUi();
            SizeStudio();
        }

        private void ModeLabels()
        {
            Btn("Ask").ToolTip = Prompts.Question(goal, board.Picks.Length, prefs.Chinese);
            Btn("AskLatin").ToolTip = Prompts.Question(goal, board.Picks.Length, true, true);
            for (int i = 0; i < modes.Length; ++i)
            {
                modes[i].Content = prefs.Chinese ? Prompts.Chinese[i] : Prompts.English[i];
                modes[i].Style = UI.Style(i == goal ? "SelectedMode" : "Plain");
                AutomationProperties.SetItemStatus(modes[i], i == goal ? T("Selected", "已选") : "");
                modes[i].ToolTip = Prompts.Question(i, board.Picks.Length, prefs.Chinese);
            }
        }

        private void EditorKey(object sender, KeyEventArgs e)
        {
            if (e.IsRepeat && (e.Key == Key.Escape || e.Key == Key.F1)) { e.Handled=true; return; }
            if (shots.Any(s => s.Drawing))
            {
                if (e.Key == Key.Escape) foreach (var shot in shots) shot.CancelDrawing();
                e.Handled = true;
                return;
            }
            if (e.Key == Key.F1) { e.Handled = true; ShowGuide(); return; }
            if (e.Key == Key.Escape && (focus || masking || finding || expanded >= 0))
            {
                e.Handled = true;
                ReturnToEdit();
            }
        }

        private void Hotkey(int index)
        {
            if (done || dialog || !Main.IsEnabled) return;
            if (index == 0) ShowBar(true);
            if (index == 1) { if (capture != null) Freeze(true); else ShowMain(); }
            if (index == 2)
            {
                if (timing.Waiting || reader.Speaking) StopVoice();
                else { ShowBar(false); Speak(); }
            }
        }

        private void ShowMain()
        {
            if (Main.WindowState == WindowState.Minimized) Main.WindowState = WindowState.Normal;
            Main.Show();
            Main.Activate();
        }

        private void ShowBar(bool edit)
        {
            if (edit) Unpin();
            if (!positioned || !SystemParameters.WorkArea.IntersectsWith(
                new Rect(Bar.Left, Bar.Top, Math.Max(Bar.Width, 50), 80)))
            {
                Bar.Left = SystemParameters.WorkArea.Right - Bar.Width - 18;
                Bar.Top = SystemParameters.WorkArea.Top + 40;
                positioned = true;
            }
            if (!Bar.IsVisible) Bar.Show();
            if (edit)
            {
                Bar.Activate();
                line.Focus();
                Keyboard.Focus(line);
                line.SelectAll();
            }
        }

        private void HideBar() { Bar.Hide(); }

        private void Mirror(TextBox from, TextBox to)
        {
            if (sync) return;
            sync = true;
            try
            {
                if (timing.Waiting || reader.Speaking) StopVoice();
                Unpin();
                if (from.Text != to.Text) to.Text = from.Text;
                popupUntil = 0;
                VoiceUi();
                if (sample) HelpText();
            }
            finally { sync = false; }
        }

        private void Submit(object sender, KeyEventArgs args)
        {
            if (args.Key == Key.Enter && Keyboard.Modifiers == ModifierKeys.None && !args.IsRepeat)
            {
                args.Handled = true;
                if (!timing.Waiting && !reader.Speaking) Speak();
            }
        }

        private void ClearAnswer()
        {
            Unpin();
            StopVoice();
            // Disable the undo buffer across a clear or a board change.
            answer.IsUndoEnabled = line.IsUndoEnabled = false;
            answer.Clear();
            line.Clear();
            answer.IsUndoEnabled = line.IsUndoEnabled = true;
        }

        private void Speak()
        {
            if (reader.Speaking) { StopVoice(); return; }
            if (Reader.Plain(answer.Text).Length == 0)
            {
                Message(T("Add a short answer first.", "请先填入一句回答。"));
                return;
            }
            popupUntil = 0;
            if (timing.Waiting) { timing.Cancel(); Play(); }
            else if (timing.NeedHold(prefs.Wait && prefs.Monitor))
            {
                timing.Hold(Now);
                VoiceUi();
            }
            else Play();
        }

        private void Play()
        {
            try { reader.Say(answer.Text, prefs.Voice, prefs.Rate); }
            catch (Exception) { NoVoice(); }
            VoiceUi();
        }

        private void NoVoice()
        {
            Message(T("No usable voice. Check Windows speech and audio output.", "无法朗读，请检查 Windows 语音和音频输出。"), 9000);
        }

        private void StopVoice()
        {
            timing.Cancel();
            reader.Stop();
            VoiceUi();
        }

        private void VoiceUi()
        {
            bool speaking = reader.Speaking;
            bool wait = timing.Waiting;
            string label = speaking ? T("Stop", "停止朗读") : wait ? T("Play now", "立即播放") : T("Read aloud", "朗读");
            Glyph.Set(Btn("Read"), speaking ? "stop" : "say");
            Glyph.Set(Btn("Say"), speaking ? "stop" : "say");
            Btn("Read").Content = label;
            Btn("Say").Content = !speaking && !wait ? T("Read", "朗读") : label;
            Btn("Read").Style = Btn("Say").Style = UI.Style(speaking ? "Stop" : "Primary");
            Btn("BarCancel").Content = speaking || wait ? T("Cancel", "取消") : T("Clear", "清空");
            UI.Visible(Btn("CancelVoice"), wait);
            bool empty = string.IsNullOrWhiteSpace(answer.Text);
            UI.Visible(Label("Placeholder"), answer.Text.Length == 0);
            UI.Visible(Label("BarHint"), answer.Text.Length == 0);
            Btn("Read").IsEnabled = Btn("Say").IsEnabled = !empty;
            UI.Visible(Btn("DeleteReply"), !empty);
            PinUi();
            Status();
        }

        private void Status()
        {
            bool help = Now < popupUntil;
            string status = help ? popup : normal;
            string shortText = help ? popup : T("Enter to read. Esc hides this bar.", "Enter 朗读，Esc 隐藏朗读条。");
            if (reader.Speaking) status = shortText = T("Speaking locally. Press Stop to cut it short.", "正在本机朗读，可随时停止。");
            if (timing.Waiting)
                status = shortText = timing.UnknownWhileWaiting
                    ? T("Mic status unknown. Play now or cancel.", "用麦状态不明，可立即播放或取消。")
                    : T("Waiting for mic release. Auto-play expires in 30 s.", "等待释放麦克风，30 秒后取消自动播放。");
            var notice = Label("Notice");
            notice.Text = status;
            notice.ToolTip = status;
            notice.Foreground = UI.Brush(help || timing.Waiting || reader.Speaking ? "Accent" : "Dim");
            Label("BarStatus").Foreground = notice.Foreground;
            Label("BarStatus").Text = shortText;
            Label("BarStatus").ToolTip = shortText;
        }

        private void Message(string message, int ms = 6000)
        {
            popup = message;
            popupUntil = Now + ms;
            Status();
        }
    }
}
