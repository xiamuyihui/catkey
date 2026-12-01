using System;
using System.Windows;
using System.Windows.Media;

namespace KeyPaw
{
    internal static class CoffeeCup
    {
        private static readonly Geometry Cup = PetTheme.Shape(
            "M -55,-28 L 48,-28 L 41,30 Q 37,50 16,54 L -20,54 Q -43,52 -48,30 Z");
        private static readonly Geometry Handle = PetTheme.Shape(
            "M 42,-22 C 95,-31 85,31 42,31");
        private static readonly Geometry Steam = PetTheme.Shape(
            "M -21,-44 C -42,-58 -8,-69 -25,-89 M 6,-49 C 25,-68 -11,-76 7,-95 M 30,-43 C 14,-55 42,-64 29,-82");
        private static readonly Brush Rim = PetTheme.Solid(0xF6ECE0);
        private static readonly Brush Espresso = PetTheme.Gradient(PetTheme.ColorOf(0x633C2B), PetTheme.ColorOf(0x311D19), 85);
        private static readonly Brush Crema = PetTheme.Solid(0xE4BA8B, 215);
        private static readonly Pen Edge = PetTheme.Stroke(PetTheme.Solid(0x26333A), 4.5);
        private static readonly Pen HandleOutline = PetTheme.Stroke(PetTheme.Solid(0x27343B), 17);
        private static readonly Pen HandleLight = PetTheme.Stroke(PetTheme.Solid(0xDDD5C9), 10);
        private static readonly Pen SteamInk = PetTheme.Stroke(PetTheme.Solid(0xF3F5F2, 170), 5);

        internal static void Draw(DrawingContext drawing, PetTheme theme, Point center, PetPose pose, double now)
        {
            if (pose.CupOpacity <= 0)
                return;

            drawing.PushOpacity(pose.CupOpacity);
            drawing.PushTransform(new TranslateTransform(center.X, center.Y));
            drawing.PushTransform(new RotateTransform(8 * pose.CupLift));
            drawing.DrawGeometry(null, HandleOutline, Handle);
            drawing.DrawGeometry(null, HandleLight, Handle);
            drawing.DrawGeometry(theme.MouseTop, Edge, Cup);
            drawing.DrawEllipse(Rim, Edge, new Point(-3, -28), 53, 16);
            drawing.DrawEllipse(Espresso, null, new Point(-3, -26), 45, 11);
            drawing.DrawEllipse(Crema, null, new Point(-12, -28), 17, 3);
            drawing.DrawRoundedRectangle(theme.AccentWash, null, new Rect(-26, -2, 49, 26), 8, 8);

            double drift = Math.Sin(now * 3.3) * 4;
            drawing.PushOpacity(0.66 + Math.Sin(now * 4) * 0.18);
            drawing.PushTransform(new TranslateTransform(drift, 0));
            drawing.DrawGeometry(null, SteamInk, Steam);
            drawing.Pop();
            drawing.Pop();
            drawing.Pop();
            drawing.Pop();
            drawing.Pop();
        }
    }
}
