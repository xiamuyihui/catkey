using System;
using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace KeyPaw
{
    internal sealed class InputBubbles
    {
        private const double Lifetime = 1.26;
        private const double JoinWindow = 0.44;
        private const int TextLimit = 12;
        private static readonly Typeface Type = new Typeface(new FontFamily("Segoe UI, Microsoft YaHei UI"), FontStyles.Normal,
            FontWeights.SemiBold, FontStretches.Normal);
        private Bubble keyboard;
        private Bubble mouse;
        private bool keyBurst;
        private int mouseCount;
        private string mouseLabel;

        internal void Key(string label, bool printable, double now)
        {
            if (string.IsNullOrEmpty(label))
                return;

            bool insertSpace = label == "空格" && keyBurst && keyboard != null && now - keyboard.Updated <= JoinWindow;
            bool merge = (printable || insertSpace) && keyBurst && keyboard != null && now - keyboard.Updated <= JoinWindow;
            if (merge)
            {
                string combined = keyboard.Text + (insertSpace ? " " : label);
                var characters = new StringInfo(combined);
                keyboard.Update(characters.LengthInTextElements > TextLimit
                    ? characters.SubstringByTextElements(characters.LengthInTextElements - TextLimit) : combined, now);
            }
            else
                keyboard = new Bubble(label, now);
            keyBurst = printable || insertSpace;
        }

        internal void Mouse(string label, double now)
        {
            if (mouse != null && mouseLabel == label && now - mouse.Updated <= JoinWindow)
            {
                mouseCount = Math.Min(99, mouseCount + 1);
                mouse.Update(label + " ×" + mouseCount.ToString(CultureInfo.InvariantCulture), now);
            }
            else
            {
                mouseLabel = label;
                mouse = new Bubble(label, now);
                mouseCount = 1;
            }
        }

        internal void ClearKeyboard()
        {
            keyboard = null;
            keyBurst = false;
        }

        internal void Clear()
        {
            ClearKeyboard();
            mouse = null;
            mouseLabel = null;
        }

        internal bool IsActive(double now)
        {
            if (keyboard != null && now - keyboard.Updated >= Lifetime)
                ClearKeyboard();
            if (mouse != null && now - mouse.Updated >= Lifetime)
            {
                mouse = null;
                mouseLabel = null;
            }
            return keyboard != null || mouse != null;
        }

        internal void Draw(DrawingContext drawing, PetTheme theme, double now, double pixelsPerDip, double offset)
        {
            if (keyboard != null)
                DrawBubble(drawing, theme, keyboard, now, pixelsPerDip, offset, 51, 730, PetTheme.Text);
            if (mouse != null)
                DrawBubble(drawing, theme, mouse, now, pixelsPerDip, offset, 845, 357, theme.Accent);
        }

        private static void DrawBubble(DrawingContext drawing, PetTheme theme, Bubble bubble, double now,
            double pixelsPerDip, double offset, double x, double maxWidth, Brush ink)
        {
            double elapsed = now - bubble.Updated;
            if (elapsed >= Lifetime)
                return;
            double entrance = Math.Min(1, (now - bubble.Created + 0.014) / 0.20);
            double fade = Math.Min(1, (Lifetime - elapsed) / 0.48);
            double lift = 1 - (1 - entrance) * (1 - entrance);
            double top = 111 + offset - 49 * lift - 29 * (1 - fade);

            FormattedText text = bubble.Layout(ink, maxWidth, pixelsPerDip);
            double width = Math.Min(maxWidth, Math.Max(115, text.WidthIncludingTrailingWhitespace + 68));
            double height = 76;
            drawing.PushOpacity(Math.Min(1, entrance * 2.8) * fade);
            drawing.DrawRoundedRectangle(PetTheme.Shadow, null, new Rect(x + 4, top + 7, width, height), 23, 23);
            drawing.DrawRoundedRectangle(theme.Panel, theme.Border, new Rect(x, top, width, height), 23, 23);
            drawing.DrawRoundedRectangle(ink, null, new Rect(x + 15, top + 24, 4, 28), 2, 2);
            drawing.DrawText(text, new Point(x + 7 + (width - text.WidthIncludingTrailingWhitespace) / 2,
                top + (height - text.Height) / 2 - 2));
            drawing.Pop();
        }

        private sealed class Bubble
        {
            internal readonly double Created;
            internal string Text;
            internal double Updated;
            private double lastDpi;
            private FormattedText formatted;
            private Brush lastInk;

            internal Bubble(string text, double now)
            {
                Created = now;
                Update(text, now);
            }

            internal void Update(string text, double now)
            {
                Text = text;
                Updated = now;
                formatted = null;
            }

            internal FormattedText Layout(Brush ink, double maxWidth, double pixelsPerDip)
            {
                if (formatted == null || lastDpi != pixelsPerDip || lastInk != ink)
                {
                    lastDpi = pixelsPerDip;
                    lastInk = ink;
                    formatted = new FormattedText(Text, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight,
                        Type, 48, ink, pixelsPerDip)
                    {
                        MaxTextWidth = maxWidth - 66,
                        MaxLineCount = 1,
                        Trimming = TextTrimming.CharacterEllipsis
                    };
                }
                return formatted;
            }
        }
    }
}
