using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Media.Imaging;
using System.Xml;

namespace CueReplay
{
    // Read only the visible data emitted by StepDocument. There is no hidden
    // project archive, web view, script evaluation, HTML navigation or URI loader.
    internal sealed class GuideInput
    {
        internal readonly Frame[] Frames;
        internal readonly StepBook Steps;
        // 12 x 1280 x 800 opaque RGB, with room for PNG headers and Base64.
        internal const int FileLimit=56*1024*1024, ImageLimit=5*1024*1024;
        internal const string Jpeg="data:image/jpeg;base64,", Png="data:image/png;base64,";
        private const string Marker="<div id=\"steps\" data-format=\"cuereplay-1\"";

        private GuideInput(Frame[] frames, StepBook steps) { Frames=frames; Steps=steps; }

        internal static GuideInput Read(string path,CancellationToken stop)
        {
            stop.ThrowIfCancellationRequested();
            IntakeFiles.RequireLocal(path);
            using (var stream=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read))
            {
                if (stream.Length<1 || stream.Length>FileLimit) throw new InvalidDataException();
                using (var reader=new StreamReader(stream,new UTF8Encoding(false,true),false,32768))
                    return ReadContent(reader,stop);
            }
        }

        private static string Plain(string text,int limit)
        {
            if (text==null || text.Length>limit) throw new InvalidDataException();
            foreach (var ch in text) if (char.IsControl(ch)) throw new InvalidDataException();
            return text;
        }

        internal static GuideInput Parse(string html,CancellationToken stop)
        {
            if (html.Length>FileLimit) throw new InvalidDataException();
            using (var reader=new StringReader(html)) return ReadContent(reader,stop);
        }

        // Every picture is a single well-formed article on its own line. Ignore
        // page chrome. Do not build an HTML DOM or hold all Base64 data at once.
        private static GuideInput ReadContent(TextReader reader,CancellationToken stop)
        {
            var steps=new StepBook();
            var frames=new List<Frame>();
            string line, title=null;
            int header=0;
            while ((line=reader.ReadLine())!=null)
            {
                stop.ThrowIfCancellationRequested();
                header+=line.Length+1;
                if (header>128*1024) throw new InvalidDataException();
                line=line.Trim();
                if (line.StartsWith("<h1>",StringComparison.Ordinal) && line.EndsWith("</h1>",StringComparison.Ordinal))
                {
                    if (title!=null || line.Length<9) throw new InvalidDataException();
                    title=Plain(WebUtility.HtmlDecode(line.Substring(4,line.Length-9)),StepBook.TitleLimit);
                }
                if (line.StartsWith(Marker,StringComparison.Ordinal)) break;
            }
            if (line==null || title==null) throw new InvalidDataException();
            steps.Title=title;
            var settings=new XmlReaderSettings {
                DtdProcessing=DtdProcessing.Prohibit, XmlResolver=null, MaxCharactersInDocument=ImageLimit+4096
            };
            try
            {
                while ((line=reader.ReadLine())!=null)
                {
                    stop.ThrowIfCancellationRequested();
                    if (line=="</div>") break;
                    int n=frames.Count+1;
                    if (n>StepBook.Limit || !line.StartsWith("<article ",StringComparison.Ordinal)) throw new InvalidDataException();
                    using (var text=new StringReader(line))
                    using (var xml=XmlReader.Create(text,settings))
                    {
                        if (!xml.IsStartElement("article") || xml.GetAttribute("id")!="s"+n) throw new InvalidDataException();
                        xml.ReadStartElement("article");
                        xml.ReadStartElement("button");
                        if (!xml.IsStartElement("img") || !xml.IsEmptyElement) throw new InvalidDataException();
                        var image=ReadImage(xml.GetAttribute("src"),n-1);
                        xml.ReadStartElement("img");
                        xml.ReadEndElement();
                        xml.ReadStartElement("header");
                        if (xml.ReadElementContentAsString("b","")!=n.ToString("00")) throw new InvalidDataException();
                        string stamp=xml.ReadElementContentAsString("span","");
                        if (stamp.Length>16 || !Regex.IsMatch(stamp,@"\A(?:#[0-9]{1,2}|[0-9]{2}:[0-9]{2}\.[0-9]{2}|−?[0-9]{1,3}\.[0-9]{2} s)\z"))
                            throw new InvalidDataException();
                        xml.ReadEndElement();
                        var note=xml.IsStartElement("p") ? Plain(xml.ReadElementContentAsString(),StepBook.NoteLimit) : "";
                        xml.ReadEndElement();
                        if (!xml.EOF) throw new InvalidDataException();
                        frames.Add(image.WithStamp(stamp));
                        steps.Add(n-1,n);
                        steps[n-1].Note=note;
                    }
                }
            }
            catch (XmlException ex) { throw new InvalidDataException("Invalid step data",ex); }
            catch (FormatException ex) { throw new InvalidDataException("Invalid step picture",ex); }
            stop.ThrowIfCancellationRequested();
            if (line==null || frames.Count==0) throw new InvalidDataException();
            return new GuideInput(frames.ToArray(),steps);
        }

        private static Frame ReadImage(string src,int ordinal)
        {
            if (src==null) throw new InvalidDataException();
            bool jpeg=src.StartsWith(Jpeg,StringComparison.Ordinal);
            string prefix=jpeg ? Jpeg : Png;
            if (!src.StartsWith(prefix,StringComparison.Ordinal) || src.Length-prefix.Length>ImageLimit) throw new InvalidDataException();
            byte[] bytes=Convert.FromBase64String(src.Substring(prefix.Length));
            if (bytes.Length<8) throw new InvalidDataException();
            using (var stream=new MemoryStream(bytes,false))
            {
                var decoder=jpeg
                    ? (BitmapDecoder)new JpegBitmapDecoder(stream,BitmapCreateOptions.DelayCreation,BitmapCacheOption.None)
                    : new PngBitmapDecoder(stream,BitmapCreateOptions.DelayCreation,BitmapCacheOption.None);
                var frame=decoder.Frames[0];
                if (decoder.Frames.Count!=1 || frame.PixelWidth>1280 || frame.PixelHeight>800)
                    throw new InvalidDataException();
                stream.Position=0;
                // Keep only the visible pixels. Notes and order changes should
                // never cause another lossy encode in the default format.
                using (var image=System.Drawing.Image.FromStream(stream,false,true))
                    return Frame.FromImage(image,ordinal,true);
            }
        }
    }
}
