using System.Windows;
using System.Windows.Media;

namespace KeyPaw
{
    internal sealed class PetTheme
    {
        internal static readonly PetTheme[] All = {
            new PetTheme("薄荷绿", 0xB1EAD3, 0x172C2D, 0xD19B6F, 0x73503B, 0x344652, 0x60727C),
            new PetTheme("极光青", 0x79F1EE, 0x102631, 0x477485, 0x1A333E, 0x244755, 0x4C7588),
            new PetTheme("暖珀棕", 0xFFCF92, 0x362722, 0xC9965F, 0x75462B, 0x573B35, 0x876458),
            new PetTheme("星云紫", 0xDCB5FF, 0x2A213A, 0x79648D, 0x392C4F, 0x40365C, 0x70638D)
        };

        internal readonly string Name;
        internal readonly Brush Accent, AccentWash, AccentFaint, Panel, Furniture, FurnitureEdge, Deck, Keycap, MouseTop;
        internal readonly Pen Border;
        internal static readonly Brush Text = Solid(0xF4F8F8);
        internal static readonly Brush Muted = Solid(0xCBD5D8);
        internal static readonly Brush Shadow = Solid(0x101722, 120);
        internal static readonly Brush HardwareDark = Solid(0x182129);

        private PetTheme(string name, int accent, int panel, int top, int edge, int deck, int caps)
        {
            Name = name;
            Accent = Solid(accent);
            AccentWash = Solid(accent, 58);
            AccentFaint = Solid(accent, 34);
            Panel = Gradient(ColorOf(panel), Mix(panel, 0x13161F, 0.58), 74);
            Furniture = Gradient(Mix(top, 0xFFFFFF, 0.16), ColorOf(top), 83);
            FurnitureEdge = Gradient(ColorOf(edge), Mix(edge, 0x171620, 0.40), 80);
            Deck = Gradient(Mix(deck, 0xFFFFFF, 0.16), ColorOf(deck), 88);
            Keycap = Gradient(Mix(caps, 0xFFFFFF, 0.12), ColorOf(caps), 93);
            MouseTop = Gradient(Mix(accent, 0xFFFFFF, 0.55), Mix(accent, deck, 0.56), 95);
            Border = Stroke(Solid(accent, 154), 2.4);
        }

        internal static Brush Solid(int rgb, byte alpha = 255)
        {
            var brush = new SolidColorBrush(ColorOf(rgb, alpha));
            brush.Freeze();
            return brush;
        }

        internal static Pen Stroke(Brush brush, double thickness)
        {
            var pen = new Pen(brush, thickness) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
            pen.Freeze();
            return pen;
        }

        internal static Brush Gradient(Color top, Color bottom, double angle)
        {
            var brush = new LinearGradientBrush(top, bottom, angle);
            brush.Freeze();
            return brush;
        }

        internal static Color ColorOf(int rgb, byte alpha = 255)
        {
            return Color.FromArgb(alpha, (byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb);
        }

        private static Color Mix(int start, int end, double part)
        {
            Color first = ColorOf(start);
            Color second = ColorOf(end);
            return Color.FromRgb(
                (byte)(first.R + (second.R - first.R) * part),
                (byte)(first.G + (second.G - first.G) * part),
                (byte)(first.B + (second.B - first.B) * part));
        }

        internal static Geometry Shape(string path)
        {
            var shape = Geometry.Parse(path);
            shape.Freeze();
            return shape;
        }
    }
}
