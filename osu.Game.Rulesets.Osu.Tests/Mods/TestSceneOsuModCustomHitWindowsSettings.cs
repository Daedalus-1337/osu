// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Linq;
using NUnit.Framework;
using osu.Framework.Extensions.IEnumerableExtensions;
using osu.Framework.Graphics.Containers;
using osu.Framework.Testing;
using osu.Game.Beatmaps;
using osu.Game.Configuration;
using osu.Game.Graphics.UserInterface;
using osu.Game.Overlays;
using osu.Game.Rulesets.Osu.Mods;
using osuTK.Input;
using osu.Game.Tests.Visual;
using osuTK;

namespace osu.Game.Rulesets.Osu.Tests.Mods
{
    public partial class TestSceneOsuModCustomHitWindowsSettings : OsuManualInputManagerTestScene
    {
        private OsuModCustomHitWindows mod = null!;

        [SetUpSteps]
        public void SetUpSteps()
        {
            AddStep("create control", () =>
            {
                mod = new OsuModCustomHitWindows();

                Child = new FillFlowContainer
                {
                    Size = new Vector2(500, 500),
                    Direction = FillDirection.Vertical,
                    ChildrenEnumerable = mod.CreateSettingsControls(),
                };
            });
        }

        [Test]
        public void TestPrefillsFromBeatmapOdAndTooltipShowsMs()
        {
            setOd(7);
            checkSliderAtValue("300 window", 7);
            checkSliderAtValue("100 window", 7);
            checkSliderAtValue("50 window", 7);
            checkSliderTooltipContains("300 window", "37.5 ms");
            checkSliderTooltipContains("100 window", "83.5 ms");
            checkSliderTooltipContains("50 window", "129.5 ms");

            setOd(2);
            checkSliderAtValue("300 window", 2);
            checkSliderTooltipContains("300 window", "67.5 ms");

            AddAssert("bindables still follow nothing", () => mod.GreatWindow.Value == null && mod.OkWindow.Value == null && mod.MehWindow.Value == null);
        }

        [Test]
        public void TestSliderOverridesAndBeatmapChangesDoNotResetIt()
        {
            setOd(5);
            setSliderValue("300 window", 9);

            AddAssert("override stored", () => mod.GreatWindow.Value == 9);
            AddAssert("override not default", () => !mod.GreatWindow.IsDefault);
            AddAssert("api mod has great window", () => new osu.Game.Online.API.APIMod(mod).Settings.ContainsKey("great_window"));
            checkSliderAtValue("300 window", 9);
            checkSliderTooltipContains("300 window", "25.5 ms");

            // Extra controls created/disposed around the game (e.g. change trackers) must not unbind the mod's settings.
            AddStep("create and dispose change trackers", () =>
            {
                for (int i = 0; i < 5; i++)
                {
                    var tracker = new ModSettingChangeTracker(new osu.Game.Rulesets.Mods.Mod[] { mod });
                    tracker.Dispose();
                }

                System.GC.Collect();
                System.GC.WaitForPendingFinalizers();
                System.GC.Collect();
            });

            setOd(2);
            checkSliderAtValue("300 window", 9);
            checkSliderAtValue("100 window", 2);
            AddAssert("override still stored", () => mod.GreatWindow.Value == 9);
            AddAssert("api mod still has great window", () => new osu.Game.Online.API.APIMod(mod).Settings["great_window"], () => Is.EqualTo(9f));
        }

        [Test]
        public void TestDisabledWindowsDoNotDisableModBindables()
        {
            AddAssert("100 current number not disabled", () => !mod.OkWindow.CurrentNumber.Disabled);
            AddAssert("50 current number not disabled", () => !mod.MehWindow.CurrentNumber.Disabled);
            AddAssert("300 current number not disabled", () => !mod.GreatWindow.CurrentNumber.Disabled);

            AddStep("toggle 100 on then 300 off", () =>
            {
                clickCheckbox("100 window");
                clickCheckbox("300 window");
            });

            AddAssert("300 window disabled", () => !mod.GreatWindowEnabled.Value);
            AddAssert("300 current number still enabled", () => !mod.GreatWindow.CurrentNumber.Disabled);

            AddStep("reset settings to defaults", () => Assert.DoesNotThrow(() => mod.ResetSettingsToDefaults()));
            AddStep("copy settings from another mod", () => Assert.DoesNotThrow(() => mod.CopyFrom(new OsuModCustomHitWindows())));
        }

        [Test]
        public void TestResetButtonReturnsToPrefill()
        {
            setOd(5);
            setSliderValue("300 window", 9);
            AddAssert("override stored", () => mod.GreatWindow.Value == 9);

            AddStep("click reset button", () => getControl("300 window").ChildrenOfType<RevertToDefaultButton<float?>>().Single().TriggerClick());

            AddAssert("override cleared", () => mod.GreatWindow.Value == null);
            checkSliderAtValue("300 window", 5);
            checkSliderAtValue("100 window", 5);
        }

        [Test]
        public void TestCheckboxTogglesEnabledAndDisablesSlider()
        {
            AddAssert("defaults", () => mod.GreatWindowEnabled.Value && !mod.OkWindowEnabled.Value && !mod.MehWindowEnabled.Value);

            AddAssert("100 slider disabled initially", () => getSlider("100 window").Current.Disabled);
            AddAssert("300 slider enabled initially", () => !getSlider("300 window").Current.Disabled);

            // Regression: clicking the only enabled window's checkbox must not leave it disabled/greyed out.
            AddStep("click 300 checkbox while it is the only enabled window", () => clickCheckbox("300 window"));
            AddAssert("300 remains enabled", () => mod.GreatWindowEnabled.Value);
            AddAssert("300 slider remains enabled", () => !getSlider("300 window").Current.Disabled);

            AddStep("click 100 checkbox", () => clickCheckbox("100 window"));
            AddAssert("mod flag enabled", () => mod.OkWindowEnabled.Value);
            AddAssert("100 slider enabled", () => !getSlider("100 window").Current.Disabled);

            AddStep("click 300 checkbox", () => clickCheckbox("300 window"));
            AddAssert("mod flag disabled", () => !mod.GreatWindowEnabled.Value);
            AddAssert("300 slider disabled", () => getSlider("300 window").Current.Disabled);

            AddStep("click 100 checkbox while it is the only enabled window", () => clickCheckbox("100 window"));
            AddAssert("last enabled window kept", () => mod.OkWindowEnabled.Value);
        }

        private void setOd(float od)
        {
            AddStep($"set beatmap OD to {od}", () => Beatmap.Value = CreateWorkingBeatmap(new Beatmap
            {
                BeatmapInfo = new BeatmapInfo
                {
                    Difficulty = new BeatmapDifficulty { OverallDifficulty = od }
                }
            }));
        }

        private HitWindowSettingsControl.HitWindowSlider getSlider(string name)
            => this.ChildrenOfType<HitWindowSettingsControl>().First(c => c.LabelText == name)
                   .ChildrenOfType<HitWindowSettingsControl.HitWindowSlider>().First();

        private HitWindowSettingsControl getControl(string name)
            => this.ChildrenOfType<HitWindowSettingsControl>().First(c => c.LabelText == name);

        private OsuCheckbox getCheckbox(string name)
            => getControl(name).ChildrenOfType<OsuCheckbox>().First();

        private void clickCheckbox(string name)
        {
            var checkbox = getCheckbox(name);
            InputManager.MoveMouseTo(checkbox);
            InputManager.Click(MouseButton.Left);
        }

        private void setSliderValue(string name, float value)
            => AddStep($"set {name} slider to {value}", () => getSlider(name).Current.Value = value);

        private void checkSliderAtValue(string name, float expected)
            => AddAssert($"{name} slider at {expected}", () => getSlider(name).Current.Value == expected);

        private void checkSliderTooltipContains(string name, string expected)
            => AddAssert($"{name} tooltip contains {expected}", () => getSlider(name).TooltipText.ToString().Contains(expected));
    }
}
