using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace CueReplay
{
    internal sealed partial class Studio
    {
        internal void CheckGuideSteps()
        {
            Demo();
            var initial = (int[])board.Picks.Clone();
            var t = new StepBook();
            Checks.Is(t.Add(-1,13)==-1 && t.Add(13,13)==-1 && t.Count==0,"reject invalid bookmarks");
            for (int i=0;i<12;i++) t.Add(i,13);
            Checks.Is(t.Count==12 && t.Add(8,13)==8 && t.Add(12,13)<0 && !t.AddPicks(board),
                "bookmark order and duplicate handling respect a bounded 12-step export");
            t[7].Note="turn";
            var erased=t.Remove(7);
            Checks.Is(t.Restore(erased,7) && t[7].Note=="turn" && !t.Restore(erased,7),
                "restore a removed note once");
            Checks.Is(!t.Move(-1,2) && !t.Move(0,12) && t.Move(7,0) && t[0].Index==7 && t[0].Note=="turn",
                "move the picture and its note together");
            t.Clear();
            Checks.Is(t.Count==0 && !t.Dirty(cover),"clearing a board discards all step references");
            t.Title="Empty";
            Checks.Is(!t.Dirty(cover),"an empty list never prompts for an impossible save");
            for (int i=0; i<board.Frames.Length; ++i)
            {
                RevealFrame(i);
                Checks.Is(board.Picks[board.Selected]==i && board.Picks[0]<board.Picks[1] && board.Picks[1]<board.Picks[2],
                    "navigate directly to frame "+(i+1));
                if (CanRestorePicks) ToggleArea();
            }
            Checks.Is(board.Picks.SequenceEqual(initial),"undo step navigation restores displayed frames");
            Demo();
            var preview=new StepWindow(prefs,board,cover,steps,board.Picks[1],()=>true);
            Checks.Is(preview.Preview && preview.Book.Count==3 && steps.Count==0,"step guide previews the board without bookmarking it");
            ClickOn((Button)preview.Box.FindName("Browse"));
            var grid=(Panel)preview.Box.FindName("PickFrames");
            ClickOn((Button)grid.Children[2]);
            ClickOn((Button)preview.Box.FindName("PickCancel"));
            Checks.Is(preview.Preview && preview.Book.Count==3 && steps.Count==0 && grid.Children.Count==0,
                "cancelling new picks preserves the preview and releases its thumbnails");
            var blank=new StepWindow(prefs,board,cover,steps,0,()=>true);
            ClickOn((Button)blank.Box.FindName("Browse"));
            ClickOn((Button)blank.Box.FindName("PickReset"));
            var all=(Panel)blank.Box.FindName("PickFrames");
            ClickOn((Button)all.Children[3]);
            ClickOn((Button)all.Children[0]);
            ClickOn((Button)blank.Box.FindName("PickApply"));
            Checks.Is(!blank.Preview && blank.Book.Count==2 && blank.Book[0].Index==3 && blank.Book[1].Index==0,
                "starting from scratch allows a custom first step and discards unconfirmed defaults");
            blank.Box.Close();
            preview.Box.Close();
            Checks.Is(steps.Count==0 && !NeedsReplaceConfirmation,"dismissing the preview does not dirty the example");
            Bookmark(1);
            int source=board.Picks[1];
            MoveTo(source+1);
            Checks.Is(steps.Count==1 && steps[0].Index==source && NeedsReplaceConfirmation,"bookmarks reference original sample indices after moving B");
            cover.Add(new Rect(0,0,.30,.30));
            PaintFrames();
            answer.Text="Private answer 33091";
            var edit=new StepWindow(prefs,board,cover,steps,source,()=>true);
            var list=(ListBox)edit.Box.FindName("List");
            var title=(TextBox)edit.Box.FindName("TitleText");
            var note=(TextBox)edit.Box.FindName("Note");
            var photo=(Image)edit.Box.FindName("Photo");
            Func<string,Button> button = key=>(Button)edit.Box.FindName(key);
            Checks.Is(Checks.Black((BitmapSource)photo.Source,25,25),"late mask applies to an earlier bookmark");
            title.Text="Check %PAGES% <header> & notes";
            note.Text="turn 1 <img src=x> %TITLE%";
            ClickOn(button("Add"));
            Checks.Is(steps.Count==4 && steps[1].Index==0 && steps[3].Index==12 && note.Text=="",
                "append only displayed frames not already listed");
            note.Text="new step";
            ClickOn(button("Up"));
            Checks.Is(steps[0].Note=="new step" && steps[1].Index==source && !note.CanUndo,
                "step reorder and text undo keep frame associations");
            ClickOn(button("Remove"));
            ClickOn(button("Restore"));
            Checks.Is(steps[0].Note=="new step" && list.SelectedIndex==0,"restore direct editor removal");
            list.SelectedIndex=1;
            ClickOn(button("Remove"));
            list.SelectedIndex=0;
            ClickOn(button("Remove"));
            ClickOn(button("Add"));
            Checks.Is(steps.Count==3 && steps[2].Note=="new step" && button("Restore").IsEnabled,
                "re-adding displayed frames recovers notes without blocking earlier removals");
            ClickOn(button("Restore"));
            Checks.Is(steps.Count==4 && steps[1].Index==source && note.Text.Contains("<img") && !button("Restore").IsEnabled,
                "undo history skips steps already returned to the guide");
            list.SelectedIndex=3;
            ClickOn(button("Up"));
            ClickOn(button("Up"));
            ClickOn(button("Up"));
            var doc=new StepDocument(steps,board,cover,false,true);
            string body=Encoding.UTF8.GetString(doc.Html(CancellationToken.None));
            Checks.Is(doc.Pages.Length==4 && doc.Pages.All(p=>Checks.Black(p.Picture,32,34)) &&
                body.Split(new[]{"<article id="},StringSplitOptions.None).Length==5 && !body.Contains(answer.Text) &&
                !body.Contains(Convert.ToBase64String(board.Frames[source].Encoded)),
                "HTML contains listed masked snapshots only, excludes original stream and reply");
            Checks.Is(!body.Contains("<img src=x>") && body.Contains("&lt;img src=x&gt; %TITLE%") &&
                body.Contains("%PAGES% &lt;header&gt; &amp; notes") && body.Contains("default-src 'none'") &&
                !body.Contains("%SCRIPT%"), "guide text is escaped after filling a strict offline template");
            string copied=null;
            edit.SendText=value=>copied=value;
            ClickOn(button("CopyText"));
            Checks.Is(copied==doc.Text() && !copied.Contains(answer.Text) && copied.IndexOf("new step",StringComparison.Ordinal)<copied.IndexOf("turn 1",StringComparison.Ordinal),
                "copy notes follows display order");
            DataObject clip=null;
            edit.SendImage=data=>clip=data;
            ClickOn(button("CopyImage"));
            Checks.Is(clip!=null && clip.ContainsImage() && clip.GetDataPresent("PNG") && clip.GetImage().PixelHeight>1800 &&
                !clip.GetDataPresent(DataFormats.Text),"long image is a flattened clipboard bitmap and PNG");
            var path=Path.GetFullPath("build/fixtures/test-steps-"+Guid.NewGuid().ToString("N")+".html");
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var prior=SynchronizationContext.Current;
            SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());
            try
            {
                var cancelled=new CancellationToken(true);
                bool cancel=false;
                try { PngFile.WriteNew(path,new byte[1],cancelled); } catch(OperationCanceledException) { cancel=true; }
                Checks.Is(cancel && !File.Exists(path),"cancelled export never creates a placeholder");
                Finish(edit.WriteGuide(path));
                Checks.Is(!steps.Dirty(cover) && File.ReadAllText(path).Contains("%TITLE%"),"file export confirms a guide saved to a new file");
                note.Text="edited";
                bool conflict=false;
                try { Finish(edit.WriteGuide(path)); } catch(PngFile.NameTaken) { conflict=true; }
                Checks.Is(conflict && steps.Dirty(cover) && !File.ReadAllText(path).Contains(">edited<"),
                    "name collision never replaces a previous file or accepts unsaved edits");
                steps.Saved(cover);
                cover.Undo();
                Checks.Is(steps.Dirty(cover),"revising masks invalidates a saved guide receipt");
            }
            finally { SynchronizationContext.SetSynchronizationContext(prior); if(File.Exists(path)) File.Delete(path); }
            cover.Add(new Rect(0,0,.25,.25));
            ClickOn(button("Browse"));
            Func<int,Button> tile=k=>(Button)((Panel)edit.Box.FindName("PickFrames")).Children[k];
            var mat=(Border)((Viewbox)((Panel)tile(1).Content).Children[0]).Child;
            var previewImage=(Image)mat.Child;
            Checks.Is(!tile(source).IsEnabled && !button("Go").IsEnabled && !button("PinSteps").IsEnabled &&
                Checks.Black((BitmapSource)previewImage.Source,12,12),"picker locks existing entries and only shows masked thumbnails");
            var open=Enumerable.Range(0,13).Where(k=>steps.Find(k)<0).Reverse().ToArray();
            ClickOn(tile(open[1]));
            ClickOn(tile(open[0]));
            ClickOn(tile(open[1]));
            foreach(int k in open.Skip(1)) ClickOn(tile(k));
            ClickOn(button("PickApply"));
            Checks.Is(steps.Count==12 && steps[4].Index==open[0] && steps[5].Index==open[1] &&
                steps[11].Index==open[7] && !button("Browse").IsEnabled && previewImage.Source==null,
                "ordered picks honor toggle, limit and thumbnail cleanup");
            note.Text="from all frames";
            int frame=steps[list.SelectedIndex].Index;
            ClickOn(button("Remove"));
            ClickOn(button("Browse"));
            ClickOn(tile(frame));
            ClickOn(button("PickApply"));
            Checks.Is(steps[11].Index==frame && steps[11].Note==note.Text && note.Text=="from all frames" &&
                !button("Restore").IsEnabled, "manually picked frame gets its previous note back");
            edit.Box.Close();
            Checks.Is(list.Items.Count==0 && photo.Source==null && note.Text=="" && title.Text=="" && !note.CanUndo && !title.CanUndo,"editor clears temporary images, titles and notes on close");
            Demo();
            Checks.Is(steps.Count==0 && !steps.Dirty(cover),"new board cannot inherit previous guide");
            var stills=board.Frames.Take(2).ToArray();
            Replace(new Board(stills,1,true),false);
            Bookmark(1);
            var second=board.Frames[1];
            Checks.Is(ApplyPictures(board,new[]{stills[0]},Change.Append) && steps[0].Index==1 && board.Frames[1]==second,
                "safe screenshot append preserves steps and indices");
            Demo();
        }

        internal void TestStepWindow()
        {
            var guide = new StepWindow(prefs,board,cover,steps,0,()=>!done && !closingSession);
            Offscreen(guide.Box);
            guide.Box.Loaded += delegate {
                ClickOn((Button)guide.Box.FindName("Add"));
                ((TextBox)guide.Box.FindName("Note")).Text="review";
                ClickOn((Button)guide.Box.FindName("Go"));
            };
            Modal(guide.Box);
            Checks.Is(!guide.Preview && guide.Jump==0 && guide.Book[0].Note=="review","step editor chooses the exact source frame and keeps the note");
            steps=guide.Book;
            var second=new StepWindow(prefs,board,cover,steps,0,()=>!done && !closingSession);
            Offscreen(second.Box);
            second.Box.Loaded+=delegate { ClickOn((Button)second.Box.FindName("Browse")); Lock(); };
            Modal(second.Box);
            Checks.Is(steps.Count==0 && board.Empty && ((Image)second.Box.FindName("Photo")).Source==null &&
                ((TextBox)second.Box.FindName("Note")).Text=="" && ((Panel)second.Box.FindName("PickFrames")).Children.Count==0,
                "session interruption closes the guide and drops all steps and picker images");
            Demo();
        }

        private StepBook PracticeSteps()
        {
            var draft=new StepBook();
            draft.Title=T("How to clear the gate","怎么穿过这道门？");
            draft.AddPicks(board);
            draft[0].Note=T("The blue ring is wide open. Keep the jet level.","蓝色门环还开着，先保持平飞。");
            draft[1].Note=T("The gate turns amber. Move left now, while the gap is still wide.",
                "门环变黄，右侧开始闭合。趁开口还大，立刻向左靠。");
            draft[2].Note=T("The right side is closed. On the next run, turn at step 2.",
                "右侧已经封住。下次在第 2 步看到白箭头时就转向。");
            return draft;
        }

        private void RenderSteps(string name)
        {
            var draft=PracticeSteps();
            var desk=new StepWindow(prefs,board,cover,draft,board.Picks[1],()=>true);
            Snapshot(desk.Box,"build/screens/steps-"+name+".png",1088,696,1);
            var doc=new StepDocument(draft,board,cover,prefs.Chinese,true);
            if (!prefs.LightTheme)
            {
                File.WriteAllBytes("build/screens/guide-"+name+".html",doc.Html(CancellationToken.None,true));
                File.WriteAllBytes("build/screens/strip-"+name+".png",MarkupWindow.Encode(StepStrip.Render(doc)));
                var longGuide=new StepBook();
                for(int k=0;k<12;k++)
                {
                    longGuide.Add(k,board.Frames.Length);
                    longGuide[k].Note=new string(prefs.Chinese ? '示':'m',140)+"<em>&%LANG%";
                }
                longGuide.Title=new string(prefs.Chinese?'例':'w',45);
                var masks=new Redaction();
                masks.Add(new Rect(0,0,.25,.25));
                var sampleDoc=new StepDocument(longGuide,board,masks,prefs.Chinese,true);
                using (var file=File.Create("build/fixtures/steps-long-"+name+".html"))
                    sampleDoc.WriteHtml(file,CancellationToken.None,false);
                var single=new StepBook();
                single.Add(0,board.Frames.Length);
                File.WriteAllBytes("build/fixtures/step-one-"+name+".html",
                    new StepDocument(single,board,masks,prefs.Chinese,true).Html(CancellationToken.None));
                Checks.Is(StepStrip.Render(sampleDoc).PixelHeight<15500,"long guide bound "+name);
            }
            ((TextBox)desk.Box.FindName("Note")).Text=new string(prefs.Chinese ? '步':'w',StepBook.NoteLimit);
            Snapshot(desk.Box,"build/screens/steps-compact-"+name+".png",742,480,1.5);
            var root=(FrameworkElement)desk.Box.Content;
            foreach (var key in new[]{"Save","Go","PinSteps","Browse","CopyText","CopyImage","Up","Down","Remove","Restore","Back"})
            {
                var button=(Button)desk.Box.FindName(key);
                var p=button.TranslatePoint(new Point(),root);
                var label=(ContentPresenter)button.Template.FindName("Label",button);
                var content=(FrameworkElement)VisualTreeHelper.GetParent(label);
                if(p.X<0 || p.Y<0 || p.X+button.ActualWidth>743 || p.Y+button.ActualHeight>481 ||
                    content.ActualWidth+content.Margin.Left+content.Margin.Right>button.ActualWidth+1)
                    throw new InvalidOperationException("Compact step editor clips "+key);
            }
            ClickOn((Button)desk.Box.FindName("Browse"));
            var tiles=(Panel)desk.Box.FindName("PickFrames");
            ClickOn((Button)tiles.Children[3]);
            ClickOn((Button)tiles.Children[5]);
            Snapshot(desk.Box,"build/screens/picker-"+name+".png",1088,696,1);
            Snapshot(desk.Box,"build/screens/picker-compact-"+name+".png",742,480,1.5);
            var shelf=(ScrollViewer)desk.Box.FindName("PickScroll");
            Checks.Is(shelf.ScrollableWidth==0 && shelf.ScrollableHeight>0 && tiles.Children[0].RenderSize.Height>80 &&
                ((Button)desk.Box.FindName("PickApply")).IsEnabled,"compact thumbnail picker "+name);
            desk.Box.Close();
            Checks.Is(true,"compact step editor "+name);
            steps=PracticeSteps();
            RefreshMarks();
            Snapshot(Main,"build/screens/bookmarks-"+name+".png",1140,666,1);
            steps.Clear();
            RefreshMarks();
        }
    }
}
