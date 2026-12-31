using System;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;

namespace CueReplay
{
    // Stay in the playback window. The GIF transport has its own settings and
    // playhead so Escape returns to exactly the selected range and source frame.
    internal sealed partial class Playback
    {
        internal bool OpenGifOnLoad;
        private readonly int[] limits={320,640,960};
        private readonly Button[] sizes=new Button[3];
        private int gifAt, gifEdge=1, gifSpeed=-1, gifShown=-1;
        private bool gifMode, gifArea, gifLoop=true, gifPlaying, gifSaving;
        private Slider gifSeek;
        private CheckBox skip;
        private GifClip gifClip;
        private CancellationTokenSource gifJob;

        private void SetupGif()
        {
            Bind("Gif","export",T("Export GIF","导出 GIF"),"G",ToggleGif);
            Bind("GifSave","export",T("Save GIF…","保存 GIF…"),"Ctrl+S",SaveGif);
            gifSeek=Item<Slider>("GifSeek");
            AutomationProperties.SetName(gifSeek,T("Preview GIF frame","预览动图帧"));
            gifSeek.ValueChanged+=delegate {
                if (!syncing && gifMode) { SeekGif((int)Math.Round(gifSeek.Value)); Refresh(); }
            };
            skip=Item<CheckBox>("Skip");
            skip.Content=T("Use every other frame","隔帧取样");
            skip.ToolTip=T("Keep both ends and the total duration.","保留首尾帧和总时长，减少动图帧数。");
            skip.Click+=delegate { if (gifMode && !gifSaving) PrepareGif(); };
            Label("Limit").Text=T("Max edge (px)","最长边 (px)");
            var group=Item<StackPanel>("Sizes");
            for (int i=0;i<limits.Length;++i)
            {
                int n=i;
                var btn=sizes[i]=UI.Button(limits[n].ToString(),"Plain",() => {
                    if (gifMode && !gifSaving && gifEdge!=n) { gifEdge=n; PrepareGif(); }
                });
                btn.Margin=new Thickness(1,0,1,0);
                btn.ToolTip=T("Limit the longest edge to ","动图最长边不超过 ")+limits[n]+T(" pixels"," 像素");
                AutomationProperties.SetName(btn,(string)btn.ToolTip);
                group.Children.Add(btn);
            }
            AutomationProperties.SetLiveSetting(Label("GifStatus"),AutomationLiveSetting.Polite);
        }

        private void ToggleGif()
        {
            if (closed) return;
            Run.Pause();
            timer.Stop();
            gifMode=!gifMode;
            UI.Visible(Item<StackPanel>("GifOptions"),gifMode);
            UI.Visible(Item<StackPanel>("Timeline"),!gifMode);
            UI.Visible(Btn("Gif"),!gifMode);
            UI.Visible(Btn("Keep"),!gifMode);
            UI.Visible(Btn("GifSave"),gifMode);
            Label("Heading").Text=gifMode ? T("GIF preview","动图预览") : T("Play frames","回放");
            Box.Title="CueReplay  ·  "+Label("Heading").Text;
            string back=gifMode ? T("Edit range","调整范围") : T("Back","返回");
            Btn("Back").Content=back;
            Btn("Back").ToolTip=back+"   Esc";
            AutomationProperties.SetName(Btn("Back"),back);
            if (gifMode)
            {
                if (gifSpeed<0) gifSpeed=OpenGifOnLoad && Run.Count<4 ? 0 : speed;
                gifArea=areaOnly;
                if (Run.Last-Run.First<2) skip.IsChecked=false;
                UI.Visible(Item<Border>("Position"),false);
                PrepareGif();
                sizes[gifEdge].Focus();
            }
            else
            {
                StopGif();
                UI.Visible(Label("Preparing"),false);
                UI.Visible(Item<Border>("Position"),true);
                Item<StackPanel>("Speeds").IsEnabled=Btn("Loop").IsEnabled=Btn("Toggle").IsEnabled=Btn("ZoomArea").IsEnabled=true;
                shown=-1;
                Refresh();
                Btn("Gif").Focus();
            }
        }

        private void StopGif()
        {
            if (gifJob!=null) { gifJob.Cancel(); gifJob=null; }
            gifClip=null;
            gifPlaying=gifSaving=false;
            gifAt=0; gifShown=-1;
            Item<Image>("View").Source=null;
        }

        // Decode and mask just one frame at a time on the window dispatcher.
        // Palette generation, resampling and compression stay off the UI thread.
        private void PrepareGif()
        {
            if (closed || !gifMode || gifSaving) return;
            StopGif();
            var owner=gifJob=new CancellationTokenSource();
            var token=owner.Token;
            var dispatcher=Box.Dispatcher;
            int first=Run.First,last=Run.Last,edge=limits[gifEdge];
            bool alternate=skip.IsChecked==true;
            Rect crop=gifArea?region:Rect.Empty;
            Label("Preparing").Text=T("Preparing preview…","正在生成预览…");
            Label("GifRange").Text="";
            GifMessage("");
            Refresh();
            Task.Run(delegate {
                GifClip finished=null;
                try
                {
                    finished=new GifClip(first,last,edge,alternate,crop,index=>
                        dispatcher.Invoke(() => {
                            token.ThrowIfCancellationRequested();
                            Label("Preparing").Text=T("Preparing frame ","正在处理第 ")+(index-first+1)+" / "+(last-first+1)+T(""," 帧");
                            return render(index,1280);
                        },DispatcherPriority.Background,token),token);
                }
                catch (OperationCanceledException) { }
                catch (Exception) { finished=null; }
                dispatcher.BeginInvoke(new Action(delegate {
                    owner.Dispose();
                    if (closed || gifJob!=owner) return;
                    gifJob=null;
                    gifClip=finished;
                    if (gifClip==null) GifFailed();
                    else GifReminder();
                    Refresh();
                }));
            });
        }

        private void GifFailed()
        {
            gifPlaying=false;
            gifClip=null;
            Item<Image>("View").Source=null;
            Label("Preparing").Text=T("Cannot preview this GIF. Try a smaller size.","无法预览动图，请减小尺寸再试。");
            GifMessage(T("No file created.","未生成文件。"));
        }

        private void GifReminder()
        {
            GifMessage(T("Check each frame for private details.","分享前请逐帧检查隐私。"));
        }

        private void GifMessage(string text)
        {
            Label("GifStatus").Text=text;
            Label("GifStatus").ToolTip=text;
        }

        private void SeekGif(int index)
        {
            if (gifClip==null || gifSaving) return;
            gifPlaying=false;
            gifAt=Math.Max(0,Math.Min(gifClip.Count-1,index));
        }

        private void AdvanceGif()
        {
            if (!gifPlaying || gifClip==null) return;
            if (gifAt+1<gifClip.Count) ++gifAt;
            else if (gifLoop) gifAt=0;
            else gifPlaying=false;
        }

        private void RefreshGif()
        {
            if (gifClip!=null && gifShown!=gifAt)
            {
                try
                {
                    Item<Image>("View").Source=gifClip.Preview(gifAt);
                    gifShown=gifAt;
                    // No on-image overlay. Even the lower-left corner must be
                    // reviewable before the user creates a shareable file.
                    Label("GifRange").Text=(gifAt+1).ToString("00")+" / "+gifClip.Count.ToString("00")+
                        "    "+stamp(gifClip.SourceIndex(gifAt));
                    syncing=true;
                    gifSeek.Maximum=gifClip.Count-1;
                    gifSeek.Value=gifAt;
                    syncing=false;
                }
                catch (Exception) { GifFailed(); }
            }
            bool ready=gifClip!=null;
            int rate=rates[gifSpeed];
            int length=ready?gifClip.Length(gifLoop):0;
            string duration=ready?(gifClip.Centiseconds(rate)/100d).ToString("0.00",CultureInfo.CurrentCulture):"";
            Label("Summary").Text=ready ? gifClip.Count+T(" frames"," 帧")+"    "+gifClip.Width+" × "+gifClip.Height+
                "    "+duration+T(" s"," 秒") : T("Sampled stills without sound","仅含采样画面，无声音");
            Label("Summary").Text+="      "+stamp(Run.First)+T(" to "," 至 ")+stamp(Run.Last);
            Label("Summary").ToolTip=Label("Summary").Text;
            Label("Size").Text=!ready?"":length>=1048576 ? (length/1048576d).ToString("0.00")+" MiB"
                : Math.Ceiling(length/1024d).ToString()+" KiB";
            Label("Size").ToolTip=ready?length.ToString("N0")+T(" bytes"," 字节"):"";
            UI.Visible(Label("Preparing"),!ready);
            Btn("Previous").IsEnabled=ready && !gifSaving && gifAt>0;
            Btn("Next").IsEnabled=ready && !gifSaving && gifAt<gifClip.Count-1;
            Btn("Toggle").IsEnabled=gifSeek.IsEnabled=ready && !gifSaving;
            Item<StackPanel>("Speeds").IsEnabled=Item<StackPanel>("Sizes").IsEnabled=Btn("Loop").IsEnabled=Btn("ZoomArea").IsEnabled=!gifSaving;
            skip.IsEnabled=Run.Last-Run.First>1 && !gifSaving;
            Btn("ZoomArea").Style=UI.Style(gifArea?"Active":"Plain");
            AutomationProperties.SetItemStatus(Btn("ZoomArea"),gifArea?T("On","开"):T("Off","关"));
            for (int i=0;i<sizes.Length;++i)
            {
                sizes[i].Style=UI.Style(i==gifEdge?"Active":"Plain");
                AutomationProperties.SetItemStatus(sizes[i],i==gifEdge?T("Selected","已选"):"");
            }
            bool retry=!ready && gifJob==null;
            var save=Btn("GifSave");
            save.IsEnabled=!gifSaving && (ready || retry);
            string title=retry ? T("Retry","重试") : T("Save GIF…","保存 GIF…");
            save.Content=title;
            save.ToolTip=title+"   Ctrl+S";
            Glyph.Set(save,retry?"cycle":"export");
            AutomationProperties.SetName(save,title);
            Transport(gifPlaying,gifLoop,gifSpeed,ready?gifClip.Delay(gifAt,rate)*10:250);
        }

        private async void SaveGif()
        {
            if (closed || gifSaving || !gifMode || gifJob!=null) return;
            if (gifClip==null) { PrepareGif(); return; }
            gifPlaying=false;
            gifSaving=true;
            var owner=gifJob=new CancellationTokenSource();
            var token=owner.Token;
            Refresh();
            try
            {
                var picker=new SaveFileDialog { Filter="GIF|*.gif", DefaultExt=".gif", OverwritePrompt=false,
                    RestoreDirectory=true, FileName="CueReplay-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+".gif" };
                if (picker.ShowDialog(Box)!=true || token.IsCancellationRequested) return;
                var path=picker.FileName;
                if (!string.Equals(Path.GetExtension(path),".gif",StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException();
                var clip=gifClip;
                int rate=rates[gifSpeed];
                bool loop=gifLoop;
                GifMessage(T("Saving… Esc cancels.","正在保存，按 Esc 取消。"));
                await Task.Run(()=>PngFile.WriteNew(path,clip.Encode(rate,loop,token),token),token);
                if (!token.IsCancellationRequested) GifMessage(T("GIF saved.","已保存 GIF 动图。"));
            }
            catch (PngFile.NameTaken)
            {
                if (!token.IsCancellationRequested) GifMessage(T("Choose a new name. That file exists.","已有同名文件，请换一个名字。"));
            }
            catch (Exception)
            {
                if (!token.IsCancellationRequested) GifMessage(T("Cannot save. Try another folder.","无法保存，请换一个目录。"));
            }
            finally
            {
                owner.Dispose();
                if (gifJob==owner) { gifJob=null; gifSaving=false; Refresh(); }
            }
        }
    }
}
