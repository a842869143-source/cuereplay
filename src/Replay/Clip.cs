using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Threading;
using Windows.Foundation;
using Windows.Media.Editing;
using Windows.Storage;
using Windows.Storage.Streams;

namespace CueReplay
{
    // Only the selected local MP4 is passed to Windows' built-in decoder. No sound is played.
    internal static class Clip
    {
        public const int MaxSeconds = 300;

        public static long[] Times(long start, long end, int limit)
        {
            if (start < 0 || end <= start || end > MaxSeconds * 1000 || limit < 1 || limit > Ring.MaximumFrames)
                throw new ArgumentOutOfRangeException();
            int count = (int)Math.Min(limit, Math.Max(1, (end - start + 249) / 250));
            var times = new long[count];
            for (int i = 0; i < count; i++)
                times[i] = start + (end - start) * (2 * i + 1) / (2 * count);
            return times;
        }

        private static T Get<T>(IAsyncOperation<T> operation, CancellationToken stop)
        {
            var clock = Stopwatch.StartNew();
            while (operation.Status == AsyncStatus.Started)
            {
                if (stop.IsCancellationRequested || clock.ElapsedMilliseconds > 20000)
                {
                    operation.Cancel();
                    stop.ThrowIfCancellationRequested();
                    throw new TimeoutException();
                }
                Thread.Sleep(8);
            }
            try { return operation.GetResults(); }
            finally { operation.Close(); }
        }

        public static Board Open(string path, long? endAt, bool overview, CancellationToken stop)
        {
            stop.ThrowIfCancellationRequested();
            if (string.IsNullOrEmpty(path) || path.StartsWith(@"\\") ||
                !string.Equals(Path.GetExtension(path), ".mp4", StringComparison.OrdinalIgnoreCase) ||
                new FileInfo(path).Length > 1024L * 1024 * 1024)
                throw new InvalidDataException("Local MP4 up to 1 GiB required.");
            var file = Get(StorageFile.GetFileFromPathAsync(Path.GetFullPath(path)), stop);
            var media = new MediaComposition();
            var clip = Get(MediaClip.CreateFromFileAsync(file), stop);
            var spec = clip.GetVideoEncodingProperties();
            long duration = (long)clip.OriginalDuration.TotalMilliseconds;
            if (duration < 50 || duration > MaxSeconds*1000 || spec.Width < 1 || spec.Height < 1 ||
                (long)spec.Width * spec.Height > 16777216)
                throw new InvalidDataException("Unsupported duration or dimensions.");
            long end = Math.Min(duration, endAt ?? duration);
            long start = endAt.HasValue ? Math.Max(0, end - Ring.Duration) : 0;
            bool preview = overview && duration > Ring.Duration;
            long[] samples = Times(start, end, preview ? 10 : Ring.MaximumFrames);
            var times = new List<TimeSpan>();
            foreach (long ms in samples) times.Add(TimeSpan.FromMilliseconds(ms));
            double scale = Math.Min(1, Math.Min((preview ? 320.0 : 1152.0) / spec.Width,
                                                 (preview ? 200.0 : 720.0) / spec.Height));
            int width = Math.Max(2, (int)(spec.Width * scale / 2)*2);
            int height = Math.Max(2, (int)(spec.Height * scale / 2)*2);
            media.Clips.Add(clip);
            try
            {
                var thumbnails = Get(media.GetThumbnailsAsync(times, width, height,
                    VideoFramePrecision.NearestFrame), stop);
                try
                {
                    if (thumbnails.Count != samples.Length) throw new InvalidDataException("Incomplete clip");
                    var frames = new Frame[samples.Length];
                    for (int i = 0; i < frames.Length; i++)
                    {
                        stop.ThrowIfCancellationRequested();
                        var stream = thumbnails[i];
                        if (stream.Size == 0 || stream.Size > 5242880) throw new InvalidDataException();
                        using (var input = stream.GetInputStreamAt(0))
                        using (var reader = new DataReader(input))
                        {
                            uint length = Get<uint>(reader.LoadAsync((uint)stream.Size), stop);
                            if (length != stream.Size) throw new EndOfStreamException();
                            byte[] bytes = new byte[length];
                            reader.ReadBytes(bytes);
                            using (var buffer = new MemoryStream(bytes, false))
                            using (var image = Image.FromStream(buffer))
                                frames[i] = Frame.FromImage(image, samples[i]);
                        }
                    }
                    return new Board(frames, end, false, true);
                }
                finally
                {
                    foreach (var thumb in thumbnails) if (thumb != null) thumb.Dispose();
                }
            }
            finally { media.Clips.Clear(); }
        }
    }
}
