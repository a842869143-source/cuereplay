using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;

namespace CueReplay
{
    internal sealed partial class Studio
    {
        private void RenderPlayback(string lang)
        {
            var player=CreatePlayer();
            player.Run.Seek(3); player.Run.SetIn();
            player.Run.Seek(10); player.Run.SetOut();
            player.Run.Seek(7); player.Run.Loop=true;
            player.Refresh();
            Snapshot(player.Box,"build/screens/playback-"+lang+".png",1050,704,1);
            Snapshot(player.Box,"build/screens/playback-small-"+lang+".png",704,390,1.5);
            foreach (var name in new[]{"Previous","Keep","Peak","In","Out","Toggle","All","Loop","Speeds","Unit","Seek"})
            {
                var item=(FrameworkElement)player.Box.FindName(name);
                var corner=item.TranslatePoint(new Point(),(FrameworkElement)player.Box.Content);
                Checks.Is(corner.X>=0 && corner.X+item.ActualWidth<=705 && corner.Y>=0 && corner.Y+item.ActualHeight<=391 &&
                    item.ActualWidth>=12, "small playback window has room for " + name + " " + lang);
            }
            player.Box.Close();
        }

        internal void CheckPlayback()
        {
            var first=board.Frames[0];
            var last=board.Frames[board.Frames.Length-1];
            var pair=new Board(new[]{first,first,last,last,first},0,false);
            var activity=new FrameActivity(pair,cover,Rect.Empty);
            Checks.Is(activity.Largest(0,4)==2 && activity.Largest(2,4)==4 && activity.Largest(2,3)==-1 &&
                activity.Relative(2)==1 && activity.Relative(1)==0,"peak jumps use adjacent samples inside the range and prefer earliest ties");
            cover.Add(new Rect(.1,.1,.7,.6));
            var hidden=new FrameActivity(pair,cover,new Rect(.2,.2,.3,.3));
            Checks.Is(hidden.Regional && hidden.Peak==0 && hidden.Largest(0,4)==-1 && hidden.Relative(2)==0,
                "a covered region shows no signal even when the original image changes");
            cover.Reset();
            var run=new FrameRun(8);
            run.Seek(-1); run.Advance();
            Checks.Is(run.At==0 && !run.Playing && run.Triplet().SequenceEqual(new[]{0,1,2}),"paused at the first three samples");
            run.Seek(70);
            Checks.Is(run.At==7 && run.Triplet().SequenceEqual(new[]{5,6,7}),"last sample stays inside the clip");
            run.Seek(2); run.SetIn(); run.Seek(5); run.SetOut();
            run.Start();
            Checks.Is(run.Playing && run.At==2 && run.Triplet().SequenceEqual(new[]{2,3,4}),"restart from the in point");
            run.Advance(); run.Advance(); run.Advance();
            Checks.Is(!run.Playing && run.At==5 && run.Triplet().SequenceEqual(new[]{3,4,5}),"default stops on the inclusive out point");
            run.Loop=true; run.Start();
            for (int i=0;i<4;++i) run.Advance();
            Checks.Is(run.Playing && run.At==2,"loop returns after showing the last sample");
            run.Seek(6);
            Checks.Is(!run.CanTake && !run.Playing,"scrubbing outside the selected range pauses and disables triplets");
            run.SetIn();
            Checks.Is(run.First==6 && run.Last==7 && !run.CanTake,"crossed in point resets end and disallows two-frame selection");
            run.Seek(3); run.SetOut();
            Checks.Is(run.First==0 && run.Last==3 && run.CanTake,"crossed out point resets start");
            run.Reset();
            Checks.Is(run.First==0 && run.Last==7 && run.At==3,"reset keeps the playhead");
            var initial=(int[])board.Picks.Clone();
            int selection=board.Selected;
            string replyText=answer.Text;
            cover.Add(new Rect(0,0,.15,.18));
            var player=CreatePlayer();
            player.Run.Start();
            ClickOn((Button)player.Box.FindName("Peak"));
            Checks.Is(!player.Run.Playing && player.Run.At==new FrameActivity(board,cover,Rect.Empty).Largest(0,board.Frames.Length-1),
                "jump button pauses on the later sample of the biggest change");
            player.Run.Seek(8); player.Refresh();
            var preview=(BitmapSource)((Image)player.Box.FindName("View")).Source;
            var strip=(Panel)player.Box.FindName("Samples");
            Checks.Is(Checks.Black(preview,40,35) && strip.Children.Cast<Border>().All(x=>
                Checks.Black((BitmapSource)((Image)x.Child).Source,5,5)), "masks applied to preview and every playback thumbnail");
            ClickOn((Button)player.Box.FindName("In"));
            ClickOn((Button)player.Box.FindName("Loop"));
            ClickOn((Button)player.Box.FindName("Previous"));
            Checks.Is(player.Run.At==7 && player.Run.Loop && !((Button)player.Box.FindName("Keep")).IsEnabled &&
                board.Picks.SequenceEqual(initial), "preview controls do not change the board");
            ClickOn((Button)player.Box.FindName("Next"));
            ApplyTriplet(player.Run);
            Checks.Is(board.Picks.SequenceEqual(new[]{8,9,10}) && board.Selected==0 && cover.Count==1 && answer.Text==replyText,
                "keep three inside the range with the playhead selected");
            player.Box.Close();
            ToggleArea();
            Checks.Is(board.Picks.SequenceEqual(initial) && board.Selected==selection && !CanRestorePicks && cover.Count==1,
                "undo triplet restores the previous board and preserves masks");
            cover.Reset();
            PaintFrames();
            var box=new Rect(.25,.24,.37,.44);
            BeginFind();
            UseBox(box);
            var found=(int[])board.Picks.Clone();
            var priorOptions=options;
            var localPlayer=CreatePlayer();
            localPlayer.Run.Seek(6);
            localPlayer.Refresh();
            var view=(Image)localPlayer.Box.FindName("View");
            int small=((BitmapSource)view.Source).PixelWidth;
            ClickOn((Button)localPlayer.Box.FindName("ZoomArea"));
            Checks.Is(small>0 && small<((BitmapSource)view.Source).PixelWidth && localPlayer.Run.At==6,
                "regional preview starts zoomed and can return to the full frame without seeking");
            ApplyTriplet(localPlayer.Run);
            localPlayer.Box.Close();
            Checks.Is(region==box && CanRestorePicks && options==null && previousPicks.Count==2 &&
                Btn("NewBox").Visibility==Visibility.Visible,"using three frames preserves the search region for comparison");
            ToggleArea();
            Checks.Is(region==box && priorOptions==options && board.Picks.SequenceEqual(found),
                "first undo restores the marked frame alternatives");
            ClickOn(Btn("NewBox"));
            Checks.Is(finding,"begin a second search without undoing the first one");
            ToggleArea();
            Checks.Is(!finding && region==box && options==priorOptions,"cancel drawing keeps the earlier marked region");
            cover.Add(new Rect(.18,.18,.56,.57));
            var maskedPlayer=CreatePlayer();
            var crop=(BitmapSource)((Image)maskedPlayer.Box.FindName("View")).Source;
            Checks.Is(Checks.Black(crop,10,10) && !((Button)maskedPlayer.Box.FindName("Peak")).IsEnabled,
                "zoom into a covered region has no activity and no visible private pixels");
            maskedPlayer.Box.Close();
            ToggleArea();
            Checks.Is(region.IsEmpty && !CanRestorePicks && cover.Count==1 && board.Picks.SequenceEqual(initial),
                "second undo restores original picks without rolling back masks");
            for(int i=0;i<14;i++) SavePicks();
            Checks.Is(previousPicks.Count==12,"selection undo history stays bounded");
            Demo();
            Checks.Is(!CanRestorePicks && cover.Count==0,"a new board has no history from a different source");
        }
    }
}
