using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace CueReplay
{
    internal sealed partial class Studio
    {
        internal void CheckWordSearch()
        {
            var index = new WordIndex(8);
            foreach (string text in new[]{"Gate\n 03","Gate\n 03","","Gate\n 03",null,"Gate\n 03","向 左  移 动","ＧＡＴＥ 04"})
                index.Add(text);
            Checks.Is(index.Count==5 && index.Matches==6 && index[0].First==0 && index[0].Last==1 &&
                index.Done==8 && index.Errors==1,"OCR groups exact adjacent copies, not gaps or failed reads");
            index.Filter("gAtE   03");
            Checks.Is(index.Count==3 && index.Matches==4 && index.Row(2)<0 && index.Step(0,1)==1 &&
                index.Step(1,1)==3 && index.Step(5,1)==0 && index.Step(0,-1)==5,"OCR text filter crosses lines, repeated samples and gaps in both directions");
            index.Filter("向左");
            Checks.Is(index.Count==1 && index[0].First==6,"OCR filter accepts spaced CJK words");
            index.Filter("gate");
            Checks.Is(index.Matches==5 && index.Row(7)==3,"OCR search folds full-width text");
            index.Filter("missing");
            Checks.Is(index.Count==0 && index.Step(-1,1)==-1,"no match leaves no jump target");
            bool capped=false;
            try { new WordIndex(Ring.MaximumFrames+1); }
            catch (ArgumentOutOfRangeException) { capped=true; }
            Checks.Is(capped,"frame search respects the sample bound");

            var prior=SynchronizationContext.Current;
            SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());
            try
            {
                string[] tags={"en-US","zh-Hans-CN"};
                using (var empty=CreateWordSearch(new string[0]))
                {
                    Checks.Is(!((Button)empty.Box.FindName("Scan")).IsEnabled && empty.Current==null &&
                        !((Button)empty.Box.FindName("Copy")).IsEnabled,"no OCR languages leaves scan and copy unavailable");
                }
                CheckWordLayout(tags);
                var previous=(int[])board.Picks.Clone();
                var reply=answer.Text;
                cover.Add(new Rect(0,0,.2,.3));
                region=new Rect(.03,.03,.22,.31);
                using (var search=CreateWordSearch(tags))
                {
                    var box=search.Box;
                    var scope=(ComboBox)box.FindName("Scope");
                    var query=(TextBox)box.FindName("Query");
                    var copy=(Button)box.FindName("Copy");
                    var keep=(Button)box.FindName("Keep");
                    var result=(TextBox)box.FindName("Result");
                    var rows=(ListBox)box.FindName("Rows");
                    var timeline=(System.Windows.Controls.Primitives.UniformGrid)box.FindName("Timeline");
                    Func<int,string> hint=i=>(string)((Grid)timeline.Children[i]).ToolTip;
                    var preview=(Image)box.FindName("View");
                    var scan=(Button)box.FindName("Scan");
                    int reads=0;
                    bool safe=true;
                    string copied="";
                    search.CopyText=t=>copied=t;
                    search.Recognize=(image,bounds,tag,token)=>{
                        safe &= image.IsFrozen && Checks.Black(image,40,35) && tag=="en-US" &&
                            bounds==FrameText.Bounds(region,image.PixelWidth,image.PixelHeight);
                        int at=reads++;
                        if (at==6) throw new InvalidOperationException();
                        return Task.FromResult(at==3 || at==4 ? "Gate missed" : at==11 ? "Missed left" : "Gate");
                    };
                    Checks.Is(search.Current==null && scope.SelectedIndex==2 && Checks.Black((BitmapSource)preview.Source,40,35),
                        "OCR waits for a click, starts at the current yellow box and previews masked pixels");
                    query.Text="missed";
                    ClickOn(scan);
                    Finish(search.Current);
                    Checks.Is(reads==13 && safe && search.Index.Errors==1 && search.Index.Matches==3 && rows.Items.Count==2 &&
                        result.Text=="Gate missed","each sample scanned once, masked before OCR, failures isolated");
                    Checks.Is(hint(6).Contains(T("Unreadable","无法读取")) && hint(5).Contains(T("No match","无匹配文字")),
                        "the OCR timeline distinguishes a failed read from a nonmatching frame");
                    var entry=(Grid)((ListBoxItem)rows.Items[0]).Content;
                    var thumbnail=((ImageBrush)((Border)entry.Children[2]).Background).ImageSource;
                    Checks.Is(Checks.Black((BitmapSource)thumbnail,9,8),"search thumbnails use the same black covers");
                    result.Select(5,6);
                    ClickOn(copy);
                    Checks.Is(copied=="missed" && board.Picks.SequenceEqual(previous) && answer.Text==reply,
                        "explicit copy sends only the selected passage and never changes reply or picks");
                    ClickOn((Button)box.FindName("Next"));
                    Checks.Is(rows.SelectedIndex==0 && ((TextBlock)box.FindName("Stamp")).Text==board.Stamp(4),
                        "a repeated hit can be visited without expanding its row");
                    ClickOn((Button)box.FindName("Next"));
                    Checks.Is(rows.SelectedIndex==1 && result.Text=="Missed left","next match crosses the gap to the exact sample");
                    query.Text="gone";
                    Checks.Is(!keep.IsEnabled && !copy.IsEnabled && result.Text=="" && search.Index.Matches==0,
                        "a new filter cannot navigate or copy a stale hit");
                    query.Clear();
                    scope.SelectedIndex=1;
                    Checks.Is(rows.Items.Count==0 && !keep.IsEnabled && result.Text=="" && search.Index.Done==0 && reads==13,
                        "changing OCR scope invalidates results without starting a scan");
                    Checks.Is(search.Index.Errors==0 && hint(6).Contains(T("Not scanned","未扫描")),
                        "changing OCR scope clears failure markers");
                    search.Recognize=(image,bounds,tag,token)=>{ throw new InvalidOperationException(); };
                    query.Text="left";
                    ClickOn(scan);
                    Finish(search.Current);
                    Checks.Is(search.Index.Errors==search.Index.Capacity && !keep.IsEnabled && !copy.IsEnabled &&
                        ((TextBlock)box.FindName("Empty")).Text.Contains(T("Could not read","无法读取")),
                        "if every read fails, a text filter cannot turn failures into a no-match report");
                    query.Clear();
                    var delayed=new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
                    CancellationToken requested=CancellationToken.None;
                    search.Recognize=(image,bounds,tag,token)=>{
                        requested=token;
                        return delayed.Task;
                    };
                    ClickOn(scan);
                    ((ComboBox)box.FindName("Language")).SelectedIndex=1;
                    delayed.SetResult("stale text");
                    Finish(search.Current);
                    Checks.Is(requested.IsCancellationRequested && rows.Items.Count==0 && !keep.IsEnabled && scan.IsEnabled,
                        "a language change cancels work and ignores late OCR results");
                    var last=new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
                    int n=0;
                    search.Recognize=(image,bounds,tag,token)=>++n==1 ? Task.FromResult("left") : last.Task;
                    ClickOn(scan);
                    WaitForWordProgress(search);
                    query.Text="left";
                    Checks.Is(search.Index.Matches==1 && result.Text=="left","filter works before the last OCR result arrives");
                    ClickOn(scan);
                    last.SetResult("late");
                    Finish(search.Current);
                    Checks.Is(search.Index.Done==1 && result.Text=="left" && keep.IsEnabled,"stop retains only finished frames");
                    search.Dispose();
                    Checks.Is(search.Index.Done==0 && search.Index.Query=="" && preview.Source==null && query.Text=="" &&
                        result.Text=="" && rows.Items.Count==0,"closing clears query, OCR results, preview and index");
                }
                ApplyWordFrame(board,10);
                Checks.Is(board.Picks[board.Selected]==10 && CanRestorePicks && cover.Count==1 && answer.Text==reply,
                    "jump targets the exact source sample without changing reply or masks");
                ToggleArea();
                Checks.Is(board.Picks.SequenceEqual(previous) && cover.Count==1,"undo restores frame picks after a text jump");
                Demo();
            }
            finally { SynchronizationContext.SetSynchronizationContext(prior); }
        }

        private void CheckWordLayout(string[] tags)
        {
            bool chinese=prefs.Chinese;
            bool light=prefs.LightTheme;
            try
            {
                foreach (bool zh in new[]{false,true})
                {
                    prefs.Chinese=zh;
                    Appearance.Apply(zh);
                    using (var search=CreateWordSearch(tags))
                    {
                        var page=(FrameworkElement)search.Box.Content;
                        page.Measure(new Size(704,390));
                        page.Arrange(new Rect(0,0,704,390));
                        page.UpdateLayout();
                        string clipped="";
                        foreach (string key in new[]{"Back","Language","Scope","Scan","Query","Copy","Keep","Heading","Previous","Next","Result"})
                        {
                            var item=(FrameworkElement)search.Box.FindName(key);
                            var p=item.TranslatePoint(new Point(),page);
                            bool fits=p.X>=0 && p.X+item.ActualWidth<=705 && p.Y>=0 && p.Y+item.ActualHeight<=391 && item.ActualWidth>=24;
                            var button=item as Button;
                            if (button!=null)
                            {
                                var label=(ContentPresenter)button.Template.FindName("Label",button);
                                var content=(FrameworkElement)VisualTreeHelper.GetParent(label);
                                fits &= content.ActualWidth+content.Margin.Left+content.Margin.Right <= item.ActualWidth+1;
                            }
                            if (!fits) clipped+=" "+key;
                        }
                        Checks.Is(clipped=="", (zh ? "small Chinese OCR timeline in daylight" : "small English OCR timeline in graphite")+clipped);
                    }
                }
            }
            finally { prefs.Chinese=chinese; Appearance.Apply(light); }
        }

        private static void WaitForWordProgress(WordSearch search)
        {
            var loop=new DispatcherFrame();
            var deadline=DateTime.UtcNow.AddSeconds(6);
            var timer=new DispatcherTimer { Interval=TimeSpan.FromMilliseconds(10) };
            timer.Tick+=delegate { if (search.Index.Done>0 || DateTime.UtcNow>deadline) loop.Continue=false; };
            try { timer.Start(); Dispatcher.PushFrame(loop); }
            finally { timer.Stop(); }
            if (search.Index.Done==0) throw new TimeoutException("OCR progress");
        }

        internal void TestWordWindow()
        {
            using (var search=CreateWordSearch(new[]{"en-US"}))
            {
                Offscreen(search.Box);
                int at=0;
                search.Recognize=(image,bounds,tag,token)=>Task.FromResult(at++==3 ? "found" : "");
                search.Box.Loaded+=delegate
                {
                    ClickOn((Button)search.Box.FindName("Scan"));
                    Finish(search.Current);
                    ClickOn((Button)search.Box.FindName("Keep"));
                };
                var original=board;
                if (Modal(search.Box)) ApplyWordFrame(original,search.Accepted);
                Checks.Is(board.Picks[board.Selected]==3 && search.Accepted==3 && search.Index.Done==0,
                    "off-screen OCR window returns the selected hit and drops the transcript");
            }
            using (var search=CreateWordSearch(new[]{"en-US"}))
            {
                Offscreen(search.Box);
                var delayed=new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
                search.Recognize=(image,bounds,tag,token)=>delayed.Task;
                search.Box.Loaded+=delegate
                {
                    ClickOn((Button)search.Box.FindName("Scan"));
                    Lock();
                };
                Checks.Is(!Modal(search.Box) && board.Empty && answer.Text=="" && search.Accepted==-1,
                    "lock closes the search window without applying a result");
                delayed.SetResult("late");
                Finish(search.Current);
                Checks.Is(search.Index.Done==0 && ((Image)search.Box.FindName("View")).Source==null,
                    "late OCR after lock cannot repopulate results");
            }
            Demo();
        }

        internal void ProbeWordSearch()
        {
            if (!FrameText.Languages().Any(t=>t.StartsWith("en-",StringComparison.OrdinalIgnoreCase))) return;
            Directory.CreateDirectory("build/screens");
            var prior=SynchronizationContext.Current;
            SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());
            try
            {
                foreach (bool zh in new[]{false,true})
                {
                    prefs.Chinese=zh;
                    using(var search=CreateWordSearch())
                    {
                        var box=search.Box;
                        ((TextBox)box.FindName("Query")).Text="Gate";
                        ClickOn((Button)box.FindName("Scan"));
                        Finish(search.Current);
                        Checks.Is(search.Index.Done==board.Frames.Length && search.Index.Matches>0 && search.Index.Errors==0,
                            "Windows OCR scans the masked practice sequence and finds Gate");
                        ((ListBox)box.FindName("Rows")).SelectedIndex=search.Index.Count-1;
                        string path="build/screens/words-"+(zh ? "zh" : "en")+".png";
                        Snapshot(box,path,1060,672,1);
                        Appearance.Apply(true);
                        try
                        {
                            var page=(FrameworkElement)box.Content;
                            page.Measure(new Size(704,390));
                            page.Arrange(new Rect(0,0,704,390));
                            page.UpdateLayout();
                            Snapshot(box,path.Replace(".png","-small.png"),704,390,1.5);
                        }
                        finally { Appearance.Apply(prefs.LightTheme); }
                    }
                }
                region=new Rect(705/960.0,185/540.0,224/960.0,49/540.0);
                foreach (bool hide in new[]{false,true})
                {
                    if (hide) cover.Add(region);
                    using(var search=CreateWordSearch())
                    {
                        ((TextBox)search.Box.FindName("Query")).Text="missed";
                        ClickOn((Button)search.Box.FindName("Scan"));
                        Finish(search.Current);
                        Checks.Is(search.Index.Done==13 && search.Index.Errors==0 &&
                            (hide ? search.Index.Matches==0 : search.Index.Row(12)>=0),
                            hide ? "covered labels stay out of OCR timeline" : "marked region finds the missed gate at frame 13");
                    }
                }
            }
            finally
            {
                region=Rect.Empty;
                cover.Reset();
                SynchronizationContext.SetSynchronizationContext(prior);
            }
        }
    }
}
