using System;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace KeyPaw
{
    internal sealed class PetCostume
    {
        private static readonly Rect BodyTarget = new Rect(197, 168, 860, 757);
        private static readonly Geometry Headband = PetTheme.Shape(
            "M 338,462 C 304,278 384,200 475,174 C 556,146 697,143 779,172 C 875,201 952,276 918,462");
        private static readonly Brush Lens = PetTheme.Gradient(PetTheme.ColorOf(0x414C62), PetTheme.ColorOf(0x0D1420), 74);
        private static readonly Brush Metal = PetTheme.Gradient(PetTheme.ColorOf(0x667483), PetTheme.ColorOf(0x202631), 55);
        private static readonly Brush Reflection = PetTheme.Solid(0xF1FFFF, 58);
        private static readonly Pen Frame = PetTheme.Stroke(PetTheme.Solid(0x161B25), 9);
        private static readonly Pen BandOuter = PetTheme.Stroke(PetTheme.Solid(0x181F2A), 41);
        private static readonly Pen BandInner = PetTheme.Stroke(PetTheme.Solid(0x536673), 16);

        internal static readonly string[] Names = { "原头像", "橘猫", "黑猫", "白猫", "布偶猫" };
        internal static readonly PetCostume[] All = Load();
        internal readonly BitmapSource Paw;
        private readonly BitmapSource body;
        private readonly Geometry glassesBridge;
        private readonly Point leftEye, rightEye;
        private readonly PetFace face;
        internal Point Mouth { get { return face.Mouth; } }

        private PetCostume(BitmapSource body, Int32Rect bounds, BitmapSource paw, Point left, Point right, Point mouth)
        {
            this.body = Crop(body, bounds);
            Paw = paw;
            leftEye = PlacePoint(bounds, left);
            rightEye = PlacePoint(bounds, right);
            glassesBridge = MakeBridge(leftEye, rightEye);
            face = new PetFace(body, bounds, left, right, mouth, leftEye, rightEye, PlacePoint(bounds, mouth));
        }

        internal void Draw(DrawingContext drawing, PetTheme theme, bool glasses, bool headphones, PetPose pose)
        {
            if (headphones)
            {
                drawing.DrawGeometry(null, BandOuter, Headband);
                drawing.DrawGeometry(null, BandInner, Headband);
            }

            drawing.DrawImage(body, BodyTarget);
            face.Draw(drawing, pose, glasses);

            if (headphones)
            {
                DrawCup(drawing, new Point(354, leftEye.Y - 39), -13, theme);
                DrawCup(drawing, new Point(907, rightEye.Y - 35), 13, theme);
            }

            if (glasses)
                DrawGlasses(drawing, theme);
        }

        private void DrawGlasses(DrawingContext drawing, PetTheme theme)
        {
            drawing.DrawLine(Frame, new Point(leftEye.X - 127, leftEye.Y - 42), new Point(leftEye.X - 63, leftEye.Y - 16));
            drawing.DrawLine(Frame, new Point(rightEye.X + 63, rightEye.Y - 17), new Point(rightEye.X + 127, rightEye.Y - 46));
            drawing.DrawGeometry(null, Frame, glassesBridge);
            DrawLens(drawing, leftEye, 6, theme);
            DrawLens(drawing, rightEye, -6, theme);
        }

        private static Geometry MakeBridge(Point left, Point right)
        {
            var bridge = new StreamGeometry();
            using (var path = bridge.Open())
            {
                path.BeginFigure(new Point(left.X + 54, left.Y - 8), false, false);
                path.QuadraticBezierTo(new Point((left.X + right.X) / 2, Math.Min(left.Y, right.Y) - 66),
                    new Point(right.X - 53, right.Y - 9), true, false);
            }
            bridge.Freeze();
            return bridge;
        }

        private static void DrawLens(DrawingContext drawing, Point center, double angle, PetTheme theme)
        {
            drawing.PushTransform(new RotateTransform(angle, center.X, center.Y));
            var rect = new Rect(center.X - 73, center.Y - 47, 146, 91);
            drawing.DrawRoundedRectangle(Lens, Frame, rect, 28, 28);
            drawing.DrawRoundedRectangle(null, theme.Border, rect, 28, 28);
            drawing.DrawRoundedRectangle(Reflection, null, new Rect(center.X - 49, center.Y - 28, 52, 8), 4, 4);
            drawing.Pop();
        }

        private static void DrawCup(DrawingContext drawing, Point center, double angle, PetTheme theme)
        {
            drawing.PushTransform(new RotateTransform(angle, center.X, center.Y));
            drawing.DrawRoundedRectangle(PetTheme.HardwareDark, null, new Rect(center.X - 40, center.Y - 76, 80, 152), 34, 34);
            var face = new Rect(center.X - 34, center.Y - 66, 68, 132);
            drawing.DrawRoundedRectangle(Metal, theme.Border, face, 30, 30);
            drawing.DrawRoundedRectangle(theme.Accent, null, new Rect(center.X - 4, center.Y - 29, 8, 58), 4, 4);
            drawing.Pop();
        }

        private static Point PlacePoint(Int32Rect crop, Point eye)
        {
            return new Point(BodyTarget.X + (eye.X - crop.X) * BodyTarget.Width / crop.Width,
                BodyTarget.Y + (eye.Y - crop.Y) * BodyTarget.Height / crop.Height);
        }

        private static PetCostume[] Load()
        {
            BitmapSource bodies = Asset("Cats");
            BitmapSource paws = Asset("Paws");
            return new[]
            {
                new PetCostume(Asset("Avatar"), new Int32Rect(37, 66, 1183, 1095), Asset("AvatarPaw"),
                    new Point(487, 570), new Point(785, 558), new Point(635, 785)),
                new PetCostume(bodies, new Int32Rect(17, 24, 605, 580), Crop(paws, new Int32Rect(134, 108, 390, 426)),
                    new Point(252, 278), new Point(412, 267), new Point(339, 384)),
                new PetCostume(bodies, new Int32Rect(640, 25, 602, 579), Crop(paws, new Int32Rect(727, 108, 386, 426)),
                    new Point(872, 277), new Point(1029, 268), new Point(959, 380)),
                new PetCostume(bodies, new Int32Rect(7, 633, 619, 595), Crop(paws, new Int32Rect(127, 719, 396, 433)),
                    new Point(254, 893), new Point(409, 881), new Point(337, 1003)),
                new PetCostume(bodies, new Int32Rect(628, 638, 624, 590), Crop(paws, new Int32Rect(724, 720, 391, 434)),
                    new Point(879, 896), new Point(1034, 884), new Point(960, 1010))
            };
        }

        internal static BitmapSource Asset(string name, int minAlpha = 18, int fullAlpha = 255)
        {
            using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("KeyPaw." + name + ".png"))
            {
                BitmapFrame frame = BitmapFrame.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
                var bitmap = new FormatConvertedBitmap(frame, PixelFormats.Bgra32, null, 0);
                int stride = bitmap.PixelWidth * 4;
                var pixels = new byte[stride * bitmap.PixelHeight];
                bitmap.CopyPixels(pixels, stride, 0);
                // Remove faint matte specks that would otherwise remain in the layered desktop window.
                for (int alpha = 3; alpha < pixels.Length; alpha += 4)
                {
                    int amount = pixels[alpha];
                    if (amount < minAlpha)
                        pixels[alpha - 3] = pixels[alpha - 2] = pixels[alpha - 1] = pixels[alpha] = 0;
                    else if (fullAlpha < 255)
                        pixels[alpha] = (byte)Math.Min(255, 255 * (amount - minAlpha) / (fullAlpha - minAlpha));
                }
                BitmapSource sprite = BitmapSource.Create(bitmap.PixelWidth, bitmap.PixelHeight, 96, 96,
                    PixelFormats.Bgra32, null, pixels, stride);
                sprite.Freeze();
                return sprite;
            }
        }

        private static BitmapSource Crop(BitmapSource bitmap, Int32Rect area)
        {
            var crop = new CroppedBitmap(bitmap, area);
            crop.Freeze();
            return crop;
        }
    }
}
