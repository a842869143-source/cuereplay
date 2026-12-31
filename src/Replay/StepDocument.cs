using System;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace CueReplay
{
    // A guide has no knowledge of any other frame, the answer field, OCR, file
    // names, or a capture source. The HTML and clipboard paths share this input.
    internal sealed class StepDocument
    {
        internal sealed class Page
        {
            internal string Stamp, Note;
            internal BitmapSource Picture;
        }
        internal readonly Page[] Pages;
        internal readonly string Title;
        internal readonly bool Chinese;

        internal StepDocument(StepBook steps, Board board, Redaction cover, bool chinese, bool pictures)
        {
            if (steps.Count == 0) throw new InvalidOperationException();
            Chinese = chinese;
            Title = string.IsNullOrWhiteSpace(steps.Title) ? T("Replay notes","复盘步骤") : Line(steps.Title);
            Pages = new Page[steps.Count];
            for (int i = 0; i < Pages.Length; i++)
            {
                var item = steps[i];
                Pages[i] = new Page {
                    Stamp = board.Stamp(item.Index), Note = Line(item.Note),
                    Picture = pictures ? cover.Render(board.Frames[item.Index],1280) : null
                };
            }
        }

        private static string Line(string s)
        {
            var text = new StringBuilder(s.Length);
            for (int i=0;i<s.Length;i++)
            {
                if (char.IsSurrogatePair(s,i)) { text.Append(s[i]).Append(s[++i]); continue; }
                text.Append(System.Xml.XmlConvert.IsXmlChar(s[i]) && !char.IsControl(s[i]) ? s[i] : ' ');
            }
            return text.ToString().Trim();
        }
        private string T(string en, string zh) { return Chinese ? zh : en; }

        internal string Text()
        {
            var text = new StringBuilder(Title);
            int i = 0;
            foreach (var page in Pages)
            {
                text.AppendLine().Append(++i).Append(". [").Append(page.Stamp).Append("]");
                if (page.Note.Length > 0) text.Append(" ").Append(page.Note);
            }
            return text.ToString();
        }

        private static string Encode(BitmapSource bitmap,bool compact)
        {
            // Copy pixels into a new source. Never let the encoder inherit EXIF,
            // embedded thumbnails, color profiles or original file streams.
            int w = bitmap.PixelWidth, h = bitmap.PixelHeight;
            var rgb = new FormatConvertedBitmap(bitmap,PixelFormats.Bgr24,null,0);
            var bytes = new byte[checked(3*w*h)];
            rgb.CopyPixels(bytes,w*3,0);
            var clean = BitmapSource.Create(w,h,96,96,PixelFormats.Bgr24,null,bytes,w*3);
            BitmapEncoder encoder = compact ? (BitmapEncoder)new JpegBitmapEncoder { QualityLevel=91 } : new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(clean));
            using (var output = new MemoryStream())
            {
                encoder.Save(output);
                return Convert.ToBase64String(output.GetBuffer(),0,(int)output.Length);
            }
        }

        private static string Hash(string html, string tag)
        {
            string open = "<"+tag+">";
            int begin = html.IndexOf(open,StringComparison.Ordinal);
            if (begin < 0) throw new InvalidDataException();
            begin += open.Length;
            int end = html.IndexOf("</"+tag+">",begin,StringComparison.Ordinal);
            using (var alg = SHA256.Create())
                return Convert.ToBase64String(alg.ComputeHash(Encoding.UTF8.GetBytes(html.Substring(begin,end-begin))));
        }

        internal byte[] Html(CancellationToken cancel,bool compact=false)
        {
            using (var target=new MemoryStream())
            {
                WriteHtml(target,cancel,compact);
                return target.ToArray();
            }
        }

        // Write one article at a time. A high-detail 12-step guide must never
        // require an additional full-document UTF-16 buffer on the UI thread.
        internal void WriteHtml(Stream target,CancellationToken cancel,bool compact)
        {
            using (var writer=new StreamWriter(target,new UTF8Encoding(false),32768,true))
            {
                writer.NewLine="\n";
                WriteContent(writer,cancel,compact);
            }
            if (target.Length>GuideInput.FileLimit) throw new InvalidDataException();
        }

        private void WriteContent(TextWriter writer,CancellationToken cancel,bool compact)
        {
            string template;
            using (var input = new StreamReader(UI.Resource("Steps.html"),Encoding.UTF8))
                template = input.ReadToEnd().Replace("\r\n","\n");
            string shell = template.Replace("%STYLE%",Hash(template,"style")).Replace("%SCRIPT%",Hash(template,"script"))
                .Replace("%LANG%",T("en","zh-CN")).Replace("%PRINT%",T("Print","打印"))
                .Replace("%GUIDE%",T("Step guide","步骤单")).Replace("%RETURN%",T("Back to current step","返回当前步骤"))
                .Replace("%GO%",T("Steps","步骤")).Replace("%PREV%",T("Previous step","上一步"))
                .Replace("%NEXT%",T("Next step","下一步")).Replace("%ZOOM%",T("Enlarge picture","放大图片"))
                .Replace("%BACK%",T("Close picture","关闭大图")).Replace("%COMPARE%",T("Compare with previous","对照上一步"));
            // Substitute user data only after all template tokens. The title can
            // itself contain arbitrary percent sequences or escaped HTML.
            string[] parts = shell.Split(new[]{"%TITLE%","%LINKS%","%PAGES%"},StringSplitOptions.None);
            if (parts.Length != 5) throw new InvalidDataException();
            string title = WebUtility.HtmlEncode(Title);
            var html = new StringBuilder(parts[0]).Append(title).Append(parts[1]).Append(title).Append(parts[2]);
            for (int n=1; n<=Pages.Length; ++n)
                html.Append(@"<a href=""#s").Append(n).Append(@""" aria-label=""").Append(T("Step ","步骤 ")).Append(n)
                    .Append(@""">").Append(n.ToString("00")).Append(@"</a>");
            writer.WriteLine(html.Append(parts[3]).ToString());
            for (int i=0; i<Pages.Length; ++i)
            {
                cancel.ThrowIfCancellationRequested();
                var page = Pages[i];
                var image = page.Picture;
                int n = i+1;
                string stamp = WebUtility.HtmlEncode(page.Stamp);
                string alt = T("Step ","步骤 ") + n + " · " + stamp;
                html.Clear().Append(@"<article id=""s").Append(n).Append(@""" tabindex=""-1"">")
                    .Append(@"<button class=""view"" aria-label=""").Append(T("Enlarge ","放大 ")).Append(alt)
                    .Append(@"""><img width=""").Append(image.PixelWidth).Append(@""" height=""").Append(image.PixelHeight)
                    .Append(@""" alt=""").Append(alt).Append(@""" src=""").Append(compact ? GuideInput.Jpeg : GuideInput.Png);
                writer.Write(html.ToString());
                string encoded=Encode(image,compact);
                if (encoded.Length>GuideInput.ImageLimit) throw new InvalidDataException();
                writer.Write(encoded);
                html.Clear().Append(@"""/></button>")
                    .Append(@"<header><b>").Append(n.ToString("00")).Append(@"</b><span>").Append(stamp).Append(@"</span></header>");
                if (page.Note.Length > 0) html.Append(@"<p>").Append(WebUtility.HtmlEncode(page.Note)).Append(@"</p>");
                writer.WriteLine(html.Append(@"</article>").ToString());
            }
            cancel.ThrowIfCancellationRequested();
            writer.Write(parts[4]);
        }
    }
}
