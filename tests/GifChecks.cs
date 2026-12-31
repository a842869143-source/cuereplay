using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace CueReplay
{
    internal sealed partial class Playback
    {
        internal GifClip WaitForClip()
        {
            var frame=new DispatcherFrame();
            var poll=new DispatcherTimer { Interval=TimeSpan.FromMilliseconds(10) };
            var deadline=DateTime.UtcNow.AddSeconds(20);
            poll.Tick+=delegate { if (gifJob==null || DateTime.UtcNow>deadline) frame.Continue=false; };
            try { poll.Start(); Dispatcher.PushFrame(frame); }
            finally { poll.Stop(); }
            if (gifJob!=null) throw new TimeoutException("GIF preview");
            return gifClip;
        }
    }

    internal sealed partial class Studio
    {
        private static BitmapSource GifGrid(int width,int height)
        {
            var pixels=new byte[width*height*4];
            for (int y=0;y<height;y++)
            for (int x=0;x<width;x++)
            {
                int offset=(y*width+x)*4;
                pixels[offset+(x<width/2?2:0)]=255;
                if (y>=height/2) pixels[offset+1]=255;
            }
            var sample=BitmapSource.Create(width,height,96,96,PixelFormats.Bgr32,null,pixels,width*4);
            sample.Freeze();
            return sample;
        }

        private static Color GifPixel(BitmapSource frame,int x,int y)
        {
            var bgra=new FormatConvertedBitmap(frame,PixelFormats.Bgra32,null,0);
            byte[] data=new byte[4];
            bgra.CopyPixels(new Int32Rect(x,y,1,1),data,4,0);
            return Color.FromArgb(data[3],data[2],data[1],data[0]);
        }

        private static GifBitmapDecoder ReadGif(byte[] data)
        {
            using (var stream=new MemoryStream(data,false))
                return new GifBitmapDecoder(stream,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad);
        }

        private static void CheckGifEncoding()
        {
            var paper=GifGrid(640,360);
            var tall=GifGrid(180,480);
            var clip=new GifClip(1,8,320,true,Rect.Empty,i=>i==8?tall:paper,CancellationToken.None);
            Checks.Is(Enumerable.Range(0,clip.Count).Select(clip.SourceIndex).SequenceEqual(new[]{1,3,5,7,8}),
                "GIF drops alternate samples while retaining both selected ends");
            var bytes=clip.Encode(8,true,CancellationToken.None);
            var decoded=ReadGif(bytes);
            Checks.Is(bytes.Length==clip.Length(true) && decoded.Frames.Count==5 &&
                System.Text.Encoding.ASCII.GetString(bytes,16,11)=="NETSCAPE2.0" &&
                bytes[29]==0 && bytes[30]==0,"loop extension and exact output size");
            var delays=decoded.Frames.Select(f=>(int)(ushort)((BitmapMetadata)f.Metadata).GetQuery("/grctlext/Delay")).ToArray();
            Checks.Is(delays.SequenceEqual(new[]{25,25,25,13,12}) && clip.Centiseconds(8)==100,
                "GIF frame delays preserve exact total duration after dropping alternate frames");
            var first=decoded.Frames[0];
            var last=decoded.Frames[4];
            Checks.Is(first.PixelWidth==320 && first.PixelHeight==180 && last.PixelHeight==180 &&
                GifPixel(first,40,20).R>230 && GifPixel(first,240,20).B>230 && GifPixel(first,20,140).G>230 &&
                GifPixel(first,40,20).G<30 && GifPixel(last,24,24)==System.Windows.Media.Colors.Black && GifPixel(last,170,20).B>230,
                "decoded GIF orientation and letterboxing match the first sample's canvas");
            var once=clip.Encode(4,false,CancellationToken.None);
            Checks.Is(once[13]==0x21 && once[14]==0xf9 && once.Length==clip.Length(false) && bytes.Length-once.Length==19 &&
                ReadGif(once).Frames.Count==5 && clip.Centiseconds(4)==200,"one pass omits the loop extension");
            var pair=new GifClip(0,1,960,false,new Rect(.5,0,.5,.5),i=>paper,CancellationToken.None);
            Checks.Is(pair.Width==320 && pair.Height==180 && GifPixel(pair.Preview(1),30,12).B>230,
                "GIF uses the chosen box and avoids enlarging a small original");
            bool rejected=false;
            try { new GifClip(2,2,320,false,Rect.Empty,i=>paper,CancellationToken.None); }
            catch (ArgumentOutOfRangeException) { rejected=true; }
            Checks.Is(rejected,"GIF refuses an empty or single-frame interval");
            using (var cancellation=new CancellationTokenSource())
            {
                int calls=0;
                bool stopped=false;
                try
                {
                    new GifClip(0,47,320,false,Rect.Empty,i=>{
                        if (++calls==2) cancellation.Cancel();
                        return paper;
                    },cancellation.Token);
                }
                catch (OperationCanceledException) { stopped=true; }
                Checks.Is(stopped && calls==2,"cancelled GIF does not request any later frames");
                string file=Path.Combine(Path.GetTempPath(),"CueReplay-"+Guid.NewGuid().ToString("N")+".gif");
                try
                {
                    stopped=false;
                    try { PngFile.WriteNew(file,bytes,cancellation.Token); }
                    catch (OperationCanceledException) { stopped=true; }
                    Checks.Is(stopped && !File.Exists(file),"cancelling before writing does not create a GIF");
                    PngFile.WriteNew(file,bytes);
                    rejected=false;
                    try { PngFile.WriteNew(file,once); }
                    catch (PngFile.NameTaken) { rejected=true; }
                    Checks.Is(rejected && File.ReadAllBytes(file).SequenceEqual(bytes),"GIF export refuses to replace a file");
                }
                finally { if (File.Exists(file)) File.Delete(file); }
            }
        }

        internal void CheckGif()
        {
            CheckGifEncoding();
            int[] chosen=(int[])board.Picks.Clone();
            string reply=answer.Text;
            cover.Add(new Rect(.02,.02,.2,.2));
            var player=CreatePlayer();
            player.Run.Seek(3); player.Run.SetIn();
            player.Run.Seek(10); player.Run.SetOut();
            player.Run.Seek(7); player.Run.Start();
            ClickOn((Button)player.Box.FindName("Gif"));
            var save=(Button)player.Box.FindName("GifSave");
            Checks.Is(!save.IsEnabled && !player.Run.Playing,"GIF starts paused and cannot save a stale preview");
            var sizes=(StackPanel)player.Box.FindName("Sizes");
            ClickOn((Button)sizes.Children[0]);
            var clip=player.WaitForClip();
            Checks.Is(clip!=null && clip.Width==320 && clip.Count==8 && save.IsEnabled,
                "changing GIF size mid-encode keeps the latest selection only");
            var frames=ReadGif(clip.Encode(4,true,CancellationToken.None)).Frames;
            Checks.Is(frames.All(frame=>GifPixel(frame,34,20)==System.Windows.Media.Colors.Black) &&
                frames.Any(frame=>GifPixel(frame,150,90)!=System.Windows.Media.Colors.Black),"every encoded GIF frame respects the board mask");
            var skip=(CheckBox)player.Box.FindName("Skip");
            skip.IsChecked=true;
            skip.RaiseEvent(new RoutedEventArgs(CheckBox.ClickEvent));
            clip=player.WaitForClip();
            Checks.Is(clip.Count==5 && clip.SourceIndex(4)==10 && clip.Centiseconds(4)==200,"decimation keeps the inclusive out point");
            var slider=(Slider)player.Box.FindName("GifSeek");
            slider.Value=slider.Maximum;
            var view=(Image)player.Box.FindName("View");
            Checks.Is(((Border)player.Box.FindName("Position")).Visibility==Visibility.Collapsed &&
                GifPixel((BitmapSource)view.Source,98,65)==GifPixel(clip.Preview(4),98,65) &&
                !((Button)player.Box.FindName("Next")).IsEnabled,"GIF slider shows the compressed last sample");
            ClickOn((Button)player.Box.FindName("Back"));
            Checks.Is(player.WaitForClip()==null && player.Run.First==3 && player.Run.Last==10 &&
                player.Run.At==7 && !player.Run.Playing && !player.Run.Loop && chosen.SequenceEqual(board.Picks) &&
                cover.Count==1 && answer.Text==reply,"returning from GIF preserves range, playhead, picks, reply and cover");
            ClickOn((Button)player.Box.FindName("Gif"));
            player.Box.Close();
            Checks.Is(player.WaitForClip()==null && view.Source==null,"closing cancels pending GIF work and drops pixels");
            var pair=new Playback(prefs,2,i=>board.Stamp(i),(i,width)=>cover.Render(board.Frames[i],width),
                new FrameActivity(2,false,i=>board.Frames[i].Signature),new Rect(.05,.05,.1,.1),false);
            Checks.Is(!pair.Run.CanTake && !((Button)pair.Box.FindName("Keep")).IsEnabled,
                "a two-image GIF cannot apply three picks");
            pair.OpenGifOnLoad=true;
            pair.Box.RaiseEvent(new RoutedEventArgs(FrameworkElement.LoadedEvent));
            clip=pair.WaitForClip();
            Checks.Is(clip.Count==2 && ((TextBlock)pair.Box.FindName("Summary")).Text.Contains(2d.ToString("0.00")) &&
                !((CheckBox)pair.Box.FindName("Skip")).IsEnabled &&
                GifPixel(clip.Preview(0),20,20)==System.Windows.Media.Colors.Black,"covered box is black in two-frame preview");
            ClickOn((Button)pair.Box.FindName("ZoomArea"));
            var full=pair.WaitForClip();
            Checks.Is(full.Width>clip.Width && GifPixel(full.Preview(1),40,40)==System.Windows.Media.Colors.Black,
                "switching from crop to whole picture still uses covered pixels");
            pair.Box.Close();
            cover.Reset();

            // A short board already displays all its samples. Returning from
            // the direct GIF entry must not create an unreachable undo entry.
            Replace(new Board(board.Frames.Take(3).ToArray(),2,true),false);
            var three=CreatePlayer();
            three.OpenGifOnLoad=true;
            three.Box.RaiseEvent(new RoutedEventArgs(FrameworkElement.LoadedEvent));
            Checks.Is(three.WaitForClip().Count==3 && CanAppendPictures(1),
                "three imported pictures open directly in GIF preview");
            ClickOn((Button)three.Box.FindName("Back"));
            var keep=(Button)three.Box.FindName("Keep");
            Checks.Is(keep.Visibility==Visibility.Collapsed && !keep.IsEnabled,
                "editing a three-image GIF offers no redundant triplet action");
            ApplyTriplet(three.Run);
            Checks.Is(board.Selected==1 && !CanRestorePicks && CanAppendPictures(1) &&
                Btn("NewBox").Visibility==Visibility.Collapsed,"three-image GIF leaves selection and append available");
            three.Box.Close();
            Demo();
        }

        private void RenderGif(string language)
        {
            if (language=="en")
            {
                // Publishable example from a new synthetic flight, never the current board.
                var demo=Practice.Create();
                var masks=new Redaction();
                var flight=new GifClip(0,demo.Frames.Length-1,640,false,Rect.Empty,
                    i=>masks.Render(demo.Frames[i],1280),CancellationToken.None);
                File.WriteAllBytes("build/screens/gate.gif",flight.Encode(4,true,CancellationToken.None));
            }
            var player=CreatePlayer();
            player.Run.Seek(3); player.Run.SetIn();
            player.Run.Seek(10); player.Run.SetOut();
            ClickOn((Button)player.Box.FindName("Gif"));
            var clip=player.WaitForClip();
            if (clip==null) throw new InvalidOperationException("GIF render failed");
            ((Slider)player.Box.FindName("GifSeek")).Value=4;
            Snapshot(player.Box,"build/screens/gif-"+language+".png",1050,704,1);
            Snapshot(player.Box,"build/screens/gif-small-"+language+".png",704,390,1.5);
            var root=(FrameworkElement)player.Box.Content;
            var controls=new[]{"Previous","Toggle","Next","GifSave","Back","Sizes","Limit","GifStatus","Size","Skip","GifRange","GifSeek","Speeds","Unit"};
            Checks.Is(controls.All(name=>{
                var element=(FrameworkElement)player.Box.FindName(name);
                var corner=element.TranslatePoint(new Point(),root);
                return corner.X>=0 && corner.Y>=0 && element.ActualWidth>=12 &&
                    corner.X+element.ActualWidth<=705 && corner.Y+element.ActualHeight<=391;
            }),"all GIF controls fit in compact playback: "+language);
            player.Box.Close();
        }
    }
}
