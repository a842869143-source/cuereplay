using System;
using System.Drawing;
using System.Linq;
using System.Windows;

namespace CueReplay
{
    // Controlled counterexamples for the three-frame heuristic. No user clips or models.
    internal static class Study
    {
        private const int Count = 48;
        private static Frame Picture(int scenario, int index, bool show)
        {
            using (var image = new Bitmap(240,140))
            using (var g = Graphics.FromImage(image))
            {
                g.Clear(Color.FromArgb(28,52,77));
                g.FillRectangle(Brushes.SteelBlue, 0, 38, 240, 76);
                g.FillRectangle(Brushes.MidnightBlue, 0, 115, 240, 25);
                if (scenario >= 2)
                {
                    g.FillEllipse(Brushes.LightSteelBlue, 4 + (index * 4) % 212, 47, 27, 23);
                    g.FillRectangle(Brushes.AliceBlue, 14, 122, 42 + index, 6);
                }
                if (scenario == 3)
                {
                    g.FillRectangle(Brushes.SlateBlue, (index*19)%240 - 80, 31, 80, 84);
                    if (index == 15 || index == 16) g.FillRectangle(Brushes.LightYellow, 8, 3, 66, 30);
                }
                // Same location, unrelated alert. A box cannot identify the desired event.
                if (scenario == 5 && (index == 12 || index == 13))
                    g.FillRectangle(Brushes.White, 185, 3, 53, 30);
                // Held back until the selection code was fixed. More competing
                // states than the UI can offer, in one changing corner.
                if (scenario == 6)
                {
                    var colors = new[] { Brushes.White, Brushes.DarkRed, Brushes.DodgerBlue,
                        Brushes.ForestGreen, Brushes.Violet, Brushes.SandyBrown };
                    g.FillRectangle(colors[index/8],185,3,53,30);
                    g.FillRectangle(Brushes.Black,185,23,9+index%8*6,6);
                }
                // Additional fixtures after adopting the brief-change heuristic.
                // Success is not guaranteed. Include collisions and low contrast.
                if (scenario >= 7 && scenario <= 9)
                {
                    g.FillRectangle(Brushes.DarkSlateGray, 184, 2, 53, 32);
                    for (int x = 0; x < 4; ++x)
                    {
                        int level = (index*19 + x*73) % 130;
                        using (var tile = new SolidBrush(Color.FromArgb(70+level, 75+level, 90+level)))
                            g.FillRectangle(tile,185+x*11, 4+(index+x)%7, 7, 12);
                    }
                    if (index == 4 || index == 17 || index == 31)
                        g.FillRectangle(Brushes.WhiteSmoke, 191, 6, 36, 16);
                }
                // Held out after the v0.4 suggestion rule and peak search were fixed.
                // Smoothly changing color and an abrupt page change are confounders.
                if (scenario == 10)
                {
                    int value=32+index*4;
                    using (var shade=new SolidBrush(Color.FromArgb(value,value,value)))
                        g.FillRectangle(shade,184,2,53,32);
                    g.FillRectangle(Brushes.MidnightBlue,190,21,index%42+1,5);
                }
                if (scenario == 11)
                {
                    g.FillRectangle(index<21 ? Brushes.Navy : Brushes.Gainsboro,184,2,53,32);
                    g.FillRectangle(index<21 ? Brushes.SlateGray : Brushes.DarkGray,188+index%15,8,14,15);
                }
                if (show)
                {
                    if (scenario == 0) g.FillRectangle(Brushes.OrangeRed, 13, 12, 214, 116);
                    else if (scenario == 4) g.FillRectangle(Brushes.Coral, 141, 9, 8, 6);
                    else if (scenario == 7) g.FillRectangle(Brushes.OrangeRed, 192, 8, 34, 17);
                    else if (scenario == 8)
                    {
                        using (var ghost = new SolidBrush(Color.FromArgb(55, 255, 220, 95)))
                            g.FillRectangle(ghost, 192, 8, 34, 17);
                    }
                    else if (scenario == 9) g.FillRectangle(Brushes.WhiteSmoke, 191, 6, 36, 16);
                    else if (scenario == 10) g.FillRectangle(Brushes.MediumSeaGreen,194,9,21,10);
                    else if (scenario == 11) g.FillRectangle(Brushes.OrangeRed,215,12,12,6);
                    else g.FillRectangle(Brushes.Gold, 192, 8, 34, 17);
                }
                return Frame.FromImage(image, index*250L);
            }
        }

        // The first implementation ranked global RGB differences with a spacing bonus.
        private static int[] Global(Frame[] frames)
        {
            int last = frames.Length - 1, a = 0, b = last / 2, guard = frames.Length / 12;
            double best = double.NegativeInfinity;
            var end = frames.Select(f => f.Difference(frames[last])).ToArray();
            for (int j = guard; j <= last-guard; j++)
            for (int i = 0; i <= j-guard; i++)
            {
                double d = frames[i].Difference(frames[j]);
                double spread = (j - i) * (last - j) * 4.0 / (last * last);
                double score = Math.Min(d,end[j]) + .45 * (d + end[i] + end[j]) + .12 * spread;
                if (score > best) { best = score; a = i; b = j; }
            }
            return new[]{a,b,last};
        }

        public static void Run()
        {
            var labels = new[] {"large flash", "small banner", "banner + motion",
                                "competing flash + motion", "tiny indicator", "same-area interference", "busy corner",
                                "ticker + solid", "ticker + translucent", "ticker + lookalike",
                                "fade and progress", "cut and small warning"};
            Console.WriteLine("fixture | even | global | current | marked area | v0.3 any | v0.4 any | gained | lost | peak triplet | cases");
            for (int scenario=0; scenario<labels.Length; scenario++)
            {
                var plain = Enumerable.Range(0,Count).Select(i => Picture(scenario,i,false)).ToArray();
                var changed = Enumerable.Range(0,Count).Select(i => Picture(scenario,i,true)).ToArray();
                var mask = new Redaction();
                var region = scenario == 4 ? new Rect(.55,.02,.13,.13) : new Rect(.77,.02,.2,.19);
                var normal = plain.Select(x=>mask.Signature(x,region)).ToArray();
                var inside = changed.Select(x=>mask.Signature(x,region)).ToArray();
                int even = 0, global = 0, current = 0, marked = 0, offered = 0, cases = 0, previous = 0, gained = 0, lost = 0;
                int peakHits=0;
                foreach (int length in new[] {1,2,4})
                for (int start=1; start+length<=Count-1; start++)
                {
                    var frames = (Frame[])plain.Clone();
                    Array.Copy(changed, start, frames, start, length);
                    Func<int,bool> eventVisible = n => n>=start && n<start+length;
                    if (new[]{0,Count/2-1,Count-1}.Any(eventVisible)) even++;
                    if (Global(frames).Any(eventVisible)) global++;
                    int[] picks = Board.Choose(frames);
                    if (picks.Any(eventVisible)) current++;
                    var local = (byte[][])normal.Clone();
                    Array.Copy(inside, start, local, start, length);
                    var suggestions = Board.Alternatives(local);
                    if (suggestions[0].Any(eventVisible)) marked++;
                    var baseline=Board.Alternatives(local, false);
                    if (!suggestions[0].SequenceEqual(baseline[0]))
                        throw new InvalidOperationException("The first suggestion changed");
                    var activity=new FrameActivity(Count,true,i=>local[i]);
                    int peak=activity.Largest(0,Count-1);
                    if (peak>=0)
                    {
                        var playback=new FrameRun(Count);
                        playback.Seek(peak);
                        if (playback.Triplet().Any(eventVisible)) peakHits++;
                    }
                    bool oldHit = baseline.Any(set=>set.Any(eventVisible));
                    bool newHit = suggestions.Any(set=>set.Any(eventVisible));
                    if (oldHit) previous++;
                    if (newHit) offered++;
                    if (oldHit && !newHit) lost++;
                    if (newHit && !oldHit) gained++;
                    if (suggestions.Length > 3 || suggestions.Any(s => s[0] >= s[1] || s[1] >= s[2] || s[2] != Count-1))
                        throw new InvalidOperationException("Unexpected suggestion bounds");
                    if (picks.Length != 3 || picks[0]>=picks[1] || picks[1]>=picks[2] || picks[2] != Count-1)
                        throw new InvalidOperationException("Lost frame ordering or final position");
                    cases++;
                }
                if (cases!=134 || previous+gained-lost!=offered || marked>offered)
                    throw new InvalidOperationException("Inconsistent placement counts");
                Console.WriteLine("{0} | {1} | {2} | {3} | {4} | {5} | {6} | {7} | {8} | {9} | {10}",
                    labels[scenario],even,global,current,marked,previous,offered,gained,lost,peakHits,cases);
            }
        }
    }
}
