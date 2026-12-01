using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace KeyPaw
{
    internal sealed class PhotoScene
    {
        private const int Width = 512, Height = 349, Stride = Width * 4;
        private const int MouseY = 117, MouseX = 22;
        private const int MouseAtRest = 2;
        private static readonly Rect Tile = new Rect(0, 0, Width, Height);
        private static readonly Transform Placement = new MatrixTransform(2.35, 0, 0, 2.35, 25, 224);
        private static readonly Brush ClickGlow = PetTheme.Solid(0x33CDAF, 108);
        private static readonly double[] MouseXByFrame = { 116, 131, 147, 161, 174, 193 };
        private static readonly int[] ShellOffsets = { -37, -19, 0, 13, 27, 38 };
        private readonly BitmapSource[] keyboard = new BitmapSource[9];
        private readonly BitmapSource[] mouse = new BitmapSource[6];
        private readonly IdlePhotoScene other;
        private readonly BitmapSource[] lowerHead, leftStroke, rightStroke, slidesWithSteps;
        private readonly PhotoEyelids eyelids;

        internal PhotoScene(int skin = 0)
        {
            var keys = PetCostume.Asset("KeyInbetweens", 18, 245);
            var slides = PhotoSkin.Asset("MouseInbetweens", 128, 249, skin);

            // Match the fixed laptop edge in all rows with integer pixel offsets.
            int[] rowStart = { 0, 330, 669 };
            for (int i = 0; i < keyboard.Length; i++)
                keyboard[i] = PhotoSkin.Key(KeyFrame(keys, new Int32Rect(i % 3 * Width, rowStart[i / 3], Width, Height)), skin, i);

            var original = MarkLaptop(keyboard[0]);
            var stationary = Pixels(original);
            var hardware = ExposedDeck(stationary, Pixels(keyboard[2]));
            var cells = new byte[mouse.Length][];
            for (int i = 0; i < cells.Length; i++)
            {
                cells[i] = new byte[Width * 512 * 4];
                slides.CopyPixels(new Int32Rect(i % 3 * Width, i / 3 * 512, Width, 512), cells[i], Stride, 0);
            }

            // Use the center pose for the entire shoulder join in every mouse frame.
            mouse[MouseAtRest] = AssembleSlide(stationary, cells[MouseAtRest], MouseWeights(false), MouseAtRest, hardware);
            var mouseRest = Pixels(mouse[MouseAtRest]);
            var motion = MouseWeights(true);
            for (int i = 0; i < mouse.Length; i++)
                if (i != MouseAtRest)
                    mouse[i] = AssembleSlide(mouseRest, cells[i], motion, i, hardware);

            // Use one photographed desktop. Each typing exposure contributes only the cat,
            // including the part of its paw that briefly covers the keys.
            var desk = MakeTypingDesk(mouseRest, Pixels(CoffeePhotoScene.PawFreePhoto(skin)));
            for (int i = 1; i < keyboard.Length; i++)
                keyboard[i] = FixHardware(desk, keyboard[i], i - 1);
            keyboard[0] = mouse[MouseAtRest];
            eyelids = new PhotoEyelids(keyboard[0]);
            other = new IdlePhotoScene(keyboard[0], Image(desk), skin);
            lowerHead = IdlePhotoScene.AddSteps(new[] { keyboard[0], keyboard[1], keyboard[2], keyboard[3], keyboard[4] }, 3);
            leftStroke = IdlePhotoScene.AddSteps(new[] { keyboard[4], keyboard[5], keyboard[6] }, 3);
            rightStroke = IdlePhotoScene.AddSteps(new[] { keyboard[4], keyboard[7], keyboard[8] }, 3);
            slidesWithSteps = IdlePhotoScene.AddSteps(mouse, 3);
        }

        internal void Draw(DrawingContext drawing, PetPose pose, double progress, double left, double right,
            double movement, double dx, double dy, double press)
        {
            bool operatingMouse = movement > 0.045 || Math.Abs(dx) + Math.Abs(dy) > 0.25 || press > 0.06;
            drawing.PushTransform(Placement);
            if (other.TryDraw(drawing, pose))
            {
                drawing.Pop();
                return;
            }
            if (progress > 0.025)
                drawing.DrawImage(KeyPose(progress, left, right), Tile);
            else if (operatingMouse)
            {
                double state = MousePosition(dx, dy);
                int frame = (int)Math.Round(state);
                drawing.DrawImage(IdlePhotoScene.At(slidesWithSteps, state / (mouse.Length - 1)), Tile);
                if (press > 0.09)
                {
                    drawing.PushOpacity(press);
                    drawing.DrawEllipse(ClickGlow, null, new Point(MouseXByFrame[frame] + 8, 320), 8, 3.2);
                    drawing.Pop();
                }
            }
            else
                drawing.DrawImage(keyboard[0], Tile);
            other.DrawRestingMug(drawing);
            if (progress <= 0.025)
                eyelids.Draw(drawing, pose.Eyelids);
            drawing.Pop();
        }

        private BitmapSource KeyPose(double reach, double left, double right)
        {
            if (reach < .94)
                return IdlePhotoScene.At(lowerHead, reach / .94);
            return left >= right ? IdlePhotoScene.At(leftStroke, left) :
                IdlePhotoScene.At(rightStroke, right);
        }

        private static double MousePosition(double x, double y)
        {
            double axis = Math.Max(-13, Math.Min(13, x - y * .50));
            return MouseAtRest + axis * (axis >= 0 ? 3 : 2) / 13;
        }

        private static byte[] ExposedDeck(byte[] original, byte[] raised)
        {
            var clean = (byte[])original.Clone();
            // The higher paw in the third exposure reveals the aluminum beneath the idle toes.
            for (int y = 273; y < 311; y++)
                for (int x = 172; x < 225; x++)
                {
                    double w = IdleMotion.Ease((x - 172) / 10.0) * IdleMotion.Ease((225 - x) / 14.0) *
                        IdleMotion.Ease((y - 273) / 5.0) * IdleMotion.Ease((311 - y) / 8.0);
                    Blend(clean, raised, (y * Width + x) * 4, w);
                }
            return clean;
        }

        private static BitmapSource MarkLaptop(BitmapSource original)
        {
            // Place the badge in the plane of the photographed lid, then bake it into
            // the shared hardware plate before any of the moving regions are assembled.
            var visual = new DrawingVisual();
            using (var d = visual.RenderOpen())
            {
                d.DrawImage(original, Tile);
                d.PushTransform(new TranslateTransform(389.5, 224));
                d.PushTransform(new MatrixTransform(.405, -.047, -.132, .48, 0, 0));
                d.PushTransform(new TranslateTransform(-623.5, -838.5));
                var ink = new LinearGradientBrush(Color.FromRgb(92, 91, 94), Color.FromRgb(51, 51, 54), 72);
                d.DrawGeometry(ink, null, DeskEquipment.Badge);
                d.Pop();
                d.Pop();
                d.Pop();
            }
            var marked = new RenderTargetBitmap(Width, Height, 96, 96, PixelFormats.Pbgra32);
            marked.Render(visual);
            var result = new FormatConvertedBitmap(marked, PixelFormats.Bgra32, null, 0);
            result.Freeze();
            return result;
        }

        private static double[] MouseWeights(bool moving)
        {
            var weights = new double[Width * Height];
            for (int y = 172; y < 344; y++)
            {
                double far = 223 + 70 * IdleMotion.Ease((y - 255) / 75.0);
                for (int x = 0; x < far; x++)
                {
                    double shoulder = (moving ? 200 : 171) + .28 * Math.Max(0, x - 120);
                    weights[y * Width + x] = IdleMotion.Ease((y - shoulder) / (moving ? 39.0 : 61.0)) *
                        IdleMotion.Ease((344 - y) / 16.0) * IdleMotion.Ease((far - x) / 28.0);
                }
            }
            return weights;
        }

        private static BitmapSource AssembleSlide(byte[] stationary, byte[] moving, double[] weights, int frame, byte[] hardware)
        {
            var output = (byte[])stationary.Clone();
            // The stroke comes from one exposure of the chest, shoulder, whole foreleg and paw.
            // The join is above the shoulder and to the right of the motion, away from the wrist.
            for (int y = 172; y < 344; y++)
                for (int x = 0; x < 293; x++)
                {
                    int i = y * Width + x;
                    double w = weights[i];
                    int dest = i * 4;
                    // Behind the operating paw and mouse, the deck and hinge are one exposure.
                    // Even at the far end of a slide the hardware meets the same lid edge.
                    if (x >= 178 && y >= 272 - (x - 190) * .17 && y < 336)
                    {
                        double offset = ShellOffsets[frame];
                        double pawEdge = 187 - .027 * (y - 277) * (y - 277);
                        double shell = (y - 307.5) / 17.5;
                        double mouseEdge = Math.Abs(shell) < 1 ? 156 + 59 * Math.Sqrt(1 - shell * shell) : 97;
                        double foreground = IdleMotion.Ease((Math.Max(pawEdge, mouseEdge) + offset + 2 - x) / 3.0);
                        double deck = IdleMotion.Ease((y - 272 + (x - 190) * .17) / 13.0);
                        double restore = deck * IdleMotion.Ease((x - 178) / 13.0) * (1 - foreground);
                        if (restore > 0)
                        {
                            Blend(output, hardware, dest, restore);
                            w *= 1 - restore;
                        }
                    }
                    if (w == 0 || stationary[dest + 3] == 0)
                        continue;
                    int source = ((y + MouseY) * Width + x + MouseX) * 4;
                    w *= IdleMotion.Ease(moving[source + 3] / 245.0);
                    for (int channel = 0; channel < 3; channel++)
                        output[dest + channel] = (byte)Math.Round(output[dest + channel] +
                            (moving[source + channel] - output[dest + channel]) * w);
                }
            return Image(output);
        }

        // Contact lines traced around the bottom of the chest and both paws in each exposure.
        // Past this line the keyboard, mouse, and desktop are all from the stationary frame.
        internal static readonly Point[][] KeyContacts =
        {
            Contact(30,300, 58,294, 97,297, 133,294, 151,288, 168,280, 207,282, 225,284, 250,279, 268,284, 310,284),
            Contact(30,298, 58,292, 94,294, 125,290, 151,283, 175,272, 204,272, 229,277, 254,282, 275,284, 310,284),
            Contact(30,302, 65,293, 106,294, 145,292, 178,283, 208,270, 232,271, 252,279, 270,285, 310,285),
            Contact(30,303, 65,296, 107,300, 143,303, 179,303, 198,307, 220,304, 235,294, 255,284, 272,292, 310,292),
            Contact(30,303, 65,296, 105,300, 144,304, 176,304, 201,308, 225,302, 238,290, 263,281, 282,282, 310,279),
            Contact(30,315, 64,308, 102,310, 142,308, 174,309, 198,311, 221,307, 238,296, 260,279, 280,277, 310,274),
            Contact(30,314, 65,307, 101,309, 133,309, 157,302, 182,286, 208,282, 235,293, 257,295, 274,303, 310,304),
            Contact(30,314, 65,308, 103,311, 138,310, 160,303, 182,287, 207,282, 230,294, 254,298, 270,301, 310,305)
        };

        private static Point[] Contact(params int[] corners)
        {
            var points = new Point[corners.Length / 2];
            for (int i = 0; i < points.Length; i++)
                points[i] = new Point(corners[2 * i], corners[2 * i + 1]);
            return points;
        }

        internal static double[] ContactLine(Point[] profile)
        {
            var bottom = new double[Width];
            int i = 0;
            for (int x = 0; x < Width; x++)
            {
                while (i < profile.Length - 2 && x > profile[i + 1].X)
                    i++;
                var p = profile[i];
                var q = profile[i + 1];
                double t = Math.Max(0, Math.Min(1, (x - p.X) / (q.X - p.X)));
                bottom[x] = p.Y + (q.Y - p.Y) * t;
            }
            return bottom;
        }

        private static bool OnMouse(int x, int y)
        {
            // Trace the foreground mouse in the neutral photo. Its entire edge stays above
            // the desk plate and below the acting paws, with the original contact shadow.
            double centerX = 155, centerY = 309.5 + .023 * (x - 154);
            double dx = (x - centerX) / 57.0;
            double dy = (y - centerY) / 17.0;
            return dx * dx + dy * dy < 1;
        }

        private static byte[] MakeTypingDesk(byte[] neutral, byte[] clean)
        {
            var result = (byte[])neutral.Clone();
            // The raised-foreleg photo exposes the chest and tabletop hidden under the resting paw.
            for (int y = 228; y < 300; y++)
                for (int x = 75; x < 208; x++)
                {
                    int p = (y * Width + x) * 4;
                    if (neutral[p + 3] == 0 || (OnMouse(x, y) && y >= 299))
                        continue;
                    double w = IdleMotion.Ease((x - 75) / 40.0) * IdleMotion.Ease((208 - x) / 14.0) *
                        IdleMotion.Ease((y - 228) / 27.0);
                    Blend(result, clean, p, w * clean[p + 3] / 255.0);

                    // Fill the top of the mouse hidden by the resting toes using its own shell.
                    if (x >= 121 && x < 198 && y >= 291 && y < 299)
                    {
                        double ridge = 291.8 + .0047 * (x - 154) * (x - 154);
                        double shell = IdleMotion.Ease((y - ridge) / 2.8) *
                            IdleMotion.Ease((x - 121) / 9.0) * IdleMotion.Ease((198 - x) / 8.0);
                        for (int c = 0; c < 3; c++)
                        {
                            double value = neutral[p + 7 * Stride + c] * (.93 + .07 * IdleMotion.Ease((y - ridge) / 5.0));
                            result[p + c] = (byte)Math.Round(result[p + c] + (value - result[p + c]) * shell);
                        }
                    }
                }
            return result;
        }

        private static BitmapSource FixHardware(byte[] desk, BitmapSource pose, int phase)
        {
            var output = (byte[])desk.Clone();
            var cat = Pixels(pose);
            var border = ContactLine(KeyContacts[phase]);
            for (int y = 0; y < Height; y++)
            {
                double lidStart = 332 - 0.271 * Math.Max(0, y - 146);
                for (int x = 0; x < lidStart; x++)
                {
                    if (OnMouse(x, y))
                        continue;
                    int p = (y * Width + x) * 4;
                    double w = IdleMotion.Ease((border[x] - y) / 4.0) * IdleMotion.Ease((lidStart - x) / 9.0);
                    Blend(output, cat, p, w);
                }
            }
            return Image(output);
        }

        private static void Blend(byte[] result, byte[] source, int p, double weight)
        {
            if (weight <= 0)
                return;
            if (weight >= 1)
            {
                Array.Copy(source, p, result, p, 4);
                return;
            }
            double a = result[p + 3] * (1 - weight), b = source[p + 3] * weight;
            double alpha = a + b;
            if (alpha > 0)
                for (int c = 0; c < 3; c++)
                    result[p + c] = (byte)Math.Round((result[p + c] * a + source[p + c] * b) / alpha);
            result[p + 3] = (byte)Math.Round(alpha);
        }

        private static byte[] Pixels(BitmapSource frame)
        {
            var buffer = new byte[Width * Height * 4];
            frame.CopyPixels(buffer, Stride, 0);
            return buffer;
        }

        private static BitmapSource Image(byte[] buffer)
        {
            var image = BitmapSource.Create(Width, Height, 96, 96, PixelFormats.Bgra32, null, buffer, Stride);
            image.Freeze();
            return image;
        }

        private static BitmapSource KeyFrame(BitmapSource sheet, Int32Rect area)
        {
            int stride = Width * 4;
            int size = Width * Height;
            var pixels = new byte[size * 4];
            sheet.CopyPixels(area, pixels, stride, 0);

            // A near-white matte surrounds the transparent subject in the source. Remove it only
            // when it is connected to the outside of its cell, so white paws and fur stay intact.
            var outside = new bool[size];
            var queue = new int[size];
            int head = 0, tail = 0;
            for (int x = 0; x < Width; x++)
            {
                Visit(pixels, outside, queue, ref tail, x);
                Visit(pixels, outside, queue, ref tail, (Height - 1) * Width + x);
            }
            for (int y = 1; y < Height - 1; y++)
            {
                Visit(pixels, outside, queue, ref tail, y * Width);
                Visit(pixels, outside, queue, ref tail, (y + 1) * Width - 1);
            }
            while (head < tail)
            {
                int current = queue[head++];
                int x = current % Width, y = current / Width;
                if (x != 0) Visit(pixels, outside, queue, ref tail, current - 1);
                if (x != Width - 1) Visit(pixels, outside, queue, ref tail, current + 1);
                if (y != 0) Visit(pixels, outside, queue, ref tail, current - Width);
                if (y != Height - 1) Visit(pixels, outside, queue, ref tail, current + Width);
            }

            // Trim any small, disconnected edge artifacts, including fragments of a neighboring cell.
            var keep = new bool[size];
            head = tail = 0;
            int anchor = 300 * Width + 364;
            keep[anchor] = true;
            queue[tail++] = anchor;
            while (head < tail)
            {
                int current = queue[head++];
                int x = current % Width, y = current / Width;
                if (x != 0) Keep(outside, keep, queue, ref tail, current - 1);
                if (x != Width - 1) Keep(outside, keep, queue, ref tail, current + 1);
                if (y != 0) Keep(outside, keep, queue, ref tail, current - Width);
                if (y != Height - 1) Keep(outside, keep, queue, ref tail, current + Width);
            }

            for (int i = 0; i < size; i++)
            {
                int p = i * 4;
                if (!keep[i])
                    pixels[p] = pixels[p + 1] = pixels[p + 2] = pixels[p + 3] = 0;
                else
                    pixels[p + 3] = 255;
            }
            var frame = BitmapSource.Create(Width, Height, 96, 96, PixelFormats.Bgra32, null, pixels, stride);
            frame.Freeze();
            return frame;
        }

        private static void Visit(byte[] pixels, bool[] selected, int[] queue, ref int end, int i)
        {
            if (selected[i])
                return;
            int p = i * 4;
            int min = Math.Min(pixels[p], Math.Min(pixels[p + 1], pixels[p + 2]));
            int max = Math.Max(pixels[p], Math.Max(pixels[p + 1], pixels[p + 2]));
            if (pixels[p + 3] != 0 && (min < 233 || max - min > 16))
                return;
            selected[i] = true;
            queue[end++] = i;
        }

        private static void Keep(bool[] outside, bool[] selected, int[] queue, ref int end, int i)
        {
            if (outside[i] || selected[i])
                return;
            selected[i] = true;
            queue[end++] = i;
        }

    }
}
