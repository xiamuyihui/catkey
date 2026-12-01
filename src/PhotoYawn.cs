using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace KeyPaw
{
    internal sealed class PhotoYawn
    {
        private const int SceneWidth = 512, SceneHeight = 349, Width = 326, Height = 238;
        private const int Stride = Width * 4;
        private static readonly Int32Rect Region = new Int32Rect(0, 0, Width, Height);
        // Coordinates in the five photographed poses, from neutral to fully open.
        private static readonly short[,] Features = {
            { 198, 16, 188, 29, 189, 25, 193, 18, 190, 12 }, // headband apex
            { 133, 52, 126, 58, 128, 55, 132, 45, 126, 38 }, // headband left
            { 116, 102, 105, 104, 107, 100, 116, 95, 112, 91 }, // earcup upper left
            { 128, 131, 125, 131, 125, 129, 131, 123, 126, 121 }, // earcup center
            { 161, 163, 152, 164, 152, 158, 160, 156, 156, 154 }, // earcup lower right
            { 104, 126, 100, 128, 101, 125, 110, 121, 106, 121 }, // earcup outer edge
            { 196, 36, 160, 49, 172, 29, 172, 22, 154, 13 }, // near ear tip
            { 177, 100, 158, 99, 168, 96, 169, 82, 152, 70 }, // near ear root
            { 220, 88, 200, 89, 207, 82, 208, 76, 185, 63 }, // near ear inner root
            { 256, 44, 232, 56, 237, 50, 247, 41, 236, 31 }, // forehead
            { 316, 38, 291, 54, 288, 38, 290, 23, 282, 9 }, // far ear tip
            { 292, 86, 268, 98, 270, 83, 274, 64, 271, 43 }, // far ear root
            { 220, 120, 212, 127, 214, 110, 219, 90, 218, 74 }, // near eye outer corner
            { 235, 117, 224, 132, 224, 110, 229, 94, 227, 75 }, // near upper lid
            { 236, 136, 225, 134, 225, 118, 231, 98, 228, 78 }, // near lower lid
            { 250, 130, 234, 136, 236, 118, 241, 99, 240, 79 }, // near eye inner corner
            { 276, 130, 255, 133, 260, 114, 267, 99, 266, 78 }, // far eye inner corner
            { 283, 126, 260, 130, 264, 110, 272, 94, 270, 76 }, // far eye center
            { 292, 117, 267, 126, 272, 106, 279, 90, 278, 74 }, // far eye outer corner
            { 270, 154, 248, 154, 254, 132, 264, 115, 262, 93 }, // nose upper
            { 272, 162, 250, 161, 255, 139, 266, 123, 263, 100 }, // nose tip
            { 249, 162, 225, 160, 229, 139, 236, 126, 231, 108 }, // muzzle left
            { 264, 170, 239, 168, 228, 159, 224, 146, 212, 125 }, // upper lip corner
            { 269, 168, 248, 166, 240, 156, 241, 136, 234, 114 }, // upper lip center
            { 274, 167, 252, 165, 252, 150, 263, 129, 263, 106 }, // upper lip right
            { 263, 171, 238, 170, 228, 165, 228, 168, 218, 158 }, // lower lip corner
            { 268, 171, 244, 170, 236, 165, 234, 169, 226, 164 }, // tongue left
            { 272, 170, 251, 170, 244, 163, 253, 165, 248, 158 }, // tongue tip
            { 270, 178, 248, 178, 240, 171, 242, 178, 233, 175 }, // chin
            { 300, 106, 276, 111, 279, 101, 286, 84, 288, 65 }, // right cheek upper
            { 302, 142, 276, 142, 279, 146, 287, 135, 292, 121 }, // right cheek lower
            { 283, 168, 261, 166, 262, 162, 266, 160, 267, 158 }, // right jaw
            { 270, 196, 257, 195, 258, 192, 256, 199, 259, 198 }, // neck right
            { 184, 152, 172, 153, 173, 146, 184, 142, 176, 134 }, // cheek left
            { 212, 138, 200, 142, 196, 129, 208, 115, 202, 105 }, // cheek center
            { 192, 197, 183, 194, 184, 189, 190, 195, 191, 193 }, // collar
            { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 }, // border
            { 90, 0, 90, 0, 90, 0, 90, 0, 90, 0 }, // border
            { 185, 0, 185, 0, 185, 0, 185, 0, 185, 0 }, // border
            { 260, 0, 260, 0, 260, 0, 260, 0, 260, 0 }, // border
            { 326, 0, 326, 0, 326, 0, 326, 0, 326, 0 }, // border
            { 326, 70, 326, 70, 326, 70, 326, 70, 326, 70 }, // border
            { 326, 150, 326, 150, 326, 150, 326, 150, 326, 150 }, // border
            { 326, 238, 326, 238, 326, 238, 326, 238, 326, 238 }, // border
            { 265, 238, 265, 238, 265, 238, 265, 238, 265, 238 }, // border
            { 155, 238, 155, 238, 155, 238, 155, 238, 155, 238 }, // border
            { 65, 238, 65, 238, 65, 238, 65, 238, 65, 238 }, // border
            { 0, 238, 0, 238, 0, 238, 0, 238, 0, 238 }, // border
            { 0, 165, 0, 165, 0, 165, 0, 165, 0, 165 }, // border
            { 0, 85, 0, 85, 0, 85, 0, 85, 0, 85 }, // border
        };
        // One topology for both opening and closing keeps features on the same side of each edge.
        private static readonly byte[] Triangles = {
            2, 3, 5,  3, 4, 5,  2, 1, 7,  3, 2, 7,  1, 6, 7,  6, 0, 8,
            7, 6, 8,  8, 0, 9,  9, 10, 11,  8, 9, 13,  12, 8, 13,  9, 11, 13,
            12, 13, 14,  13, 11, 15,  14, 13, 15,  15, 11, 16,  16, 11, 17,  17, 11, 18,
            15, 16, 19,  14, 15, 21,  15, 19, 21,  19, 20, 23,  21, 19, 23,  22, 21, 23,
            23, 20, 24,  22, 23, 26,  25, 22, 26,  23, 24, 27,  26, 23, 27,  25, 26, 28,
            26, 27, 28,  18, 11, 29,  16, 17, 30,  19, 16, 30,  17, 18, 30,  20, 19, 30,
            24, 20, 30,  18, 29, 30,  28, 27, 31,  27, 24, 31,  24, 30, 31,  28, 31, 32,
            4, 3, 33,  3, 7, 33,  22, 25, 33,  7, 8, 34,  8, 12, 34,  12, 14, 34,
            14, 21, 34,  33, 7, 34,  21, 22, 33,  21, 33, 34,  25, 28, 35,  28, 32, 35,
            4, 33, 35,  33, 25, 35,  1, 2, 37,  6, 1, 37,  0, 6, 38,  6, 37, 38,
            9, 0, 39,  0, 38, 39,  10, 9, 39,  10, 39, 40,  11, 10, 41,  29, 11, 41,
            10, 40, 41,  31, 30, 42,  32, 31, 42,  30, 29, 42,  29, 41, 42,  32, 42, 43,
            35, 32, 44,  32, 43, 44,  4, 35, 45,  35, 44, 45,  5, 4, 46,  4, 45, 46,
            5, 46, 48,  46, 47, 48,  36, 37, 49,  37, 2, 49,  2, 5, 49,  5, 48, 49,
        };
        private readonly byte[][] poses;
        private readonly byte[] pixels = new byte[Stride * Height];
        private readonly Point[] vertices = new Point[Features.GetLength(0)];
        private readonly WriteableBitmap current;
        private double previous = -1;

        internal PhotoYawn(byte[][] originals)
        {
            poses = new byte[originals.Length][];
            for (int i = 0; i < originals.Length; i++)
            {
                var full = BitmapSource.Create(SceneWidth, SceneHeight, 96, 96, PixelFormats.Bgra32, null,
                    originals[i], SceneWidth * 4);
                var premultiplied = new FormatConvertedBitmap(full, PixelFormats.Pbgra32, null, 0);
                if (i == 0) current = new WriteableBitmap(premultiplied);
                poses[i] = new byte[pixels.Length];
                premultiplied.CopyPixels(Region, poses[i], Stride, 0);
            }
            Buffer.BlockCopy(poses[0], 0, pixels, 0, pixels.Length);
        }

        internal BitmapSource Frame(double openness)
        {
            openness = Math.Max(0, Math.Min(1, (openness - .004) / .996));
            if (previous == openness) return current;
            if (openness == 0)
            {
                Buffer.BlockCopy(poses[0], 0, pixels, 0, pixels.Length);
                current.WritePixels(Region, pixels, Stride, 0);
                previous = 0;
                return current;
            }
            double position = openness * (poses.Length - 1);
            int i = Math.Min(poses.Length - 2, (int)position);
            double t = position - i;
            for (int v = 0; v < vertices.Length; v++)
            {
                var a = PointAt(v, i);
                vertices[v] = a + (PointAt(v, i + 1) - a) * t;
            }
            for (int k = 0; k < Triangles.Length; k += 3)
                Paint(i, t, Triangles[k], Triangles[k+1], Triangles[k+2]);
            current.WritePixels(Region, pixels, Stride, 0);
            previous = openness;
            return current;
        }

        private static Point PointAt(int id, int pose)
        {
            return new Point(Features[id, 2 * pose], Features[id, 2 * pose + 1]);
        }

        private void Paint(int pose, double t, int ia, int ib, int ic)
        {
            var a = vertices[ia]; var b = vertices[ib]; var c = vertices[ic];
            var ab = b - a; var ac = c - a;
            double determinant = Vector.CrossProduct(ab, ac);
            int left = Math.Max(0, (int)Math.Floor(Math.Min(a.X, Math.Min(b.X, c.X))));
            int right = Math.Min(Width - 1, (int)Math.Ceiling(Math.Max(a.X, Math.Max(b.X, c.X))));
            int top = Math.Max(0, (int)Math.Floor(Math.Min(a.Y, Math.Min(b.Y, c.Y))));
            int bottom = Math.Min(Height - 1, (int)Math.Ceiling(Math.Max(a.Y, Math.Max(b.Y, c.Y))));
            var a0 = PointAt(ia, pose); var a1 = PointAt(ia, pose + 1);
            var ab0 = PointAt(ib, pose) - a0; var ac0 = PointAt(ic, pose) - a0;
            var ab1 = PointAt(ib, pose + 1) - a1; var ac1 = PointAt(ic, pose + 1) - a1;
            double du = ac.Y / determinant, dv = -ab.Y / determinant;
            for (int y = top; y <= bottom; y++)
            {
                double u = ((left-a.X)*ac.Y - (y-a.Y)*ac.X) / determinant;
                double v = (ab.X*(y-a.Y) - ab.Y*(left-a.X)) / determinant;
                for (int x = left; x <= right; x++, u += du, v += dv)
                {
                    if (u < -.000001 || v < -.000001 || u + v > 1.000001) continue;
                    int at = (y * Width + x) * 4;
                    // The lower right of the rectangle contains the stationary display edge.
                    if (y > 140 && x >= 312 - Math.Max(0, y - 180) * .23) continue;
                    Interpolate(poses[pose], a0.X + u*ab0.X + v*ac0.X, a0.Y + u*ab0.Y + v*ac0.Y,
                        poses[pose+1], a1.X + u*ab1.X + v*ac1.X, a1.Y + u*ab1.Y + v*ac1.Y, t, pixels, at);
                }
            }
        }

        private struct Sample
        {
            internal readonly int P;
            internal readonly double A, B, C, D;
            internal Sample(double x, double y, double weight)
            {
                x = Math.Max(0, Math.Min(Width - 1.00001, x));
                y = Math.Max(0, Math.Min(Height - 1.00001, y));
                int ix = (int)x, iy = (int)y;
                double fx = x - ix, fy = y - iy;
                P = iy * Stride + ix * 4;
                A = (1 - fx) * (1 - fy) * weight;
                B = fx * (1 - fy) * weight;
                C = (1 - fx) * fy * weight;
                D = fx * fy * weight;
            }
            internal double Read(byte[] data, int channel)
            {
                int p = P + channel;
                return A*data[p] + B*data[p+4] + C*data[p+Stride] + D*data[p+Stride+4];
            }
        }

        private static void Interpolate(byte[] a, double ax, double ay, byte[] b, double bx, double by,
            double t, byte[] dest, int offset)
        {
            var first = new Sample(ax, ay, 1 - t);
            var second = new Sample(bx, by, t);
            for (int c = 0; c < 4; c++)
                dest[offset+c] = (byte)(first.Read(a,c) + second.Read(b,c) + .5);
        }
    }
}
