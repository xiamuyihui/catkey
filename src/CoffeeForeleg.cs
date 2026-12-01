using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace KeyPaw
{
    // Shoulder, elbow and wrist share the same silhouette. The distal fur, wrist and toes
    // are sampled in one rigid coordinate system from the original raised-foreleg photo.
    internal sealed class CoffeeForeleg
    {
        private const double Scale = 2.0 / 3.0;
        private const double PawX = 253, PawY = 313;
        private const double DirX = .849, DirY = -.528;
        private static readonly Point Shoulder = new Point(110, 218);
        private readonly byte[] distal, upper;
        private BitmapSource cached;
        private Rect bounds;
        private Point lastPaw;
        private double lastReach, lastLift;
        private static readonly Rect Source = new Rect(0, 0, 768, 512);
        private static readonly Rect Crop = new Rect(74, 275, 225, 168);
        private static readonly Geometry DistalOutline = PetTheme.Shape(
            "M 82,409 C 72,388 93,359 124,342 C 151,328 183,310 207,303 " +
            "C 218,297 225,286 240,283 C 260,277 279,288 287,302 " +
            "C 298,319 289,337 274,343 C 260,350 246,351 238,347 " +
            "C 204,371 172,406 136,425 C 109,438 86,433 82,409 Z");

        internal CoffeeForeleg(BitmapSource photo)
        {
            var visual = new DrawingVisual();
            using (var d = visual.RenderOpen())
            {
                d.PushTransform(new TranslateTransform(-Crop.X, -Crop.Y));
                d.PushClip(DistalOutline);
                d.DrawImage(photo, Source);
                d.Pop();
                d.Pop();
            }
            var cut = new RenderTargetBitmap((int)Crop.Width, (int)Crop.Height, 96, 96, PixelFormats.Pbgra32);
            cut.Render(visual);
            cut.Freeze();
            distal = Pixels(cut);
            upper = Pixels(photo);
        }

        private static byte[] Pixels(BitmapSource source)
        {
            var image = new FormatConvertedBitmap(source, PixelFormats.Pbgra32, null, 0);
            var data = new byte[image.PixelWidth * image.PixelHeight * 4];
            image.CopyPixels(data, image.PixelWidth * 4, 0);
            return data;
        }

        internal void Draw(DrawingContext drawing, Point paw, double reach, double lift)
        {
            if (cached == null || paw != lastPaw || reach != lastReach || lift != lastLift)
            {
                Point elbow = new Point(88 - 30 * reach + 66 * lift * lift,
                    268 - 19 * reach + 13 * Math.Sin(Math.PI * lift) + 6 * lift);
                Render(elbow, paw);
                lastPaw = paw;
                lastReach = reach;
                lastLift = lift;
            }
            drawing.DrawImage(cached, bounds);
        }

        private void Render(Point elbow, Point paw)
        {
            Vector upperAxis = Shoulder - elbow, lowerAxis = paw - elbow;
            double upperLength = upperAxis.Length, lowerLength = lowerAxis.Length;
            upperAxis /= upperLength;
            lowerAxis /= lowerLength;
            int left = (int)Math.Floor(Math.Min(Shoulder.X, Math.Min(elbow.X, paw.X))) - 38;
            int top = (int)Math.Floor(Math.Min(Shoulder.Y, Math.Min(elbow.Y, paw.Y))) - 38;
            int width = (int)Math.Ceiling(Math.Max(Shoulder.X, Math.Max(elbow.X, paw.X))) - left + 38;
            int height = (int)Math.Ceiling(Math.Max(Shoulder.Y, Math.Max(elbow.Y, paw.Y))) - top + 38;
            var output = new byte[width * height * 4];
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    double dx = x + left + .5 - elbow.X, dy = y + top + .5 - elbow.Y;
                    int p = (y * width + x) * 4;
                    double along = dx * upperAxis.X + dy * upperAxis.Y;
                    double side = dy * upperAxis.X - dx * upperAxis.Y;
                    double cap = along - Math.Min(upperLength, Math.Max(0, along));
                    double distance = Math.Sqrt(cap * cap + side * side);
                    double radius = 26 + 7 * IdleMotion.Ease(along / upperLength);
                    double coverage = IdleMotion.Ease((radius - distance) / 11.0);
                    if (coverage > 0)
                    {
                        // Rotate an unscaled shoulder texture about the elbow. Its outer fur
                        // blends into the chest; the centre of the joint stays fully covered.
                        const double ux = .05, uy = -.99875;
                        double sx = Mirror(116 + (ux * along - uy * side) / Scale, 89, 154);
                        double sy = Mirror(383 + (uy * along + ux * side) / Scale, 304, 414);
                        coverage *= 1 - .65 * IdleMotion.Ease(along / upperLength);
                        Over(upper, 768, 512, sx, sy, coverage, output, p);
                    }

                    double fore = dx * lowerAxis.X + dy * lowerAxis.Y;
                    if (fore < -20) continue;
                    double across = dy * lowerAxis.X - dx * lowerAxis.Y;
                    double fromPaw = fore - lowerLength;
                    double fx = PawX + (DirX * fromPaw - DirY * across) / Scale - Crop.X;
                    double fy = PawY + (DirY * fromPaw + DirX * across) / Scale - Crop.Y;
                    // Blend only at the elbow. In wrist and toe pixels the photograph is rigid.
                    double cuff = IdleMotion.Ease((fore + 17) / Math.Min(45, lowerLength));
                    double jointWidth = 18 + 22 * IdleMotion.Ease((fore + 10) / 33);
                    cuff *= IdleMotion.Ease((jointWidth - Math.Abs(across)) / 7.0);
                    Over(distal, (int)Crop.Width, (int)Crop.Height, fx, fy, cuff, output, p);
                }
            cached = BitmapSource.Create(width, height, 96, 96, PixelFormats.Pbgra32, null, output, width * 4);
            cached.Freeze();
            bounds = new Rect(left, top, width, height);
        }

        private static double Mirror(double value, double low, double high)
        {
            double span = high - low;
            double position = Math.Abs(value - low) % (2 * span);
            return low + Math.Min(position, 2 * span - position);
        }

        // Bilinear sampling and source-over operate on premultiplied colors, including the fur edge.
        private static void Over(byte[] src, int w, int h, double x, double y, double opacity, byte[] dst, int p)
        {
            if (x < 0 || y < 0 || x >= w - 1 || y >= h - 1 || opacity <= 0) return;
            int ix = (int)x, iy = (int)y, stride = w * 4, i = iy * stride + ix * 4;
            double rx = x - ix, ry = y - iy;
            double a = (1 - rx) * (1 - ry) * opacity, b = rx * (1 - ry) * opacity;
            double c = (1 - rx) * ry * opacity, d = rx * ry * opacity;
            double alpha = a * src[i+3] + b * src[i+7] + c * src[i+stride+3] + d * src[i+stride+7];
            double under = 1 - alpha / 255;
            for (int channel = 0; channel < 4; channel++, i++, p++)
                dst[p] = (byte)Math.Min(255, Math.Round(a * src[i] + b * src[i+4] +
                    c * src[i+stride] + d * src[i+stride+4] + under * dst[p]));
        }
    }
}
