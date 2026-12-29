// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using osu.Game.Rulesets.Scoring;

namespace osu.Game.Rulesets.Osu.Scoring
{
    /// <summary>
    /// Fully configurable hit windows for the osu! ruleset.
    /// </summary>
    public class CustomOsuHitWindows : HitWindows
    {
        private readonly bool greatEnabled;
        private readonly bool okEnabled;
        private readonly bool mehEnabled;

        private readonly double great;
        private readonly double ok;
        private readonly double meh;
        private readonly double miss;

        private bool initialised;

        /// <param name="greatEnabled">Whether the 300 window is active.</param>
        /// <param name="okEnabled">Whether the 100 window is active.</param>
        /// <param name="mehEnabled">Whether the 50 window is active.</param>
        /// <param name="great">Maximum offset for a 300.</param>
        /// <param name="ok">Maximum offset for a 100.</param>
        /// <param name="meh">Maximum offset for a 50.</param>
        /// <param name="miss">Maximum offset at which a click is still judged as a miss.</param>
        public CustomOsuHitWindows(bool greatEnabled, bool okEnabled, bool mehEnabled, double great, double ok, double meh, double miss)
        {
            this.greatEnabled = greatEnabled;
            this.okEnabled = okEnabled;
            this.mehEnabled = mehEnabled;

            this.great = Math.Max(0.5, great);
            this.ok = Math.Max(0.5, ok);
            this.meh = Math.Max(0.5, meh);

            double lastActiveWindow = 0.5;

            if (greatEnabled)
                lastActiveWindow = this.great;

            if (okEnabled)
            {
                this.ok = Math.Max(this.ok, lastActiveWindow);
                lastActiveWindow = this.ok;
            }

            if (mehEnabled)
            {
                this.meh = Math.Max(this.meh, lastActiveWindow);
                lastActiveWindow = this.meh;
            }

            this.miss = Math.Max(lastActiveWindow, Math.Max(0.5, miss));

            initialised = true;
        }

        public bool IsWindowEnabled(HitResult result) => result switch
        {
            HitResult.Great => greatEnabled,
            HitResult.Ok => okEnabled,
            HitResult.Meh => mehEnabled,
            _ => false,
        };

        public override bool IsHitResultAllowed(HitResult result)
        {
            // The base constructor runs a DEBUG validity check through this virtual method before
            // the constructor body has run. Always allow Great/Miss during that check so it passes
            // regardless of which windows end up enabled in the settings.
            if (!initialised)
                return result == HitResult.Great || result == HitResult.Miss;

            switch (result)
            {
                case HitResult.Miss:
                    return true;

                case HitResult.Great:
                    return greatEnabled;

                case HitResult.Ok:
                    return okEnabled;

                case HitResult.Meh:
                    return mehEnabled;

                default:
                    return false;
            }
        }

        public override void SetDifficulty(double difficulty)
        {
            // Hit windows are fully controlled by the mod's settings, independent of beatmap difficulty.
        }

        public override double WindowFor(HitResult result)
        {
            switch (result)
            {
                case HitResult.Great:
                    return great;

                case HitResult.Ok:
                    return ok;

                case HitResult.Meh:
                    return meh;

                case HitResult.Miss:
                    return miss;

                default:
                    throw new ArgumentOutOfRangeException(nameof(result), result, null);
            }
        }
    }
}
