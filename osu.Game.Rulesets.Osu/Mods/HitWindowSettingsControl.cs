// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.UserInterface;
using osu.Framework.Input.Events;
using osu.Framework.Localisation;
using osu.Game.Beatmaps;
using osu.Game.Graphics.UserInterface;
using osu.Game.Overlays.Settings;
using osu.Game.Rulesets.Mods;
using osu.Game.Rulesets.Osu.Scoring;

namespace osu.Game.Rulesets.Osu.Mods
{
    /// <summary>
    /// Settings control for a single OD-based hit window: a checkbox to enable/disable the window
    /// next to an OD slider which follows the current beatmap's OD until overridden.
    /// </summary>
    public partial class HitWindowSettingsControl : SettingsItem<float?>
    {
        [Resolved]
        private IBindable<WorkingBeatmap> beatmap { get; set; } = null!;

        /// <summary>
        /// Used to track the display value on the setting slider.
        /// </summary>
        private readonly BindableNumber<float> sliderDisplayCurrent = new BindableNumber<float>();

        private CompositeControl control = null!;

        private DifficultyBindable difficultyBindable = null!;
        private WindowKind? windowKind;

        /// <summary>
        /// Guards against beatmap values displayed on slider bars being transferred to user override.
        /// </summary>
        private bool isInternalChange;

        protected override Drawable CreateControl() => control = new CompositeControl(sliderDisplayCurrent);

        public override Bindable<float?> Current
        {
            get => base.Current;
            set
            {
                // Identify the setting by reference without storing the mod's bindable in a field:
                // Drawable.Dispose() unbinds every IUnbindable field, which would otherwise clear the mod's settings.
                if (SettingSourceObject is OsuModCustomHitWindows mod)
                {
                    if (ReferenceEquals(value, mod.GreatWindow))
                        windowKind = WindowKind.Great;
                    else if (ReferenceEquals(value, mod.OkWindow))
                        windowKind = WindowKind.Ok;
                    else if (ReferenceEquals(value, mod.MehWindow))
                        windowKind = WindowKind.Meh;
                }

                difficultyBindable = (DifficultyBindable)value.GetBoundCopy();

                // Do not bind sliderDisplayCurrent to difficultyBindable.CurrentNumber: disabling the slider
                // would then propagate through the shared bindable and disable the mod's own settings.
                sliderDisplayCurrent.MinValue = difficultyBindable.CurrentNumber.MinValue;
                sliderDisplayCurrent.MaxValue = difficultyBindable.CurrentNumber.MaxValue;
                sliderDisplayCurrent.Precision = difficultyBindable.CurrentNumber.Precision;

                base.Current = difficultyBindable;
            }
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();

            DifficultyRange range = OsuHitWindows.GREAT_WINDOW_RANGE;
            BindableBool? enabled = null;

            if (SettingSourceObject is OsuModCustomHitWindows mod)
            {
                // Never allow a state where all windows are disabled.
                if (!mod.GreatWindowEnabled.Value && !mod.OkWindowEnabled.Value && !mod.MehWindowEnabled.Value)
                    mod.GreatWindowEnabled.Value = true;

                switch (windowKind)
                {
                    case WindowKind.Great:
                        range = OsuHitWindows.GREAT_WINDOW_RANGE;
                        enabled = mod.GreatWindowEnabled;
                        control.Checkbox.CanDisable = () => mod.OkWindowEnabled.Value || mod.MehWindowEnabled.Value;
                        break;

                    case WindowKind.Ok:
                        range = OsuHitWindows.OK_WINDOW_RANGE;
                        enabled = mod.OkWindowEnabled;
                        control.Checkbox.CanDisable = () => mod.GreatWindowEnabled.Value || mod.MehWindowEnabled.Value;
                        break;

                    case WindowKind.Meh:
                        range = OsuHitWindows.MEH_WINDOW_RANGE;
                        enabled = mod.MehWindowEnabled;
                        control.Checkbox.CanDisable = () => mod.GreatWindowEnabled.Value || mod.OkWindowEnabled.Value;
                        break;
                }
            }

            control.Slider.SetWindowRange(range);

            Current.BindValueChanged(_ => updateCurrentFromSlider());
            sliderDisplayCurrent.BindValueChanged(number =>
            {
                // this handles the transfer of the slider value to the main bindable.
                // as such, should be skipped if the slider is being updated via updateCurrentFromSlider().
                if (!isInternalChange)
                    Current.Value = number.NewValue;
            });

            beatmap.BindValueChanged(_ => updateCurrentFromSlider(), true);

            if (enabled != null)
            {
                control.Checkbox.Current = enabled;
                enabled.BindValueChanged(e =>
                {
                    sliderDisplayCurrent.Disabled = !e.NewValue;
                    if (e.NewValue)
                        updateCurrentFromSlider();
                }, true);
            }
        }

        private void updateCurrentFromSlider()
        {
            if (Current.Value != null)
            {
                // a user override has been added or updated.
                setSliderDisplayValue(Current.Value.Value);
                return;
            }

            var difficulty = beatmap.Value.BeatmapInfo.Difficulty;

            // generally should always be implemented, else the slider will have a zero default.
            if (difficultyBindable.ReadCurrentFromDifficulty == null)
                return;

            setSliderDisplayValue(difficultyBindable.ReadCurrentFromDifficulty(difficulty));
        }

        private void setSliderDisplayValue(float value)
        {
            bool wasInternalChange = isInternalChange;
            isInternalChange = true;

            // A disabled bindable refuses value changes, but disabled windows should still display
            // the current beatmap's value (greyed out), so temporarily enable it while updating.
            bool wasDisabled = sliderDisplayCurrent.Disabled;

            if (wasDisabled)
                sliderDisplayCurrent.Disabled = false;

            sliderDisplayCurrent.Value = value;

            if (wasDisabled)
                sliderDisplayCurrent.Disabled = true;

            isInternalChange = wasInternalChange;
        }

        private partial class CompositeControl : CompositeDrawable, IHasCurrentValue<float?>
        {
            // This is required as SettingsItem relies heavily on this bindable for internal use.
            // The actual update flow is done via the bindable provided in the constructor.
            private readonly DifficultyBindableWithCurrent current = new DifficultyBindableWithCurrent();

            public Bindable<float?> Current
            {
                get => current.Current;
                set => current.Current = value;
            }

            public readonly WindowEnabledCheckbox Checkbox;
            public readonly HitWindowSlider Slider;

            public CompositeControl(BindableNumber<float> currentNumber)
            {
                AutoSizeAxes = Axes.Y;
                RelativeSizeAxes = Axes.X;

                InternalChild = new GridContainer
                {
                    RelativeSizeAxes = Axes.X,
                    AutoSizeAxes = Axes.Y,
                    ColumnDimensions = new[]
                    {
                        new Dimension(GridSizeMode.Absolute, size: 30),
                        new Dimension(GridSizeMode.Absolute, size: 8),
                        new Dimension(),
                    },
                    RowDimensions = new[]
                    {
                        new Dimension(GridSizeMode.AutoSize),
                    },
                    Content = new[]
                    {
                        new Drawable?[]
                        {
                            Checkbox = new WindowEnabledCheckbox(nubOnRight: false, nubSize: 30f)
                            {
                                RelativeSizeAxes = Axes.None,
                                Width = 30,
                            },
                            null,
                            Slider = new HitWindowSlider
                            {
                                RelativeSizeAxes = Axes.X,
                                Current = currentNumber,
                                KeyboardStep = 0.1f,
                                ResetToDefault = () =>
                                {
                                    if (!Current.Disabled)
                                        Current.SetDefault();
                                },
                            },
                        },
                    },
                };
            }
        }

        /// <summary>
        /// Checkbox which refuses to be unchecked when doing so would leave the mod with no active hit windows.
        /// </summary>
        private partial class WindowEnabledCheckbox : OsuCheckbox
        {
            public Func<bool> CanDisable { get; set; } = () => true;

            public WindowEnabledCheckbox(bool nubOnRight = true, float nubSize = Nub.DEFAULT_EXPANDED_SIZE)
                : base(nubOnRight, nubSize)
            {
            }

            protected override bool OnClick(ClickEvent e)
            {
                if (Current.Value && !CanDisable())
                    return true;

                return base.OnClick(e);
            }
        }

        public partial class HitWindowSlider : RoundedSliderBar<float>
        {
            private DifficultyRange windowRange = OsuHitWindows.GREAT_WINDOW_RANGE;

            public void SetWindowRange(DifficultyRange range)
            {
                windowRange = range;
                TooltipText = GetTooltipText(Current.Value);
            }

            protected override LocalisableString GetTooltipText(float value)
                => $"{base.GetTooltipText(value)} (±{OsuModCustomHitWindows.WindowMsForOd(value, windowRange):0.#} ms)";
        }

        private class DifficultyBindableWithCurrent : DifficultyBindable, IHasCurrentValue<float?>
        {
            private Bindable<float?>? currentBound;

            public Bindable<float?> Current
            {
                get => this;
                set
                {
                    ArgumentNullException.ThrowIfNull(value);

                    if (currentBound != null)
                        UnbindFrom(currentBound);
                    BindTo(currentBound = value);
                }
            }

            public DifficultyBindableWithCurrent(float? defaultValue = null)
                : base(defaultValue)
            {
            }

            protected override Bindable<float?> CreateInstance() => new DifficultyBindableWithCurrent();
        }

        private enum WindowKind
        {
            Great,
            Ok,
            Meh,
        }
    }
}
