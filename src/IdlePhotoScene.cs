using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace KeyPaw
{
    internal sealed class IdlePhotoScene
    {
        private const int Width = 512, Height = 349, Stride = Width * 4;
        private const int CellWidth = 768, CellHeight = 512;
        private const double Scale = 2.0 / 3.0;
        private static readonly Rect Scene = new Rect(0, 0, Width, Height);
        private readonly PhotoYawn yawn;
        private readonly CoffeePhotoScene coffee;

        internal IdlePhotoScene(BitmapSource ready, BitmapSource desk, int skin = 0)
        {
            var face = PhotoSkin.Asset("FramesYawn", 105, 250, skin);
            coffee = new CoffeePhotoScene(ready, desk, skin);
            var resting = Copy(ready);

            var faces = new byte[5][];
            faces[0] = resting;
            for (int i = 1; i < faces.Length; i++)
                faces[i] = MergeFace(resting, Project(Cell(face, i - 1), 23, -8));
            yawn = new PhotoYawn(faces);
        }

        internal bool TryDraw(DrawingContext drawing, PetPose pose)
        {
            if (pose.Yawn > 0.001)
            {
                drawing.DrawImage(yawn.Frame(pose.Yawn), Scene);
                DrawRestingMug(drawing);
                return true;
            }

            return coffee.TryDraw(drawing, pose);
        }

        internal void DrawRestingMug(DrawingContext drawing)
        {
            coffee.DrawRestingMug(drawing);
        }

        private static byte[] MergeFace(byte[] ready, byte[] source)
        {
            var result = (byte[])ready.Clone();
            for (int y = 0; y < 237; y++)
            {
                double right = 326 - .16 * Math.Max(0, y - 120);
                double collar = IdleMotion.Ease((235 - y) / 58.0);
                int oldEdge = y >= 176 ? NeckEdge(ready, y) : -1;
                int newEdge = y >= 176 ? NeckEdge(source, y) : -1;
                double edge = oldEdge + (newEdge - oldEdge) * collar;
                for (int x = 0; x < right; x++)
                {
                    double rim = IdleMotion.Ease((right - x) / 14.0);
                    int p = (y * Width + x) * 4;
                    int from = p;
                    if (oldEdge >= 0 && newEdge >= 0 && x > edge - 24 && x < 298)
                    {
                        // Register both neck edges before fading into the stationary collar.
                        double fit = IdleMotion.Ease((x - edge + 24) / 20) * IdleMotion.Ease((298 - x) / 8.0);
                        int baseX = x + (int)Math.Round((oldEdge - edge) * fit);
                        int photoX = x + (int)Math.Round((newEdge - edge) * fit);
                        Buffer.BlockCopy(ready, (y * Width + baseX) * 4, result, p, 4);
                        from = (y * Width + photoX) * 4;
                    }
                    Splice(result, source, p, from, collar * rim);
                }
            }
            ClearLoosePixels(result);
            return result;
        }

        private static int NeckEdge(byte[] photo, int y)
        {
            for (int x = 297; x >= 225; x--)
            {
                int p = (y * Width + x) * 4 + 3;
                if (photo[p] > 170 && photo[p - 4] > 170 && photo[p - 8] > 170) return x;
            }
            return -1;
        }

        private static void Splice(byte[] result, byte[] source, int p, int sample, double weight)
        {
            if (weight <= 0)
                return;

            double from = result[p + 3] * (1 - weight), to = source[sample + 3] * weight;
            double alpha = from + to;
            for (int c = 0; c < 3; c++)
                result[p + c] = alpha > 0 ? (byte)Math.Round((result[p + c] * from + source[sample + c] * to) / alpha) : (byte)0;
            result[p + 3] = (byte)Math.Round(alpha);
        }

        private static void ClearLoosePixels(byte[] pixels)
        {
            // Generated crops sometimes leave a few detached alpha flecks beside the ears.
            var seen = new bool[Width * Height];
            var queue = new int[seen.Length];
            for (int y = 0; y < 234; y++)
                for (int x = 0; x < 326; x++)
                {
                    int first = y * Width + x;
                    if (seen[first] || pixels[first * 4 + 3] == 0)
                        continue;
                    int head = 0, tail = 0;
                    VisitPixel(pixels, seen, queue, ref tail, first);
                    while (head < tail)
                    {
                        int at = queue[head++];
                        int col = at % Width, row = at / Width;
                        if (col > 0) VisitPixel(pixels, seen, queue, ref tail, at - 1);
                        if (col < Width - 1) VisitPixel(pixels, seen, queue, ref tail, at + 1);
                        if (row > 0) VisitPixel(pixels, seen, queue, ref tail, at - Width);
                        if (row < Height - 1) VisitPixel(pixels, seen, queue, ref tail, at + Width);
                    }
                    if (tail < 32)
                        for (int k = 0; k < tail; k++)
                            Array.Clear(pixels, queue[k] * 4, 4);
                }
        }

        private static void VisitPixel(byte[] pixels, bool[] seen, int[] queue, ref int end, int pos)
        {
            if (seen[pos] || pixels[pos * 4 + 3] == 0)
                return;
            seen[pos] = true;
            queue[end++] = pos;
        }

        internal static BitmapSource[] AddSteps(BitmapSource[] originals, int steps)
        {
            var pixels = new byte[originals.Length][];
            for (int i = 0; i < originals.Length; i++)
                pixels[i] = Copy(originals[i]);
            return Between(pixels, steps);
        }

        internal static BitmapSource At(BitmapSource[] frames, double phase)
        {
            return Pick(frames, phase);
        }

        private static BitmapSource[] Between(byte[][] frames, int steps)
        {
            var result = new BitmapSource[(frames.Length - 1) * steps + 1];
            for (int i = 0; i < frames.Length - 1; i++)
            {
                for (int step = 0; step < steps; step++)
                {
                    double phase = step / (double)steps;
                    byte[] a = frames[i], b = frames[i + 1];
                    var pixels = (byte[])a.Clone();
                    for (int p = 0; p < pixels.Length; p += 4)
                    {
                        if (a[p]==b[p] && a[p+1]==b[p+1] && a[p+2]==b[p+2] && a[p+3]==b[p+3])
                            continue;
                        int delta = Math.Abs(a[p] - b[p]) + Math.Abs(a[p + 1] - b[p + 1]) +
                            Math.Abs(a[p + 2] - b[p + 2]);
                        // Strong edges, including the rim and outline of the cup, come from one pose.
                        // Blending is limited to already registered fur and nearby tones.
                        double fit = delta > 68 || Math.Abs(a[p + 3] - b[p + 3]) > 25
                            ? (phase < .5 ? 0 : 1) : phase;
                        for (int c = 0; c < 4; c++)
                            pixels[p + c] = (byte)Math.Round(a[p + c] + (b[p + c] - a[p + c]) * fit);
                    }
                    result[i * steps + step] = Image(pixels);
                }
            }
            result[result.Length - 1] = Image(frames[frames.Length - 1]);
            return result;
        }

        private static BitmapSource Image(byte[] pixels)
        {
            var b = BitmapSource.Create(Width, Height, 96, 96, PixelFormats.Bgra32, null, pixels, Stride);
            b.Freeze();
            return b;
        }

        private static BitmapSource Pick(BitmapSource[] frames, double phase)
        {
            return frames[(int)Math.Round(Math.Min(1, Math.Max(0, phase)) * (frames.Length - 1))];
        }

        internal static BitmapSource Cell(BitmapSource sheet, int index)
        {
            var crop = new CroppedBitmap(sheet,
                new Int32Rect(index % 2 * CellWidth, index / 2 * CellHeight, CellWidth, CellHeight));
            crop.Freeze();
            return crop;
        }

        private static byte[] Project(BitmapSource source, int dx, int dy)
        {
            var visual = new DrawingVisual();
            using (var d = visual.RenderOpen())
            {
                d.PushTransform(new MatrixTransform(Scale, 0, 0, Scale, dx, dy));
                d.DrawImage(source, new Rect(0, 0, CellWidth, CellHeight));
                d.Pop();
            }
            var image = new RenderTargetBitmap(Width, Height, 96, 96, PixelFormats.Pbgra32);
            image.Render(visual);
            return Copy(new FormatConvertedBitmap(image, PixelFormats.Bgra32, null, 0));
        }

        private static byte[] Copy(BitmapSource source)
        {
            var pixels = new byte[Stride * Height];
            source.CopyPixels(pixels, Stride, 0);
            return pixels;
        }
    }
}
