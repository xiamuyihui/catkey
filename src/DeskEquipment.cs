using System;
using System.Windows;
using System.Windows.Media;

namespace KeyPaw
{
    internal sealed class DeskEquipment
    {
        internal static readonly string[] Names = { "机械键盘 + 鼠标", "苹果笔记本 + 鼠标" };
        private static readonly Geometry TableBase = PetTheme.Shape(
            "M 65,915 L 1184,915 Q 1216,921 1227,960 L 1227,1006 Q 1227,1038 1194,1040 L 60,1040 Q 27,1038 27,1006 L 27,960 Q 37,925 65,915 Z");
        private static readonly Geometry TableTop = PetTheme.Shape(
            "M 119,893 L 1135,893 Q 1169,893 1189,917 L 1224,963 Q 1241,993 1200,997 L 54,997 Q 13,995 29,963 L 65,917 Q 84,893 119,893 Z");
        private static readonly Geometry DeskLip = PetTheme.Shape("M 60,997 L 1196,997 Q 1217,996 1225,984");
        private static readonly Geometry Board = PetTheme.Shape(
            "M 318,895 L 909,895 Q 926,897 933,910 L 973,972 Q 984,991 962,994 L 268,994 Q 247,993 259,971 L 298,911 Q 306,896 318,895 Z");
        private static readonly Geometry BoardRim = PetTheme.Shape("M 271,989 L 959,989");
        private static readonly Geometry LaptopBase = PetTheme.Shape(
            "M 357,883 L 884,883 Q 905,883 920,905 L 958,959 Q 964,974 947,976 L 289,976 Q 274,975 280,961 L 322,906 Q 338,884 357,883 Z");
        private static readonly Geometry Lid = PetTheme.Shape(
            "M 303,753 Q 302,737 323,735 L 908,735 Q 932,735 932,753 L 909,937 Q 909,952 889,952 L 349,952 Q 328,952 327,937 Z");
        private static readonly Geometry LidEdge = PetTheme.Shape(
            "M 309,755 Q 307,744 325,743 L 908,743 Q 924,743 925,751");
        private static readonly Geometry HingeEdge = PetTheme.Shape("M 346,952 L 893,952");
        internal static readonly Geometry Badge = PetTheme.Shape(
            "M 620,830 C 608,820 592,825 592,842 C 592,856 601,870 610,870 C 616,870 620,866 626,866 C 632,866 637,870 642,870 C 648,869 653,863 655,854 C 643,848 644,834 652,829 C 642,822 632,825 624,831 Z M 620,827 C 619,817 627,808 638,807 C 638,817 631,826 620,827 Z");
        private static readonly Brush Silver = PetTheme.Gradient(PetTheme.ColorOf(0xE4EAEE), PetTheme.ColorOf(0x8994A1), 85);
        private static readonly Brush BaseSilver = PetTheme.Gradient(PetTheme.ColorOf(0xBCC7D2), PetTheme.ColorOf(0x727E8C), 87);
        private static readonly Brush BadgeInk = PetTheme.Solid(0x54606D, 210);
        private static readonly Pen Rim = PetTheme.Stroke(PetTheme.Solid(0xF5F9FC, 142), 3);
        private static readonly Pen Outline = PetTheme.Stroke(PetTheme.Solid(0x282D38, 215), 5);
        private static readonly Pen Hinge = PetTheme.Stroke(PetTheme.Solid(0x353E48), 8);
        private static readonly int[] KeysPerRow = { 14, 14, 13 };
        private DrawingGroup desk;

        internal void Apply(PetTheme theme, bool laptop)
        {
            desk = new DrawingGroup();
            using (DrawingContext drawing = desk.Open())
            {
                drawing.DrawGeometry(theme.FurnitureEdge, null, TableBase);
                drawing.DrawGeometry(theme.Furniture, null, TableTop);
                drawing.DrawGeometry(null, theme.Border, DeskLip);
                drawing.DrawEllipse(PetTheme.Shadow, null, new Point(610, 980), 382, 19);
                if (laptop)
                    drawing.DrawGeometry(BaseSilver, Outline, LaptopBase);
                else
                    DrawKeyboard(drawing, theme);
            }
            desk.Freeze();
        }

        internal void Draw(DrawingContext drawing, PetTheme theme, bool laptop, double left, double right)
        {
            drawing.DrawDrawing(desk);
            if (!laptop)
            {
                DrawStrike(drawing, theme, 457, 950, left);
                DrawStrike(drawing, theme, 743, 950, right);
            }
        }

        private static void DrawKeyboard(DrawingContext drawing, PetTheme theme)
        {
            drawing.DrawGeometry(PetTheme.HardwareDark, Outline, Board);
            drawing.PushTransform(new TranslateTransform(0, -7));
            drawing.DrawGeometry(theme.Deck, theme.Border, Board);
            drawing.DrawGeometry(null, theme.Border, BoardRim);
            DrawKeys(drawing, theme, 904, 19);
            drawing.Pop();
        }

        internal void DrawLaptopLid(DrawingContext drawing, PetTheme theme, double left, double right)
        {
            // The deck is behind the display from here. Paint the lid after the paws so it occludes them.
            drawing.DrawGeometry(Silver, Outline, Lid);
            drawing.DrawGeometry(null, Rim, LidEdge);
            drawing.DrawGeometry(BadgeInk, null, Badge);
            drawing.DrawGeometry(null, Hinge, HingeEdge);
            DrawDeckLight(drawing, theme, 472, left);
            DrawDeckLight(drawing, theme, 776, right);
        }

        private static void DrawDeckLight(DrawingContext drawing, PetTheme theme, double x, double pressure)
        {
            if (pressure <= 0)
                return;
            drawing.PushOpacity(0.55 * pressure);
            drawing.DrawEllipse(theme.Accent, null, new Point(x, 962), 65, 5);
            drawing.Pop();
        }

        private static void DrawKeys(DrawingContext drawing, PetTheme theme, double top, double rowHeight)
        {
            for (int row = 0; row < KeysPerRow.Length; row++)
            {
                int count = KeysPerRow[row];
                double step = 42 + row * 2;
                double y = top + row * (rowHeight + 3);
                double x = 615 - step * count / 2;
                for (int key = 0; key < count; key++)
                {
                    var rect = new Rect(x + key * step, y, step - 4, rowHeight);
                    drawing.DrawRoundedRectangle(theme.Keycap, null, rect, 3.5, 3.5);
                    drawing.DrawRoundedRectangle(theme.AccentFaint, null, new Rect(rect.X + 7, y + 4, 9, 2), 1, 1);
                }
            }

            double bottom = top + 3 * (rowHeight + 3);
            drawing.DrawRoundedRectangle(theme.Keycap, null, new Rect(475, bottom, 280, 15), 4, 4);
            drawing.DrawRoundedRectangle(theme.Keycap, null, new Rect(382, bottom, 85, 15), 4, 4);
            drawing.DrawRoundedRectangle(theme.Keycap, null, new Rect(763, bottom, 85, 15), 4, 4);
        }

        private static void DrawStrike(DrawingContext drawing, PetTheme theme, double x, double y, double pressure)
        {
            if (pressure <= 0)
                return;
            drawing.PushOpacity(pressure);
            drawing.DrawRoundedRectangle(theme.AccentWash, null, new Rect(x - 19, y - 8, 113, 30), 9, 9);
            drawing.DrawRoundedRectangle(theme.Accent, null, new Rect(x, y, 77, 9), 4, 4);
            drawing.Pop();
        }
    }
}
