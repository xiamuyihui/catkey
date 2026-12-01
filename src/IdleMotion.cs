using System;

namespace KeyPaw
{
    internal enum PetAction { None, Blink, Yawn, Coffee, Keyboard, Mouse }
    internal struct PetPose
    {
        internal double Eyelids;
        internal double Yawn;
        internal double CupOpacity;
        internal double CupLift;
        internal double CupGrip;
        internal double CupTilt;
    }

    internal sealed class IdleMotion
    {
        internal const double YawnDelay = 14;
        internal const double CoffeeDelay = 25;
        private const double Never = double.NegativeInfinity;
        private const double BlinkDuration = 0.20;
        private const double YawnDuration = 3.42;
        private const double CoffeeDuration = 5.34;
        private const double YawnRelease = 0.20;
        private const double CoffeeRelease = 0.82;
        private readonly Random timing = new Random();
        private bool running;
        private double nextBlink, nextYawn, nextCoffee;
        private double blinkStart = Never, yawnStart = Never, coffeeStart = Never;
        private double yawnReleaseAt = Never, coffeeReleaseAt = Never;
        private PetPose interrupted;
        private PetAction preview;
        private double previewStart, previewDuration;

        internal void Resume(double now)
        {
            if (running)
                return;
            running = true;
            nextBlink = now + 2.8;
            nextYawn = now + YawnDelay;
            nextCoffee = now + CoffeeDelay;
        }

        internal void Stop()
        {
            running = false;
            preview = PetAction.None;
            blinkStart = yawnStart = coffeeStart = yawnReleaseAt = coffeeReleaseAt = Never;
        }

        internal void Play(PetAction action, double now)
        {
            preview = action;
            previewStart = now;
            switch (action)
            {
                case PetAction.Blink: previewDuration = 1.15; break;
                case PetAction.Yawn: previewDuration = YawnDuration; break;
                case PetAction.Coffee: previewDuration = CoffeeDuration; break;
                default: previewDuration = 2.55; break;
            }
            blinkStart = yawnStart = coffeeStart = yawnReleaseAt = coffeeReleaseAt = Never;
            double end = now + previewDuration;
            nextBlink = end + 2.8;
            nextYawn = end + YawnDelay;
            nextCoffee = end + CoffeeDelay;
        }

        internal double PreviewTime(PetAction action, double now)
        {
            return preview == action && InPreview(now) ? now - previewStart : -1;
        }

        private bool InPreview(double now)
        {
            return preview != PetAction.None && Within(now, previewStart, previewDuration);
        }

        internal void OnActivity(double now)
        {
            if (!running || InPreview(now))
                return;
            nextYawn = now + YawnDelay;
            nextCoffee = now + CoffeeDelay;

            if (Within(now, yawnStart, YawnDuration))
            {
                interrupted.Yawn = YawnAt(now - yawnStart);
                yawnReleaseAt = now;
                yawnStart = Never;
            }

            if (Within(now, coffeeStart, CoffeeDuration))
            {
                interrupted = CoffeeAt(now - coffeeStart);
                coffeeReleaseAt = now;
                coffeeStart = Never;
            }
        }

        internal void Schedule(double now)
        {
            if (!running || InPreview(now))
                return;
            if (now >= nextBlink)
            {
                blinkStart = now;
                nextBlink = now + 3.1 + timing.NextDouble() * 2.9;
            }

            if (now >= nextYawn && !Within(now, coffeeStart, CoffeeDuration))
            {
                yawnStart = now;
                nextYawn = now + 43;
            }

            if (now >= nextCoffee && !Within(now, yawnStart, YawnDuration))
            {
                coffeeStart = now;
                nextCoffee = now + 49;
            }
        }

        internal bool IsMoving(double now)
        {
            return InPreview(now) || (running && (Within(now, blinkStart, BlinkDuration) ||
                Within(now, yawnStart, YawnDuration) || Within(now, coffeeStart, CoffeeDuration) ||
                Within(now, yawnReleaseAt, YawnRelease) || Within(now, coffeeReleaseAt, CoffeeRelease)));
        }

        internal PetPose PoseAt(double now)
        {
            if (InPreview(now))
            {
                double t = now - previewStart;
                if (preview == PetAction.Blink)
                    return new PetPose { Eyelids = Math.Max(BlinkAt(t - 0.18), BlinkAt(t - 0.76)) };
                if (preview == PetAction.Yawn)
                {
                    double open = YawnAt(t);
                    return new PetPose { Yawn = open, Eyelids = open * 0.88 };
                }
                if (preview == PetAction.Coffee)
                    return CoffeeAt(t);
                return new PetPose();
            }
            if (!running)
                return new PetPose();

            double closed = BlinkAt(now - blinkStart);
            double yawn = Math.Max(YawnAt(now - yawnStart),
                interrupted.Yawn * Ease(1 - (now - yawnReleaseAt) / YawnRelease));
            PetPose pose = CoffeeAt(now - coffeeStart);
            double release = Ease(1 - (now - coffeeReleaseAt) / CoffeeRelease);
            if (release > 0)
            {
                pose.CupOpacity = interrupted.CupOpacity * release;
                double elapsed = now - coffeeReleaseAt;
                pose.CupLift = interrupted.CupLift * Ease(1 - elapsed / 0.62);
                pose.CupGrip = interrupted.CupGrip * Ease((CoffeeRelease - elapsed) / 0.2);
                pose.CupTilt = interrupted.CupTilt * Ease(1 - (now - coffeeReleaseAt) / 0.27);
            }
            pose.Yawn = yawn;
            pose.Eyelids = Math.Max(pose.Eyelids, Math.Max(closed, yawn * 0.88));
            return pose;
        }

        private static double BlinkAt(double time)
        {
            return time < 0.075 ? Ease(time / 0.075) : Ease((BlinkDuration - time) / 0.125);
        }

        private static double YawnAt(double time)
        {
            return Ease(time / 1.57) * Ease((YawnDuration - time) / 1.78);
        }

        private static PetPose CoffeeAt(double time)
        {
            return new PetPose
            {
                CupOpacity = Ease(time / 0.35) * Ease((CoffeeDuration - time) / 0.44),
                CupGrip = Ease(time / 0.60) * Ease((5.25 - time) / 0.64),
                CupLift = Ease((time - 0.64) / 1.13) * Ease((4.60 - time) / 1.38),
                CupTilt = Ease((time - 1.94) / 0.50) * Ease((3.22 - time) / 0.52),
                Eyelids = Ease((time - 1.77) / 0.48) * Ease((3.14 - time) / 0.55) * 0.34
            };
        }

        private static bool Within(double time, double start, double duration)
        {
            return time >= start && time - start < duration;
        }

        internal static double Ease(double time)
        {
            double t = Math.Max(0, Math.Min(1, time));
            return t * t * (3 - 2 * t);
        }
    }
}
