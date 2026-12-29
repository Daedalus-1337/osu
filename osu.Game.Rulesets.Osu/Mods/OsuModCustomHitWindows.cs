// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using osu.Framework.Bindables;
using osu.Framework.Graphics.Sprites;
using osu.Framework.Localisation;
using osu.Game.Beatmaps;
using osu.Game.Configuration;
using osu.Game.Graphics;
using osu.Game.Rulesets.Mods;
using osu.Game.Rulesets.Objects;
using osu.Game.Rulesets.Osu.Scoring;
using osu.Game.Rulesets.Scoring;

namespace osu.Game.Rulesets.Osu.Mods
{
    /// <summary>
    /// Replaces the osu! hit windows with configurable ones.
    /// </summary>
    public class OsuModCustomHitWindows : Mod, IApplicableToHitObject
    {
        public override string Name => "Custom Windows";

        public override string Acronym => "CW";

        public override IconUsage? Icon => OsuIcon.ModDifficultyAdjust;

        public override ModType Type => ModType.Conversion;

        public override LocalisableString Description => "Set your own hit timing windows, how many there are, and the miss window.";

        public override bool RequiresConfiguration => true;

        public override Type[] IncompatibleMods => new[]
        {
            typeof(OsuModClassic),
            typeof(OsuModTargetPractice),
        };

        [SettingSource("300 window", "Overall difficulty used for the 300 timing window. Follows the current beatmap's OD until changed.", 1, SettingControlType = typeof(HitWindowSettingsControl))]
        public DifficultyBindable GreatWindow { get; } = createWindowBindable();

        [SettingSource("300 window enabled", "Whether the 300 window is active.", 2, HiddenFromUI = true)]
        public BindableBool GreatWindowEnabled { get; } = new BindableBool(true);

        [SettingSource("100 window", "Overall difficulty used for the 100 timing window. Follows the current beatmap's OD until changed.", 3, SettingControlType = typeof(HitWindowSettingsControl))]
        public DifficultyBindable OkWindow { get; } = createWindowBindable();

        [SettingSource("100 window enabled", "Whether the 100 window is active.", 4, HiddenFromUI = true)]
        public BindableBool OkWindowEnabled { get; } = new BindableBool();

        [SettingSource("50 window", "Overall difficulty used for the 50 timing window. Follows the current beatmap's OD until changed.", 5, SettingControlType = typeof(HitWindowSettingsControl))]
        public DifficultyBindable MehWindow { get; } = createWindowBindable();

        [SettingSource("50 window enabled", "Whether the 50 window is active.", 6, HiddenFromUI = true)]
        public BindableBool MehWindowEnabled { get; } = new BindableBool();

        [SettingSource("Miss window (ms)", "Maximum timing offset from the hit time (in milliseconds, ±) at which a click is still judged as a miss instead of being ignored. Also keeps hit objects alive for this long after they end. Always at least as large as the widest active hit window.", 7)]
        public BindableInt MissWindow { get; } = new BindableInt(400)
        {
            MinValue = 1,
            MaxValue = 2000,
        };

        private static DifficultyBindable createWindowBindable() => new DifficultyBindable
        {
            Precision = 0.1f,
            MinValue = 0,
            MaxValue = 11,
            ReadCurrentFromDifficulty = diff => diff.OverallDifficulty,
        };

        /// <summary>
        /// Converts an OD value to the matching osu! hit window length in milliseconds.
        /// </summary>
        public static double WindowMsForOd(double od, DifficultyRange range)
            => Math.Floor(IBeatmapDifficultyInfo.DifficultyRange(od, range)) - 0.5;

        public void ApplyToHitObject(HitObject hitObject) => applyToHitObjectRecursively(hitObject);

        private void applyToHitObjectRecursively(HitObject hitObject)
        {
            if (hasCustomisableHitWindows(hitObject))
                hitObject.HitWindows = CreateHitWindows(hitObject.HitWindows);

            foreach (var nested in hitObject.NestedHitObjects)
                applyToHitObjectRecursively(nested);
        }

        private static bool hasCustomisableHitWindows(HitObject hitObject)
            => hitObject.HitWindows != null && hitObject.HitWindows != HitWindows.Empty && hitObject.HitWindows.WindowFor(HitResult.Miss) > 0;

        public HitWindows CreateHitWindows(HitWindows? standardWindows = null)
        {
            double great = getWindowMs(GreatWindow, HitResult.Great, OsuHitWindows.GREAT_WINDOW_RANGE, standardWindows);
            double ok = getWindowMs(OkWindow, HitResult.Ok, OsuHitWindows.OK_WINDOW_RANGE, standardWindows);
            double meh = getWindowMs(MehWindow, HitResult.Meh, OsuHitWindows.MEH_WINDOW_RANGE, standardWindows);

            bool greatEnabled = GreatWindowEnabled.Value;
            bool okEnabled = OkWindowEnabled.Value;
            bool mehEnabled = MehWindowEnabled.Value;

            // Fallback for malformed settings (e.g. a hand-edited preset): keep the 300 window active.
            if (!greatEnabled && !okEnabled && !mehEnabled)
                greatEnabled = true;

            return new CustomOsuHitWindows(greatEnabled, okEnabled, mehEnabled, great, ok, meh, MissWindow.Value);
        }

        private static double getWindowMs(DifficultyBindable bindable, HitResult result, DifficultyRange range, HitWindows? standardWindows)
        {
            if (bindable.Value.HasValue)
                return WindowMsForOd(bindable.Value.Value, range);

            if (standardWindows != null && standardWindows.WindowFor(HitResult.Miss) > 0)
                return standardWindows.WindowFor(result);

            return WindowMsForOd(IBeatmapDifficultyInfo.DEFAULT_DIFFICULTY, range);
        }
    }
}
