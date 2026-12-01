using System;
using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace KeyPaw
{
    internal sealed class TypingStats
    {
        internal const int WindowSeconds = 10;
        private static readonly Typeface LabelFont = new Typeface(new FontFamily("Segoe UI, Microsoft YaHei UI"),
            FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);
        private static readonly Typeface NumberFont = new Typeface(new FontFamily("Cascadia Mono, Consolas"),
            FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);
        private readonly int[] counts = new int[WindowSeconds];
        private readonly long[] seconds = new long[WindowSeconds];
        private readonly int[] snapshot = new int[WindowSeconds];
        private long total;
        private int rate;
        private long renderedTotal = -1;
        private int renderedRate = -1;
        private double renderedDpi;
        private PetTheme renderedTheme;
        private DrawingGroup panel;

        internal bool NeedsRefresh(double now)
        {
            return now < lastTap + WindowSeconds;
        }

        private double lastTap = double.NegativeInfinity;

        internal void Tap(double now)
        {
            long second = (long)now;
            int slot = (int)(second % WindowSeconds);
            if (seconds[slot] != second)
            {
                counts[slot] = 0;
                seconds[slot] = second;
            }

            counts[slot]++;
            total++;
            lastTap = now;
        }

        internal void ResetWindow()
        {
            lastTap = double.NegativeInfinity;
            Array.Clear(counts, 0, counts.Length);
        }

        internal void Draw(DrawingContext drawing, PetTheme theme, double now, double dpi)
        {
            UpdateSnapshot((long)now);
            if (panel == null || renderedTheme != theme || renderedTotal != total || renderedRate != rate || renderedDpi != dpi)
            {
                renderedTheme = theme;
                renderedTotal = total;
                renderedRate = rate;
                renderedDpi = dpi;
                panel = new DrawingGroup();
                using (DrawingContext layer = panel.Open())
                    DrawPanel(layer, theme, dpi);
                panel.Freeze();
            }

            drawing.DrawDrawing(panel);
            DrawChart(drawing, theme);
        }

        private void UpdateSnapshot(long now)
        {
            int sum = 0;
            for (int i = 0; i < WindowSeconds; i++)
            {
                long second = now - WindowSeconds + 1 + i;
                int slot = second >= 0 ? (int)(second % WindowSeconds) : -1;
                int count = slot >= 0 && seconds[slot] == second ? counts[slot] : 0;
                snapshot[i] = count;
                sum += count;
            }
            rate = sum * (60 / WindowSeconds);
        }

        private void DrawPanel(DrawingContext drawing, PetTheme theme, double dpi)
        {
            drawing.DrawRoundedRectangle(PetTheme.Shadow, null, new Rect(158, 24, 938, 126), 31, 31);
            drawing.DrawRoundedRectangle(theme.Panel, theme.Border, new Rect(158, 17, 938, 125), 31, 31);
            drawing.DrawRoundedRectangle(theme.Accent, null, new Rect(181, 51, 6, 57), 3, 3);
            drawing.DrawLine(theme.Border, new Point(469, 37), new Point(469, 122));
            drawing.DrawLine(theme.Border, new Point(764, 37), new Point(764, 122));
            DrawText(drawing, "实时 KPM", 30, LabelFont, theme.Accent, 207, 32, dpi);
            DrawText(drawing, rate.ToString(CultureInfo.InvariantCulture), 54, NumberFont, PetTheme.Text, 207, 63, dpi);
            DrawText(drawing, "本次敲击", 30, LabelFont, PetTheme.Muted, 506, 32, dpi);
            DrawText(drawing, CompactTotal(), 54, NumberFont, PetTheme.Text, 505, 63, dpi);
            DrawText(drawing, "近 10 秒", 30, LabelFont, PetTheme.Muted, 804, 34, dpi);
        }

        private string CompactTotal()
        {
            if (total >= 1000000)
                return (total / 1000000.0).ToString("0.0", CultureInfo.InvariantCulture) + "M";
            if (total >= 10000)
                return (total / 1000.0).ToString("0.0", CultureInfo.InvariantCulture) + "K";
            return total.ToString("N0", CultureInfo.InvariantCulture);
        }

        private void DrawChart(DrawingContext drawing, PetTheme theme)
        {
            int peak = 4;
            foreach (int count in snapshot)
                peak = Math.Max(peak, count);

            for (int i = 0; i < snapshot.Length; i++)
            {
                double x = 805 + i * 24;
                double height = Math.Max(4, 49.0 * snapshot[i] / peak);
                Brush ink = snapshot[i] == 0 ? theme.AccentFaint : theme.Accent;
                drawing.DrawRoundedRectangle(ink, null, new Rect(x, 120 - height, 14, height), 5, 5);
            }
        }

        private static void DrawText(DrawingContext drawing, string value, double size, Typeface type,
            Brush ink, double x, double y, double dpi)
        {
            var text = new FormattedText(value, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, type, size, ink, dpi);
            drawing.DrawText(text, new Point(x, y));
        }
    }
}
