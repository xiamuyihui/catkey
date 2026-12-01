using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace KeyPaw
{
    internal sealed class CoffeePhotoScene
    {
        private const double SampleScale = 2.0 / 3.0;
        private static readonly Rect Stage = new Rect(0, 0, 512, 349);
        private static readonly Rect PhotoCell = new Rect(0, 0, 768, 512);
        private static readonly Geometry RestingPawArea = new RectangleGeometry(new Rect(73, 226, 137, 76));
        private static readonly Rect MugCrop = new Rect(130, 397, 112, 85);

        // These points register the rim, handle, and paw in the source photos.
        private static readonly Point RimOnPhoto = new Point(198, 407);
        private static readonly Point HandleOnPhoto = new Point(148, 438);
        private static readonly Point RimAtRest = new Point(93, 271.5);
        private static readonly Point RimAtMouth = new Point(268, 178.7);
        private static readonly Point PawAtRest = new Point(154, 275);
        private static readonly Brush Shadow = PetTheme.Solid(0x302924, 46);
        private static readonly Brush MouthShade = MouthBrush();
        private static readonly Pen LowerLip = PetTheme.Stroke(PetTheme.Solid(0xAA736D, 142), .78);
        private static readonly Geometry MugContour = PetTheme.Shape(
            "M 156,406 Q 170,398 218,400 Q 235,401 239,409 C 237,431 227,467 218,473 " +
            "Q 199,484 174,475 L 167,469 Q 142,465 134,449 Q 127,432 139,420 L 155,414 Z");
        private readonly BitmapSource neutral, desk, mug;
        private readonly CoffeeForeleg forearm;
        private readonly PhotoEyelids eyelids;
        private readonly Rect mugRect = Relative(MugCrop, RimOnPhoto);

        internal CoffeePhotoScene(BitmapSource neutral, BitmapSource desk, int skin = 0)
        {
            this.neutral = neutral;
            this.desk = desk;
            eyelids = new PhotoEyelids(neutral);
            var sheet = PhotoSkin.Asset("FramesCoffee", 225, 248, skin);
            mug = Cut(IdlePhotoScene.Cell(sheet, 0), MugCrop, MugContour);
            forearm = new CoffeeForeleg(IdlePhotoScene.Cell(sheet, 2));
        }

        internal bool TryDraw(DrawingContext drawing, PetPose pose)
        {
            if (pose.CupGrip <= .002 && pose.CupLift <= .002)
                return false;

            double grip = pose.CupGrip;
            double reach = IdleMotion.Ease((grip - .15) / .85);
            double lift = pose.CupLift;
            double tilt = -8 * pose.CupTilt;
            if (grip >= .21)
                drawing.DrawImage(desk, Stage);
            else
            {
                drawing.DrawImage(neutral, Stage);
                drawing.PushClip(RestingPawArea);
                drawing.PushOpacity(IdleMotion.Ease(grip / .21));
                drawing.DrawImage(desk, Stage);
                drawing.Pop();
                drawing.Pop();
            }

            // The rim leads the arc, with the grip calculated from the same rigid cup.
            var rim = Move(RimAtRest, RimAtMouth, lift);
            rim.Y -= 9 * 4 * lift * (1 - lift);
            Point handle = rim + Rotate((HandleOnPhoto - RimOnPhoto) * SampleScale, tilt);
            var holding = new Point(handle.X - 5, handle.Y - 5);
            var paw = Move(PawAtRest, holding, reach);
            paw.Y -= (1 - lift) * 19 * 4 * reach * (1 - reach);

            double open = IdleMotion.Ease((lift - .78) / .18) * (.82 + .18 * pose.CupTilt);
            DrawMouth(drawing, open);
            eyelids.Draw(drawing, pose.Eyelids);

            DrawShadow(drawing, 1 - IdleMotion.Ease(lift / .28));
            DrawAt(drawing, mug, mugRect, rim, tilt);
            drawing.PushOpacity(IdleMotion.Ease(grip / .21));
            forearm.Draw(drawing, paw, reach, lift);
            drawing.Pop();
            return true;
        }

        internal void DrawRestingMug(DrawingContext drawing)
        {
            DrawShadow(drawing, 1);
            DrawAt(drawing, mug, mugRect, RimAtRest, 0);
        }

        private static void DrawMouth(DrawingContext drawing, double open)
        {
            if (open <= .02)
                return;
            var inner = new StreamGeometry();
            using (var g = inner.Open())
            {
                g.BeginFigure(new Point(247, 174.6), true, true);
                g.QuadraticBezierTo(new Point(255.5, 173.5), new Point(265.2, 168.2), true, false);
                g.QuadraticBezierTo(new Point(269.8, 166.7 + 4.2 * open), new Point(268.1, 170.4 + 5.3 * open), true, false);
                g.QuadraticBezierTo(new Point(259.4, 174.1 + 6.8 * open), new Point(247, 174.6), true, false);
            }
            drawing.PushOpacity(open * .94);
            drawing.DrawGeometry(MouthShade, null, inner);
            var lip = new StreamGeometry();
            using (var g = lip.Open())
            {
                g.BeginFigure(new Point(251, 174.4 + 1.8 * open), false, false);
                g.QuadraticBezierTo(new Point(261, 174.6 + 6.4 * open),
                    new Point(267.6, 171.2 + 4.3 * open), true, false);
            }
            drawing.DrawGeometry(null, LowerLip, lip);
            drawing.Pop();
        }

        private static void DrawShadow(DrawingContext drawing, double opacity)
        {
            drawing.PushOpacity(opacity);
            drawing.DrawEllipse(Shadow, null, new Point(89, 317), 30, 6);
            drawing.Pop();
        }

        private static void DrawAt(DrawingContext drawing, BitmapSource image, Rect bounds, Point anchor, double angle)
        {
            drawing.PushTransform(new TranslateTransform(anchor.X, anchor.Y));
            drawing.PushTransform(new RotateTransform(angle));
            drawing.DrawImage(image, bounds);
            drawing.Pop();
            drawing.Pop();
        }

        private static Point Move(Point start, Point end, double amount)
        {
            return start + (end - start) * amount;
        }

        private static Vector Rotate(Vector vector, double angle)
        {
            var rotation = Matrix.Identity;
            rotation.Rotate(angle);
            return rotation.Transform(vector);
        }

        private static Rect Relative(Rect crop, Point anchor)
        {
            return new Rect((crop.X - anchor.X) * SampleScale, (crop.Y - anchor.Y) * SampleScale,
                crop.Width * SampleScale, crop.Height * SampleScale);
        }

        private static BitmapSource Cut(BitmapSource photo, Rect crop, Geometry contour)
        {
            var v = new DrawingVisual();
            using (var g = v.RenderOpen())
            {
                g.PushTransform(new TranslateTransform(-crop.X, -crop.Y));
                g.PushClip(contour);
                g.DrawImage(photo, PhotoCell);
                g.Pop();
                g.Pop();
            }
            var image = new RenderTargetBitmap((int)crop.Width, (int)crop.Height, 96, 96, PixelFormats.Pbgra32);
            image.Render(v);
            image.Freeze();
            return image;
        }

        internal static BitmapSource PawFreePhoto(int skin = 0)
        {
            var sheet = PhotoSkin.Asset("FramesCoffee", 10, 52, skin);
            var visual = new DrawingVisual();
            using (var d = visual.RenderOpen())
                d.DrawImage(IdlePhotoScene.Cell(sheet, 3), new Rect(-4, 4, 512, 512 * SampleScale));
            var image = new RenderTargetBitmap(512, 349, 96, 96, PixelFormats.Pbgra32);
            image.Render(visual);
            var recovered = new FormatConvertedBitmap(image, PixelFormats.Bgra32, null, 0);
            recovered.Freeze();
            return recovered;
        }

        private static Brush MouthBrush()
        {
            var brush = new LinearGradientBrush(Color.FromRgb(54, 29, 29), Color.FromRgb(112, 69, 64), 100);
            brush.Freeze();
            return brush;
        }
    }
}
