using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;

namespace CueReplay
{
    internal sealed partial class Studio
    {
        private static byte[] VisiblePixels(System.Windows.Media.Imaging.BitmapSource image)
        {
            var pixels=new System.Windows.Media.Imaging.FormatConvertedBitmap(image,
                System.Windows.Media.PixelFormats.Bgr24,null,0);
            int row=pixels.PixelWidth*3;
            var data=new byte[row*pixels.PixelHeight];
            pixels.CopyPixels(data,row,0);
            return data;
        }

        private static bool RejectedGuide(string html)
        {
            try { GuideInput.Parse(html,CancellationToken.None); }
            catch (InvalidDataException) { return true; }
            return false;
        }

        internal void CheckGuideInput()
        {
            Demo();
            var initial=board;
            IntakeFiles request;
            var path=Path.GetFullPath("build/fixtures/open-"+Guid.NewGuid().ToString("N")+".HTML");
            bool planned=IntakeFiles.Plan(new[]{path},out request)==IntakeIssue.None && request.Guide && !request.Video;
            IntakeFiles mixed;
            Checks.Is(planned && IntakeFiles.Plan(new[]{path,path+".png"},out mixed)==IntakeIssue.GuideAlone &&
                IntakeFiles.Plan(new[]{"https://example.invalid/sample.html"},out mixed)==IntakeIssue.LocalOnly,
                "file intake accepts exactly one local guide");
            var picks=new StepBook();
            picks.Title="船 🚤 <b> & %LANG%";
            int[] order={12,3,7,0};
            foreach(int frame in order) picks.Add(frame,board.Frames.Length);
            picks[0].Note="要点 &amp; 〈A〉 <script>  /  '🛫'";
            picks[1].Note="two < five & other symbols";
            picks[2].Note="control\u0001char";
            cover.Add(new Rect(0,0,.2,.2));
            var originalDocument=new StepDocument(picks,board,cover,true,true);
            var bytes=originalDocument.Html(CancellationToken.None);
            string html=Encoding.UTF8.GetString(bytes);
            var prior=SynchronizationContext.Current;
            SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            try
            {
                File.WriteAllText(path,"<h1>ordinary page</h1>");
                var priorReply=answer.Text;
                Finish(ReadPictures(request));
                Checks.Is(board==initial && cover.Count==1 && answer.Text==priorReply,
                    "invalid HTML never replaces the current board");
                File.WriteAllBytes(path,bytes);
                GuideInput imported=Task.Run(()=>GuideInput.Read(path,CancellationToken.None)).GetAwaiter().GetResult();
                var compact=GuideInput.Parse(Encoding.UTF8.GetString(originalDocument.Html(CancellationToken.None,true)),CancellationToken.None);
                Checks.Is(compact.Steps[0].Note==picks[0].Note && Checks.Black(compact.Frames[0].View(600),30,30),
                    "smaller JPEG guides can be reopened with the same visible notes and opaque masks");
                Checks.Is(VisiblePixels(imported.Frames[0].View(1280)).SequenceEqual(VisiblePixels(originalDocument.Pages[0].Picture)),
                    "default HTML preserves the exact visible pixels including mask edges");
                Checks.Is(imported.Steps.Count==4 && imported.Frames.Length==4 && imported.Steps.Title==picks.Title &&
                    imported.Steps[0].Note==picks[0].Note && imported.Steps[1].Note==picks[1].Note &&
                    imported.Steps[2].Note=="control char" && imported.Steps[3].Note=="",
                    "guide round trip preserves bilingual text, emoji and literal markup");
                Checks.Is(imported.Frames.All(f=>Checks.Black(f.View(600),22,22)) &&
                    imported.Frames.Select(f=>f.OriginalStamp).SequenceEqual(order.Select(i=>initial.Stamp(i))),
                    "only the flattened selected pictures and visible timestamps return");
                Checks.Is(!ApplyGuide(initial,imported,Change.Cancel) && !ApplyGuide(initial,imported,Change.Append)
                    && board==initial && cover.Count==1,"a guide is never mixed into a board");
                Checks.Is(ApplyGuide(initial,imported,Change.Replace) && !steps.Dirty(cover) && board.Imported &&
                    cover.Count==0 && board.Stamp(1)==initial.Stamp(3) && answer.Text.Length==0,
                    "confirmed import starts a clean editable guide without the old reply or mask history");
                cover.Undo();
                Checks.Is(Checks.Black(cover.Render(board.Frames[0],600),25,25) && steps.Move(0,2) && steps.Dirty(cover),
                    "previous masks cannot be undone, reordering marks the restored copy as edited");
                steps[2].Note="edited";
                var again=GuideInput.Parse(Encoding.UTF8.GetString(
                    new StepDocument(steps,board,cover,false,true).Html(CancellationToken.None)),CancellationToken.None);
                Checks.Is(again.Frames[2].OriginalStamp==initial.Stamp(12) && again.Steps[2].Note=="edited" &&
                    again.Steps.Title==picks.Title && File.ReadAllBytes(path).SequenceEqual(bytes),
                    "edited export preserves labels and leaves source untouched");
                Checks.Is(VisiblePixels(again.Frames[2].View(1280)).SequenceEqual(VisiblePixels(originalDocument.Pages[0].Picture)),
                    "editing notes and order never recompresses visible PNG pixels with a lossy codec");
                Replace(new Board(new[]{initial.Frames[0].WithStamp("#1"),initial.Frames[3].WithStamp("#3")},1,true),false);
                Checks.Is(ApplyPictures(board,new[]{initial.Frames[5],initial.Frames[7]},Change.Append) &&
                    board.Stamp(0)=="#1" && board.Stamp(1)=="#3" && board.Stamp(2)=="#4" && board.Stamp(3)=="#5",
                    "adding pictures to a sparse guide never repeats original screenshot labels");
                bool cancel=false;
                try { GuideInput.Read(path,new CancellationToken(true)); } catch(OperationCanceledException) { cancel=true; }
                Checks.Is(cancel,"a cancelled guide import never begins decoding");
                Demo();
                var previous=board;
                var loading=ReadPictures(request);
                CancelIntake();
                Finish(loading);
                Checks.Is(board==previous && steps.Count==0,"abort pending guide opening without changing the board");
            }
            finally { SynchronizationContext.SetSynchronizationContext(prior); if (File.Exists(path)) File.Delete(path); }

            Checks.Is(RejectedGuide(html.Replace("cuereplay-1","other")) &&
                RejectedGuide(html.Replace("data:image/png;base64,","https://example.invalid/")) &&
                RejectedGuide(html.Replace(@"id=""s2""",@"id=""s7""")) &&
                RejectedGuide(html.Replace("</article>","<other/></article>")) &&
                RejectedGuide(html.Replace("</p>",new string('w',StepBook.NoteLimit+1)+"</p>")),
                "read only the supported guide layout, bounded notes and embedded PNGs or JPEGs");
            var actions=Commands();
            Checks.Is(BoardAction.Find(actions,"steps").First().Icon=="steps" &&
                BoardAction.Find(actions,"reopen").First().Icon=="folder","action search finds Steps and reopening a saved guide");
        }
    }
}
