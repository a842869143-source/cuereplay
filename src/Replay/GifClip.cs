using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace CueReplay
{
    // A clip receives only already-covered pixels. WIC handles palette selection
    // and LZW. Keep the compressed image blocks for exact playback and retiming
    // without retaining a second buffer of full-resolution frames.
    internal sealed class GifClip
    {
        private readonly int first, last, stride;
        private readonly byte[][] images;
        private readonly int bodyBytes;
        internal readonly int Width, Height;
        internal int Count { get { return images.Length; } }

        internal static BitmapSource Crop(BitmapSource masked, Rect region)
        {
            if (region.IsEmpty) return masked;
            region.Intersect(new Rect(0,0,1,1));
            if (region.IsEmpty || !(region.Width>0 && region.Height>0)) throw new ArgumentOutOfRangeException("region");
            int w=masked.PixelWidth,h=masked.PixelHeight;
            int x=Math.Max(0,Math.Min(w-1,(int)Math.Floor(region.Left*w)));
            int y=Math.Max(0,Math.Min(h-1,(int)Math.Floor(region.Top*h)));
            int right=Math.Max(x+1,Math.Min(w,(int)Math.Ceiling(region.Right*w)));
            int bottom=Math.Max(y+1,Math.Min(h,(int)Math.Ceiling(region.Bottom*h)));
            var crop=new CroppedBitmap(masked,new Int32Rect(x,y,right-x,bottom-y));
            crop.Freeze();
            return crop;
        }

        internal GifClip(int first, int last, int edge, bool alternate, Rect region,
            Func<int,BitmapSource> masked, CancellationToken token)
        {
            if (first<0 || last<=first || last>=Ring.MaximumFrames) throw new ArgumentOutOfRangeException("last");
            if (edge!=320 && edge!=640 && edge!=960) throw new ArgumentOutOfRangeException("edge");
            this.first=first;
            this.last=last;
            stride=alternate?2:1;
            images=new byte[(last-first+stride-1)/stride+1][];
            for (int i=0;i<Count;++i)
            {
                token.ThrowIfCancellationRequested();
                var picture=Crop(masked(SourceIndex(i)),region);
                token.ThrowIfCancellationRequested();
                if (i==0)
                {
                    // The first selected sample sets the canvas. Preserve the
                    // shape of differently sized images with opaque black bars.
                    double scale=Math.Min(1,(double)edge/Math.Max(picture.PixelWidth,picture.PixelHeight));
                    Width=Math.Max(1,(int)Math.Round(picture.PixelWidth*scale));
                    Height=Math.Max(1,(int)Math.Round(picture.PixelHeight*scale));
                }
                images[i]=Compress(picture,token);
                bodyBytes+=images[i].Length-14+8; // drop the header/trailer, add graphic control
                if (bodyBytes>64*1024*1024) throw new InvalidDataException("GIF size limit");
            }
            token.ThrowIfCancellationRequested();
        }

        internal int SourceIndex(int index) { return Math.Min(last,first+stride*index); }

        private static int Clock(int frames, int rate)
        {
            if (rate!=1 && rate!=2 && rate!=4 && rate!=8) throw new ArgumentOutOfRangeException("rate");
            return (frames*100+rate/2)/rate;
        }

        internal int Centiseconds(int rate) { return Clock(last-first+1,rate); }
        internal int Delay(int index,int rate)
        {
            // Preserve total duration when dropping intermediate samples.
            // Rounding endpoints also gives alternating 12/13 cs at 8 fps.
            int next=index+1==Count?last+1:SourceIndex(index+1);
            return Clock(next-first,rate)-Clock(SourceIndex(index)-first,rate);
        }

        private byte[] Compress(BitmapSource picture,CancellationToken token)
        {
            double scale=Math.Min((double)Width/picture.PixelWidth,(double)Height/picture.PixelHeight);
            if (scale!=1)
            {
                int w=Math.Max(1,(int)Math.Round(picture.PixelWidth*scale));
                int h=Math.Max(1,(int)Math.Round(picture.PixelHeight*scale));
                picture=new TransformedBitmap(picture,new ScaleTransform((double)w/picture.PixelWidth,(double)h/picture.PixelHeight));
            }
            int x=(Width-picture.PixelWidth)/2, y=(Height-picture.PixelHeight)/2;
            var pixels=new byte[Width*Height*4];
            var rgb=new FormatConvertedBitmap(picture,PixelFormats.Bgr32,null,0);
            rgb.CopyPixels(Int32Rect.Empty,pixels,Width*4,(y*Width+x)*4);
            var flat=BitmapSource.Create(Width,Height,96,96,PixelFormats.Bgr32,null,pixels,Width*4);
            var colors=new List<Color>(new BitmapPalette(flat,255).Colors);
            colors.Insert(0,Colors.Black);
            var table=new BitmapPalette(colors);
            var converted=new FormatConvertedBitmap(flat,PixelFormats.Indexed8,table,0);
            var indices=new byte[Width*Height];
            converted.CopyPixels(indices,Width,0);
            // Reserve exact black even if the quantizer would dither the mask.
            for (int i=0,j=0;i<indices.Length;++i,j+=4)
                if ((pixels[j]|pixels[j+1]|pixels[j+2])==0) indices[i]=0;
            token.ThrowIfCancellationRequested();
            var indexed=BitmapSource.Create(Width,Height,96,96,PixelFormats.Indexed8,table,indices,Width);
            var encoder=new GifBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(indexed));
            using (var stream=new MemoryStream())
            {
                encoder.Save(stream);
                var gif=stream.ToArray();
                // Only trusted, newly encoded, opaque, local-palette WIC
                // frames enter the assembler. Fail closed on another layout.
                if (gif.Length<25 || (gif[10]&128)!=0 || gif[13]!=0x2c ||
                    (gif[22]&128)==0 || gif[gif.Length-1]!=0x3b)
                    throw new InvalidDataException("Unexpected GIF frame");
                return gif;
            }
        }

        internal BitmapSource Preview(int index)
        {
            using (var stream=new MemoryStream(images[index],false))
            {
                return new GifBitmapDecoder(stream,BitmapCreateOptions.PreservePixelFormat,
                    BitmapCacheOption.OnLoad).Frames[0];
            }
        }

        internal int Length(bool loop) { return 13+(loop?19:0)+bodyBytes+1; }

        // WPF's GIF writer ignores frame-level metadata. Assemble GIF89a
        // control blocks explicitly around the same local tables and image
        // bytes the user previewed, with no source text, path or metadata.
        internal byte[] Encode(int rate,bool loop,CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            using (var output=new MemoryStream(Length(loop)))
            using (var writer=new BinaryWriter(output))
            {
                writer.Write(Encoding.ASCII.GetBytes("GIF89a"));
                writer.Write(images[0],6,7);
                if (loop)
                {
                    writer.Write(new byte[]{0x21,0xff,11});
                    writer.Write(Encoding.ASCII.GetBytes("NETSCAPE2.0"));
                    writer.Write(new byte[]{3,1,0,0,0});
                }
                for (int i=0;i<Count;++i)
                {
                    token.ThrowIfCancellationRequested();
                    writer.Write(new byte[]{0x21,0xf9,4,4});
                    writer.Write((ushort)Delay(i,rate));
                    writer.Write((ushort)0);
                    writer.Write(images[i],13,images[i].Length-14);
                }
                writer.Write((byte)0x3b);
                writer.Flush();
                if (output.Length!=Length(loop)) throw new InvalidDataException("Unexpected GIF length");
                return output.GetBuffer();
            }
        }
    }
}
