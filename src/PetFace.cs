using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace KeyPaw
{
    internal sealed class PetFace
    {
        private static readonly Brush MouthShade = PetTheme.Gradient(PetTheme.ColorOf(0x342124), PetTheme.ColorOf(0x663741), 84);
        private static readonly Brush Tongue = PetTheme.Gradient(PetTheme.ColorOf(0xBF7386), PetTheme.ColorOf(0x8D465A), 90);
        private static readonly Brush Fang = PetTheme.Solid(0xF3E5D7, 245);
        private static readonly Geometry OpenMouth = PetTheme.Shape(
            "M -44,10 C -29,-12 -12,-14 0,-10 C 15,-14 32,-10 44,10 C 50,30 27,63 0,65 C -27,63 -50,31 -44,10 Z");
        private static readonly Geometry Teeth = PetTheme.Shape(
            "M -32,3 L -16,-3 Q -20,21 -27,17 Z M 17,-3 L 32,3 L 26,16 Q 21,19 17,-3 Z");
        private readonly Eyelid left, right;
        private readonly Pen lip;
        internal Point Mouth { get; private set; }

        internal PetFace(BitmapSource source, Int32Rect crop, Point sourceLeft, Point sourceRight, Point sourceMouth,
            Point leftEye, Point rightEye, Point mouth)
        {
            Mouth = mouth;
            double eyeScale = crop.Width / 860.0;
            left = new Eyelid(source, sourceLeft, leftEye, eyeScale);
            right = new Eyelid(source, sourceRight, rightEye, eyeScale);
            Color muzzle = Sample(source, sourceMouth, 12, 12);
            lip = PetTheme.Stroke(new SolidColorBrush(Shade(muzzle, 0.55)), 5);
        }

        internal void Draw(DrawingContext drawing, PetPose pose, bool glasses)
        {
            if (!glasses && pose.Eyelids > 0)
            {
                left.Draw(drawing, pose.Eyelids);
                right.Draw(drawing, pose.Eyelids);
            }

            if (pose.Yawn <= 0.01)
                return;
            drawing.PushOpacity(Math.Min(1, pose.Yawn * 4.5));
            drawing.PushTransform(new TranslateTransform(Mouth.X, Mouth.Y - 5));
            drawing.PushTransform(new ScaleTransform(0.63 + 0.37 * pose.Yawn, 0.12 + 0.88 * pose.Yawn));
            drawing.DrawGeometry(MouthShade, lip, OpenMouth);
            drawing.PushClip(OpenMouth);
            drawing.DrawEllipse(Tongue, null, new Point(1, 68), 34, 30);
            drawing.DrawGeometry(Fang, null, Teeth);
            drawing.Pop();
            drawing.Pop();
            drawing.Pop();
            drawing.Pop();
        }

        private static Color Sample(BitmapSource bitmap, Point center, int width, int height)
        {
            int x = Math.Max(0, Math.Min(bitmap.PixelWidth - width, (int)center.X - width / 2));
            int y = Math.Max(0, Math.Min(bitmap.PixelHeight - height, (int)center.Y - height / 2));
            var pixels = new byte[width * height * 4];
            bitmap.CopyPixels(new Int32Rect(x, y, width, height), pixels, width * 4, 0);
            int r = 0, g = 0, b = 0;
            for (int p = 0; p < pixels.Length; p += 4)
            {
                b += pixels[p];
                g += pixels[p + 1];
                r += pixels[p + 2];
            }
            int count = width * height;
            return Color.FromRgb((byte)(r / count), (byte)(g / count), (byte)(b / count));
        }

        private static Color Shade(Color color, double shade)
        {
            return Color.FromRgb((byte)(color.R * shade), (byte)(color.G * shade), (byte)(color.B * shade));
        }

        private sealed class Eyelid
        {
            private const double RadiusX = 62;
            private const double RadiusY = 52;
            private static readonly Brush Feather = MakeFeather();
            private readonly Point center;
            private readonly BitmapSource upperFur, lowerFur;
            private readonly Pen line;

            internal Eyelid(BitmapSource source, Point sourceEye, Point center, double scale)
            {
                this.center = center;
                int patchWidth = (int)(2 * RadiusX * scale);
                int patchHeight = (int)(58 * scale);
                upperFur = Patch(source, new Point(sourceEye.X, sourceEye.Y - 67 * scale), patchWidth, patchHeight);
                lowerFur = Patch(source, new Point(sourceEye.X, sourceEye.Y + 57 * scale), patchWidth, patchHeight);
                Color brow = Sample(source, new Point(sourceEye.X, sourceEye.Y - 49 * scale), (int)(36 * scale), (int)(20 * scale));
                line = PetTheme.Stroke(new SolidColorBrush(Shade(brow, 0.38)), 5.3);
            }

            internal void Draw(DrawingContext drawing, double closed)
            {
                if (closed < 0.015)
                    return;

                double x = center.X;
                double y = center.Y;
                double top = y - RadiusY;
                double bottom = y + RadiusY;
                double upperEdge = top + (RadiusY + 9) * closed;
                double lowerEdge = bottom - (RadiusY - 8) * closed;
                drawing.PushOpacityMask(Feather);
                DrawFold(drawing, upperFur, top, upperEdge, true);
                DrawFold(drawing, lowerFur, bottom, lowerEdge, false);
                if (closed > 0.78)
                {
                    var seam = new StreamGeometry();
                    using (var path = seam.Open())
                    {
                        path.BeginFigure(new Point(x - RadiusX + 11, upperEdge - 3), false, false);
                        path.QuadraticBezierTo(new Point(x, upperEdge + 14), new Point(x + RadiusX - 11, upperEdge - 3), true, false);
                    }
                    drawing.PushOpacity(Math.Min(1, (closed - 0.78) / 0.15));
                    drawing.DrawGeometry(null, line, seam);
                    drawing.Pop();
                }
                drawing.Pop();
            }

            private void DrawFold(DrawingContext drawing, BitmapSource fur, double outside, double edge, bool upper)
            {
                double left = center.X - RadiusX;
                double right = center.X + RadiusX;
                var shape = new StreamGeometry();
                using (var path = shape.Open())
                {
                    path.BeginFigure(new Point(left, outside), true, true);
                    path.LineTo(new Point(right, outside), true, false);
                    path.LineTo(new Point(right, edge - 5), true, false);
                    path.QuadraticBezierTo(new Point(center.X, edge + 14), new Point(left, edge - 5), true, false);
                }

                drawing.PushClip(shape);
                double top = upper ? outside : edge - 12;
                double bottom = upper ? edge + 12 : outside;
                drawing.DrawImage(fur, new Rect(left, top, 2 * RadiusX, Math.Max(1, bottom - top)));
                drawing.Pop();
            }

            private static BitmapSource Patch(BitmapSource source, Point center, int width, int height)
            {
                int x = Math.Max(0, Math.Min(source.PixelWidth - width, (int)center.X - width / 2));
                int y = Math.Max(0, Math.Min(source.PixelHeight - height, (int)center.Y - height / 2));
                var crop = new CroppedBitmap(source, new Int32Rect(x, y, width, height));
                crop.Freeze();
                return crop;
            }

            private static Brush MakeFeather()
            {
                var mask = new RadialGradientBrush();
                mask.GradientStops.Add(new GradientStop(Colors.Black, 0.74));
                mask.GradientStops.Add(new GradientStop(Colors.Transparent, 1));
                mask.Freeze();
                return mask;
            }
        }
    }
}
