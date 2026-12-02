using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace KeyPaw
{
    internal sealed class PhotoEyelids
    {
        private readonly Lid near;
        private readonly Lid far;

        internal PhotoEyelids(BitmapSource neutral)
        {
            near = new Lid(neutral, 237, 125, 17, 15);
            far = new Lid(neutral, 282, 123, 12, 14);
        }

        internal PhotoEyelids(BitmapSource neutral, int nearX, int nearY, int farX, int farY)
        {
            near = new Lid(neutral, nearX, nearY, 14, 13);
            far = new Lid(neutral, farX, farY, 9, 11);
        }

        internal void Draw(DrawingContext drawing, double closure)
        {
            if (closure <= 0.02)
                return;
            near.Draw(drawing, Math.Min(1, closure));
            far.Draw(drawing, Math.Min(1, closure));
        }

        private sealed class Lid
        {
            private static readonly Brush Feather = MakeFeather();
            private static readonly Pen Seam = PetTheme.Stroke(PetTheme.Solid(0x282320, 220), 1.65);
            private readonly double x, y, rx, ry;
            private readonly BitmapSource upper, lower;
            private readonly Rect field;

            internal Lid(BitmapSource neutral, int x, int y, int rx, int ry)
            {
                this.x = x;
                this.y = y;
                this.rx = rx;
                this.ry = ry;
                field = new Rect(x - rx, y - ry, 2 * rx, 2 * ry);
                upper = ReadFur(neutral, new Int32Rect(x - rx, y - 3 * ry - 2, 2 * rx, 2 * ry));
                lower = ReadFur(neutral, new Int32Rect(x - rx, y + ry + 2, 2 * rx, 2 * ry));
            }

            internal void Draw(DrawingContext drawing, double amount)
            {
                double upperEdge = y - ry + (ry + 2) * amount;
                double lowerEdge = y + ry - (ry - 2) * amount;
                drawing.PushOpacityMask(Feather);
                DrawFold(drawing, upper, y - ry, upperEdge);
                DrawFold(drawing, lower, y + ry, lowerEdge);

                if (amount > 0.68)
                {
                    var crease = new StreamGeometry();
                    using (var points = crease.Open())
                    {
                        points.BeginFigure(new Point(x - rx * 0.83, upperEdge - 1), false, false);
                        points.QuadraticBezierTo(new Point(x, upperEdge + ry * .42),
                            new Point(x + rx * 0.83, upperEdge - 1), true, false);
                    }
                    drawing.PushOpacity(IdleMotion.Ease((amount - .68) / .32));
                    drawing.DrawGeometry(null, Seam, crease);
                    drawing.Pop();
                }

                drawing.Pop();
            }

            private void DrawFold(DrawingContext drawing, BitmapSource patch, double outer, double edge)
            {
                var clip = new StreamGeometry();
                using (var path = clip.Open())
                {
                    path.BeginFigure(new Point(x - rx, outer), true, true);
                    path.LineTo(new Point(x + rx, outer), true, false);
                    path.LineTo(new Point(x + rx, edge - 2), true, false);
                    path.QuadraticBezierTo(new Point(x, edge + ry * .40),
                        new Point(x - rx, edge - 2), true, false);
                }

                // Both fur patches retain their original pixel dimensions. Only the eyelid outline moves.
                drawing.PushClip(clip);
                drawing.DrawImage(patch, field);
                drawing.Pop();
            }

            private static BitmapSource ReadFur(BitmapSource photo, Int32Rect bounds)
            {
                var crop = new CroppedBitmap(photo, bounds);
                crop.Freeze();
                return crop;
            }

            private static Brush MakeFeather()
            {
                var brush = new RadialGradientBrush { RadiusX = .52, RadiusY = .57 };
                brush.GradientStops.Add(new GradientStop(Colors.Black, .66));
                brush.GradientStops.Add(new GradientStop(Colors.Transparent, 1));
                brush.Freeze();
                return brush;
            }
        }
    }
}
