using System.Windows;
using System.Windows.Media;

namespace KeyPaw
{
    internal static class PetMouse
    {
        private static readonly Geometry Shell = Shape("M 16,38 C 26,23 52,9 82,7 C 109,5 131,12 136,30 C 141,47 133,72 117,85 C 99,102 45,104 19,91 C 4,83 2,61 16,38 Z");
        private static readonly Geometry Surface = Shape("M 16,34 C 28,19 54,7 82,4 C 109,2 129,10 135,25 C 140,39 130,61 113,74 C 94,90 47,94 21,82 C 6,75 4,54 16,34 Z");
        private static readonly Geometry LeftButton = Shape("M 15,35 C 23,22 42,12 57,9 L 71,39 L 45,56 C 31,64 15,70 9,64 C 7,57 9,46 15,35 Z");
        private static readonly Geometry RightButton = Shape("M 63,8 C 88,0 116,4 129,16 C 136,22 137,30 134,35 C 128,43 110,49 96,48 L 78,41 Z");
        private static readonly Geometry Seam = Shape("M 59,8 L 73,38 M 10,65 C 17,71 34,63 45,57 L 72,41 M 82,42 C 94,49 117,48 132,36");
        private static readonly Brush Side = Gradient(Color.FromRgb(126, 159, 145), Color.FromRgb(53, 77, 74));
        private static readonly Brush Shadow = Brush(107, 41, 34, 27);
        private static readonly Brush Wheel = Brush(255, 30, 68, 65);
        private static readonly Brush Tread = Brush(255, 149, 187, 171);
        private static readonly Pen Border = new Pen(Brush(220, 44, 70, 66), 3.6);
        private static readonly Pen Detail = new Pen(Brush(160, 52, 84, 80), 2.4);

        internal static void Draw(DrawingContext drawing, PetTheme theme, double dx, double dy, MouseButtons button, double pulse, short wheel)
        {
            drawing.DrawEllipse(Shadow, null, new Point(934 + dx, 821 + dy), 71, 26);
            drawing.PushTransform(new TranslateTransform(863 + dx, 739 + dy));
            drawing.DrawGeometry(Side, Border, Shell);
            drawing.DrawGeometry(theme.MouseTop, Border, Surface);
            drawing.DrawGeometry(null, Detail, Seam);

            bool scrolling = button == MouseButtons.VerticalWheel || button == MouseButtons.HorizontalWheel;
            if (pulse > 0 && !scrolling)
            {
                drawing.PushOpacity(pulse);
                if (button == MouseButtons.Left)
                    drawing.DrawGeometry(theme.Accent, null, LeftButton);
                else if (button == MouseButtons.Right)
                    drawing.DrawGeometry(theme.Accent, null, RightButton);
                else
                    drawing.DrawEllipse(theme.Accent, null, new Point(99, 66), 15, 10);
                drawing.Pop();
            }

            drawing.PushTransform(new RotateTransform(-27, 74, 27));
            drawing.DrawRoundedRectangle(Wheel, null, new Rect(67, 13, 14, 29), 6, 6);
            double tick = scrolling && wheel != 0 ? pulse * (wheel < 0 ? 4 : -4) : 0;
            for (int index = 0; index < 3; index++)
                drawing.DrawRoundedRectangle(Tread, null, new Rect(70, 20 + 5 * index + tick, 8, 2), 1, 1);
            drawing.Pop();
            drawing.DrawEllipse(theme.Accent, null, new Point(111, 63), 5, 3);
            drawing.Pop();
        }

        internal static void DrawSignal(DrawingContext drawing, PetTheme theme, double dx, double dy, MouseButtons button, double pulse)
        {
            if (pulse <= 0)
                return;
            double x = 965 + dx;
            double y = 766 + dy - 32 * (1 - pulse);
            drawing.PushOpacity(pulse);
            if (button == MouseButtons.VerticalWheel || button == MouseButtons.HorizontalWheel)
                drawing.DrawEllipse(null, new Pen(theme.Accent, 5), new Point(x, y), 21, 13);
            else
            {
                drawing.DrawEllipse(null, new Pen(theme.Accent, 5), new Point(x, y), 16 + 15 * (1 - pulse), 11 + 9 * (1 - pulse));
                drawing.DrawEllipse(theme.Accent, null, new Point(x + 29, y - 12), 5, 5);
            }
            drawing.Pop();
        }

        private static Geometry Shape(string path)
        {
            var geometry = Geometry.Parse(path);
            geometry.Freeze();
            return geometry;
        }

        private static Brush Gradient(Color top, Color bottom)
        {
            var brush = new LinearGradientBrush(top, bottom, 95);
            brush.Freeze();
            return brush;
        }

        private static Brush Brush(byte alpha, byte red, byte green, byte blue)
        {
            var brush = new SolidColorBrush(Color.FromArgb(alpha, red, green, blue));
            brush.Freeze();
            return brush;
        }
    }
}
