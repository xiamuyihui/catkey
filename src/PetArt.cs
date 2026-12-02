using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using System.Windows.Media.Animation;

namespace KeyPaw
{
    internal sealed class PetArt : FrameworkElement
    {
        private const double ArtWidth = 1254;
        internal const double AspectHeight = 1060 / ArtWidth;
        private const double TapDuration = 0.168;
        private readonly DispatcherTimer metrics, idleClock;
        private bool animating;
        private bool highRefreshActive;
        private static readonly DependencyProperty FramePhaseProperty = DependencyProperty.Register(
            "FramePhase", typeof(double), typeof(PetArt),
            new PropertyMetadata(0.0, (owner, change) => {
                var art = (PetArt)owner;
                if (art.highRefreshActive) art.Advance();
            }));
        private static readonly DoubleAnimation ActiveFrameClock = MakeFrameClock();

        private static DoubleAnimation MakeFrameClock()
        {
            var timeline = new DoubleAnimation(0, 1, TimeSpan.FromSeconds(1)) {
                RepeatBehavior = RepeatBehavior.Forever
            };
            Timeline.SetDesiredFrameRate(timeline, 120);
            timeline.Freeze();
            return timeline;
        }
        private TimeSpan lastRender = TimeSpan.MinValue;
        private readonly IdleMotion idle = new IdleMotion();
        private readonly DeskEquipment desk = new DeskEquipment();
        private readonly TypingStats stats = new TypingStats();
        private PetTheme theme;
        private PetCostume cat;
        private bool laptop, glasses, headphones, showStats, usePhoto;
        private PhotoScene photo;
        private BlackPhotoScene blackPhoto;
        private int photoSkin = -1;
        private readonly Stopwatch clock = Stopwatch.StartNew();
        private readonly InputBubbles bubbles = new InputBubbles();
        private static readonly MouseButtons[] MouseSignals = { MouseButtons.Left, MouseButtons.Right, MouseButtons.Middle,
            MouseButtons.Back, MouseButtons.Forward, MouseButtons.VerticalWheel, MouseButtons.HorizontalWheel };
        private double leftTap = double.NegativeInfinity;
        private double rightTap = double.NegativeInfinity;
        private bool nextIsLeft = true;
        private double mouseUntil, mousePressed = double.NegativeInfinity;
        private double keysUntil, keysReach;
        private double mouseReach, mouseX, mouseY, targetX, targetY, lastFrame;
        private MouseButtons lastMouseButton;
        private short lastWheel;
        private static readonly Brush PawShadow = PetTheme.Solid(0x14121E, 85);
        private static readonly Transform MousePosition = new TranslateTransform(145, 155);
        private static readonly Transform PhotoHudPosition = new TranslateTransform(0, 68);

        internal PetArt(Settings settings)
        {
            RenderOptions.SetBitmapScalingMode(this, BitmapScalingMode.HighQuality);
            idleClock = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(120) };
            idleClock.Tick += (sender, args) =>
            {
                double now = clock.Elapsed.TotalSeconds;
                idle.Schedule(now);
                if (idle.IsMoving(now))
                    Wake(now);
            };
            metrics = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(500) };
            metrics.Tick += (sender, args) =>
            {
                if (!stats.NeedsRefresh(clock.Elapsed.TotalSeconds))
                    metrics.Stop();
                InvalidateVisual();
            };
            ApplyAppearance(settings);
        }

        internal void ApplyAppearance(Settings settings)
        {
            PetTheme selectedTheme = PetTheme.All[settings.ThemeIndex];
            bool selectedLaptop = settings.EquipmentIndex == 1;
            if (selectedTheme != theme || selectedLaptop != laptop)
                desk.Apply(selectedTheme, selectedLaptop);

            usePhoto = settings.PhotoStyle;
            if (usePhoto && (photoSkin < 0 || photoSkin != settings.PhotoSkinIndex))
            {
                if(settings.PhotoSkinIndex == 1) blackPhoto = new BlackPhotoScene();
                else photo = new PhotoScene();
                photoSkin = settings.PhotoSkinIndex;
            }
            theme = selectedTheme;
            cat = PetCostume.All[settings.CatIndex];
            laptop = selectedLaptop;
            glasses = settings.Glasses;
            headphones = settings.Headphones;
            showStats = settings.ShowStats;
            if (showStats && stats.NeedsRefresh(clock.Elapsed.TotalSeconds))
                metrics.Start();
            else
                metrics.Stop();
            InvalidateVisual();
        }

        internal void Resume()
        {
            idle.Resume(clock.Elapsed.TotalSeconds);
            idleClock.Start();
        }

        internal void Tap(string label, bool printable)
        {
            double now = clock.Elapsed.TotalSeconds;
            idle.OnActivity(now);
            double contact = usePhoto ? now + 0.28 * (1 - keysReach) : now;
            if (nextIsLeft)
                leftTap = contact;
            else
                rightTap = contact;
            nextIsLeft = !nextIsLeft;
            keysUntil = now + 0.72;
            mouseUntil = Math.Min(mouseUntil, now + 0.03);
            bubbles.Key(label, printable, now);
            stats.Tap(now);
            if (showStats && !metrics.IsEnabled)
                metrics.Start();
            Wake(now);
        }

        internal void MouseInput(int x, int y, MouseButtons buttons, short wheel)
        {
            double now = clock.Elapsed.TotalSeconds;
            bool active = x != 0 || y != 0;
            if (active)
            {
                targetX = Clamp(targetX * (usePhoto ? 0.68 : 0.55) + x * (usePhoto ? 0.58 : 0.8), -13, 13);
                targetY = Clamp(targetY * 0.55 + y * 0.45, -6, 7);
            }

            foreach (MouseButtons button in MouseSignals)
            {
                if ((buttons & button) == 0)
                    continue;
                string label = MouseLabel(button, wheel);
                active = true;
                mousePressed = now;
                lastMouseButton = button;
                lastWheel = wheel;
                bubbles.Mouse(label, now);
            }

            if (!active)
                return;
            idle.OnActivity(now);
            keysUntil = Math.Min(keysUntil, now);
            mouseUntil = now + 0.48;
            Wake(now);
        }

        internal void Demonstrate(PetAction action)
        {
            double now = clock.Elapsed.TotalSeconds;
            idle.Play(action, now);
            Wake(now);
        }

        internal void ClearKeyboardBubbles()
        {
            bubbles.ClearKeyboard();
            InvalidateVisual();
        }

        private void Wake(double now)
        {
            if (animating)
                return;
            lastFrame = now;
            lastRender = TimeSpan.MinValue;
            animating = true;
            highRefreshActive = usePhoto && photoSkin == 1;
            if (highRefreshActive)
                BeginAnimation(FramePhaseProperty, ActiveFrameClock);
            else
                CompositionTarget.Rendering += RenderFrame;
            InvalidateVisual();
        }

        private void StopMotion()
        {
            if (!animating)
                return;
            animating = false;
            if (highRefreshActive)
            {
                highRefreshActive = false;
                BeginAnimation(FramePhaseProperty, null);
            }
            else CompositionTarget.Rendering -= RenderFrame;
        }

        private void RenderFrame(object sender, EventArgs args)
        {
            var update = (RenderingEventArgs)args;
            if (lastRender == update.RenderingTime)
                return;
            lastRender = update.RenderingTime;
            Advance();
        }

        private void Advance()
        {
            double now = clock.Elapsed.TotalSeconds;
            double elapsed = Math.Min(0.05, now - lastFrame);
            lastFrame = now;
            double reachDelta = elapsed * 8.0;
            bool usingMouse = now < mouseUntil;
            bool typing = now < keysUntil;
            double reachSpeed = usePhoto ? (typing ? 2.75 : 1.55) : 7.5;
            keysReach = Clamp(keysReach + (typing ? 1 : -1) * elapsed * reachSpeed, 0, 1);
            mouseReach = usingMouse ? Math.Min(1, mouseReach + reachDelta) : Math.Max(0, mouseReach - reachDelta);
            double factor = 1 - Math.Exp(-(usePhoto ? 9 : 18) * elapsed);
            double xStep = ((usingMouse ? targetX : 0) - mouseX) * factor;
            double yStep = ((usingMouse ? targetY : 0) - mouseY) * factor;
            double limit = 175 * elapsed;
            mouseX += usePhoto ? Clamp(xStep, -limit, limit) : xStep;
            mouseY += usePhoto ? Clamp(yStep, -limit, limit) : yStep;
            bool showBubbles = bubbles.IsActive(now);
            if (!usingMouse && mouseReach == 0 && now - Math.Max(leftTap, rightTap) >= TapDuration && !showBubbles
                && Math.Abs(mouseX) < 0.25 && Math.Abs(mouseY) < 0.25 && keysReach == 0 && !idle.IsMoving(now))
            {
                mouseX = mouseY = targetX = targetY = 0;
                StopMotion();
            }
            InvalidateVisual();
        }

        internal void Rest()
        {
            StopMotion();
            metrics.Stop();
            idleClock.Stop();
            idle.Stop();
            stats.ResetWindow();
            leftTap = rightTap = double.NegativeInfinity;
            nextIsLeft = true;
            keysUntil = keysReach = 0;
            mouseUntil = mouseReach = mouseX = mouseY = targetX = targetY = 0;
            mousePressed = double.NegativeInfinity;
            bubbles.Clear();
            InvalidateVisual();
        }

        protected override void OnRender(DrawingContext drawing)
        {
            if (ActualWidth <= 0 || ActualHeight <= 0)
                return;
            double scale = ActualWidth / ArtWidth;
            drawing.PushTransform(new ScaleTransform(scale, scale));
            double now = clock.Elapsed.TotalSeconds;
            double left = Strike(now - leftTap);
            double right = Strike(now - rightTap);
            double pulse = Math.Max(0, 1 - (now - mousePressed) / 0.26);
            double keys = keysReach;
            double dx = mouseX, dy = mouseY, reach = mouseReach;
            double typing = idle.PreviewTime(PetAction.Keyboard, now);
            double mousing = idle.PreviewTime(PetAction.Mouse, now);
            if (typing >= 0)
            {
                keys = IdleMotion.Ease(typing / 0.57) * IdleMotion.Ease((2.55 - typing) / 0.68);
                double rhythm = Math.Max(0, typing - 0.19);
                left = PhotoStroke(rhythm % 0.47) * keys;
                right = PhotoStroke((rhythm + 0.235) % 0.47) * keys;
            }
            else if (mousing >= 0)
            {
                reach = IdleMotion.Ease(mousing / 0.24) * IdleMotion.Ease((2.55 - mousing) / 0.29);
                dx = 14 * Math.Sin(mousing * 4.7) * reach;
                dy = 7 * Math.Sin(mousing * 7.1) * reach;
                pulse = Math.Max(ClickPulse(mousing - 0.74), ClickPulse(mousing - 1.64));
            }

            PetPose pose = idle.PoseAt(now);
            if (usePhoto)
            {
                double near = typing >= 0 ? left : PhotoStroke(now - leftTap);
                double far = typing >= 0 ? right : PhotoStroke(now - rightTap);
                if(photoSkin == 1)
                {
                    blackPhoto.SetDisplayWidth(scale * 1.88 * 640 * VisualTreeHelper.GetDpi(this).DpiScaleX);
                    blackPhoto.Draw(drawing, pose, keys, near, far, reach, dx, dy, pulse);
                }
                else photo.Draw(drawing, pose, keys, near, far, reach, dx, dy, pulse);
            }
            else
                DrawClassic(drawing, now, pose, left, right * (1 - reach), pulse, dx, dy, reach);

            double dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip * scale;
            if (usePhoto)
                drawing.PushTransform(PhotoHudPosition);
            if (showStats)
                stats.Draw(drawing, theme, now, dpi);
            bubbles.Draw(drawing, theme, now, dpi, showStats ? 119 : 10);
            if (usePhoto)
                drawing.Pop();
            drawing.Pop();
        }

        private void DrawClassic(DrawingContext drawing, double now, PetPose pose, double left, double right,
            double pulse, double dx, double dy, double reach)
        {
            double keyboardY = laptop ? 725 : 827;
            double lift = pose.CupLift;
            var cup = new Point(Blend(181, cat.Mouth.X + 4, lift), Blend(935, cat.Mouth.Y + 31, lift));

            if (pose.Yawn > 0 || lift > 0)
                drawing.PushTransform(new TranslateTransform(0, 8 * lift - 5 * pose.Yawn));
            cat.Draw(drawing, theme, glasses, headphones, pose);
            if (pose.Yawn > 0 || lift > 0)
                drawing.Pop();
            desk.Draw(drawing, theme, laptop, left, right);
            drawing.PushTransform(MousePosition);
            PetMouse.Draw(drawing, theme, dx, dy, lastMouseButton, pulse, lastWheel);
            drawing.Pop();

            double grip = pose.CupOpacity * (0.36 + 0.64 * lift);
            DrawPaw(drawing, Blend(414, cup.X - 108, grip), Blend(keyboardY, cup.Y - 84, grip),
                Blend(-11, -32, grip), left);
            DrawPaw(drawing, 704 + (296 + dx) * reach, Blend(keyboardY, 861 + dy, reach),
                12 - 33 * reach, right, reach, pulse);

            if (laptop)
                desk.DrawLaptopLid(drawing, theme, left, right);
            CoffeeCup.Draw(drawing, theme, cup, pose, now);

            drawing.PushTransform(MousePosition);
            PetMouse.DrawSignal(drawing, theme, dx, dy, lastMouseButton, pulse);
            drawing.Pop();

        }

        private void DrawPaw(DrawingContext drawing, double x, double y, double angle, double strike,
            double reach = 0, double mousePress = 0)
        {
            double pawY = y + 29 * strike + 12 * reach * mousePress;
            drawing.PushOpacity(0.64 + 0.36 * strike);
            drawing.DrawEllipse(PawShadow, null, new Point(x + 73, pawY + 123), 59, 13);
            drawing.Pop();
            drawing.PushTransform(new RotateTransform(angle * (1 - 0.65 * strike), x + 73, pawY + 26));
            drawing.DrawImage(cat.Paw, new Rect(x, pawY, 144 + 6 * strike, 130 - 12 * strike));
            drawing.Pop();
        }

        private static string MouseLabel(MouseButtons button, short wheel)
        {
            switch (button)
            {
                case MouseButtons.Left: return "鼠标左键";
                case MouseButtons.Right: return "鼠标右键";
                case MouseButtons.Middle: return "鼠标中键";
                case MouseButtons.Back: return "鼠标侧键 ←";
                case MouseButtons.Forward: return "鼠标侧键 →";
                case MouseButtons.VerticalWheel: return wheel < 0 ? "滚轮 ↓" : "滚轮 ↑";
                case MouseButtons.HorizontalWheel: return wheel < 0 ? "滚轮 ←" : "滚轮 →";
                default: throw new ArgumentOutOfRangeException("button");
            }
        }

        private static double Blend(double start, double end, double fraction)
        {
            return start + (end - start) * fraction;
        }

        private static double Clamp(double value, double min, double max)
        {
            return Math.Min(max, Math.Max(min, value));
        }

        private static double ClickPulse(double elapsed)
        {
            return elapsed < 0 ? 0 : Math.Max(0, 1 - elapsed / 0.26);
        }

        private static double PhotoStroke(double time)
        {
            if (time < 0)
                return 0;
            return IdleMotion.Ease(time / 0.08) * IdleMotion.Ease((0.245 - time) / 0.13);
        }

        private static double Strike(double elapsed)
        {
            const double hold = 0.036;
            if (elapsed < 0)
                return 0;
            if (elapsed <= hold)
                return 1;
            if (elapsed >= TapDuration)
                return 0;
            double remaining = (TapDuration - elapsed) / (TapDuration - hold);
            return remaining * remaining;
        }

    }
}
