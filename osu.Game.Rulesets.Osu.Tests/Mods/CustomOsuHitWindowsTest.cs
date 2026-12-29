// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Linq;
using NUnit.Framework;
using osu.Game.Beatmaps;
using osu.Game.Beatmaps.ControlPoints;
using osu.Game.Configuration;
using osu.Game.Rulesets.Mods;
using osu.Game.Rulesets.Objects;
using osu.Game.Rulesets.Objects.Types;
using osu.Game.Rulesets.Osu.Mods;
using osu.Game.Rulesets.Osu.Objects;
using osu.Game.Rulesets.Osu.Scoring;
using osu.Game.Rulesets.Scoring;
using osu.Game.Scoring;
using osuTK;

namespace osu.Game.Rulesets.Osu.Tests.Mods
{
    [TestFixture]
    public class CustomOsuHitWindowsTest
    {
        [TestCase(true, false, false)]
        [TestCase(false, true, false)]
        [TestCase(false, false, true)]
        [TestCase(true, true, false)]
        [TestCase(true, false, true)]
        [TestCase(false, true, true)]
        [TestCase(true, true, true)]
        public void TestEnabledWindowsDetermineAllowedResults(bool great, bool ok, bool meh)
        {
            var windows = new CustomOsuHitWindows(great, ok, meh, 20, 40, 80, 200);

            Assert.That(windows.IsHitResultAllowed(HitResult.Miss), Is.True);
            Assert.That(windows.IsHitResultAllowed(HitResult.Great), Is.EqualTo(great));
            Assert.That(windows.IsHitResultAllowed(HitResult.Ok), Is.EqualTo(ok));
            Assert.That(windows.IsHitResultAllowed(HitResult.Meh), Is.EqualTo(meh));
            Assert.That(windows.IsHitResultAllowed(HitResult.Good), Is.False);
            Assert.That(windows.IsHitResultAllowed(HitResult.Perfect), Is.False);
        }

        [TestCase(true, false, false)]
        [TestCase(false, true, false)]
        [TestCase(false, false, true)]
        [TestCase(true, true, false)]
        [TestCase(true, false, true)]
        [TestCase(false, true, true)]
        [TestCase(true, true, true)]
        public void TestResultSweepAcrossFullRange(bool great, bool ok, bool meh)
        {
            const double greatWindow = 20;
            const double okWindow = 40;
            const double mehWindow = 80;
            const double missWindow = 200;

            var windows = new CustomOsuHitWindows(great, ok, meh, greatWindow, okWindow, mehWindow, missWindow);

            for (int offset = -250; offset <= 250; offset++)
            {
                int abs = Math.Abs(offset);
                HitResult expected;

                if (great && abs <= greatWindow) expected = HitResult.Great;
                else if (ok && abs <= okWindow) expected = HitResult.Ok;
                else if (meh && abs <= mehWindow) expected = HitResult.Meh;
                else if (abs <= missWindow) expected = HitResult.Miss;
                else expected = HitResult.None;

                Assert.That(windows.ResultFor(offset), Is.EqualTo(expected), $"offset {offset}, windows {great}/{ok}/{meh}");
            }
        }

        [Test]
        public void TestOdConversionMatchesStandardWindows()
        {
            var standard = new OsuHitWindows();

            for (double od = 0; od <= 11; od += 0.1)
            {
                standard.SetDifficulty(od);

                Assert.That(OsuModCustomHitWindows.WindowMsForOd(od, OsuHitWindows.GREAT_WINDOW_RANGE), Is.EqualTo(standard.WindowFor(HitResult.Great)), $"OD {od} great");
                Assert.That(OsuModCustomHitWindows.WindowMsForOd(od, OsuHitWindows.OK_WINDOW_RANGE), Is.EqualTo(standard.WindowFor(HitResult.Ok)), $"OD {od} ok");
                Assert.That(OsuModCustomHitWindows.WindowMsForOd(od, OsuHitWindows.MEH_WINDOW_RANGE), Is.EqualTo(standard.WindowFor(HitResult.Meh)), $"OD {od} meh");
            }
        }

        [Test]
        public void TestOdEndpoints()
        {
            Assert.That(OsuModCustomHitWindows.WindowMsForOd(0, OsuHitWindows.GREAT_WINDOW_RANGE), Is.EqualTo(79.5));
            Assert.That(OsuModCustomHitWindows.WindowMsForOd(11, OsuHitWindows.GREAT_WINDOW_RANGE), Is.EqualTo(13.5));
            Assert.That(OsuModCustomHitWindows.WindowMsForOd(0, OsuHitWindows.OK_WINDOW_RANGE), Is.EqualTo(139.5));
            Assert.That(OsuModCustomHitWindows.WindowMsForOd(11, OsuHitWindows.OK_WINDOW_RANGE), Is.EqualTo(51.5));
            Assert.That(OsuModCustomHitWindows.WindowMsForOd(0, OsuHitWindows.MEH_WINDOW_RANGE), Is.EqualTo(199.5));
            Assert.That(OsuModCustomHitWindows.WindowMsForOd(11, OsuHitWindows.MEH_WINDOW_RANGE), Is.EqualTo(89.5));
        }

        [Test]
        public void TestCustomValuesSweep()
        {
            var windows = new CustomOsuHitWindows(true, true, true, 7, 23, 61, 137);

            for (int offset = -200; offset <= 200; offset++)
            {
                int abs = Math.Abs(offset);
                HitResult expected = abs <= 7 ? HitResult.Great
                    : abs <= 23 ? HitResult.Ok
                    : abs <= 61 ? HitResult.Meh
                    : abs <= 137 ? HitResult.Miss
                    : HitResult.None;

                Assert.That(windows.ResultFor(offset), Is.EqualTo(expected), $"offset {offset}");
            }
        }

        [Test]
        public void TestCanBeHitUsesWidestActiveWindow()
        {
            var oneWindow = new CustomOsuHitWindows(true, false, false, 50, 100, 150, 400);
            Assert.That(oneWindow.CanBeHit(50), Is.True);
            Assert.That(oneWindow.CanBeHit(50.5), Is.False);

            var twoWindows = new CustomOsuHitWindows(true, true, false, 50, 100, 150, 400);
            Assert.That(twoWindows.CanBeHit(100), Is.True);
            Assert.That(twoWindows.CanBeHit(100.5), Is.False);

            var threeWindows = new CustomOsuHitWindows(true, true, true, 50, 100, 150, 400);
            Assert.That(threeWindows.CanBeHit(150), Is.True);
            Assert.That(threeWindows.CanBeHit(150.5), Is.False);

            var mehOnly = new CustomOsuHitWindows(false, false, true, 50, 100, 150, 400);
            Assert.That(mehOnly.CanBeHit(150), Is.True);
            Assert.That(mehOnly.CanBeHit(150.5), Is.False);
        }

        [Test]
        public void TestWindowsAreSanitised()
        {
            // Out-of-order active hit windows get raised to the previous active window, and miss is raised to cover the widest active window.
            var windows = new CustomOsuHitWindows(true, true, true, 80, 40, 20, 30);

            Assert.That(windows.WindowFor(HitResult.Great), Is.EqualTo(80));
            Assert.That(windows.WindowFor(HitResult.Ok), Is.EqualTo(80));
            Assert.That(windows.WindowFor(HitResult.Meh), Is.EqualTo(80));
            Assert.That(windows.WindowFor(HitResult.Miss), Is.EqualTo(80));
        }

        [Test]
        public void TestInactiveWindowsAreIgnoredWhenClamping()
        {
            var windows = new CustomOsuHitWindows(true, false, true, 80, 40, 20, 30);

            Assert.That(windows.WindowFor(HitResult.Great), Is.EqualTo(80));
            Assert.That(windows.WindowFor(HitResult.Meh), Is.EqualTo(80));
            Assert.That(windows.WindowFor(HitResult.Miss), Is.EqualTo(80));
        }

        [Test]
        public void TestDefaultsUseMapStandardWindowsButOnlyAllow300OrMiss()
        {
            var standard = new OsuHitWindows();
            standard.SetDifficulty(7);

            var mod = new OsuModCustomHitWindows();
            HitWindows windows = mod.CreateHitWindows(standard);

            Assert.That(mod.GreatWindow.Value, Is.Null);
            Assert.That(mod.OkWindow.Value, Is.Null);
            Assert.That(mod.MehWindow.Value, Is.Null);
            Assert.That(mod.GreatWindowEnabled.Value, Is.True);
            Assert.That(mod.OkWindowEnabled.Value, Is.False);
            Assert.That(mod.MehWindowEnabled.Value, Is.False);

            Assert.That(windows.IsHitResultAllowed(HitResult.Great), Is.True);
            Assert.That(windows.IsHitResultAllowed(HitResult.Ok), Is.False);
            Assert.That(windows.IsHitResultAllowed(HitResult.Meh), Is.False);
            Assert.That(windows.WindowFor(HitResult.Great), Is.EqualTo(standard.WindowFor(HitResult.Great)));
            Assert.That(windows.WindowFor(HitResult.Miss), Is.EqualTo(400));

            for (int offset = -500; offset <= 500; offset++)
            {
                int abs = Math.Abs(offset);
                double greatWindow = standard.WindowFor(HitResult.Great);
                HitResult expected = abs <= greatWindow ? HitResult.Great
                    : abs <= 400 ? HitResult.Miss
                    : HitResult.None;

                Assert.That(windows.ResultFor(offset), Is.EqualTo(expected), $"offset {offset}");
            }
        }

        [Test]
        public void TestOdOverridesApplyToEachWindow()
        {
            var mod = new OsuModCustomHitWindows
            {
                GreatWindow = { Value = 0 },
                OkWindow = { Value = 5 },
                MehWindow = { Value = 10 },
                OkWindowEnabled = { Value = true },
                MehWindowEnabled = { Value = true },
                MissWindow = { Value = 500 },
            };

            HitWindows windows = mod.CreateHitWindows();

            Assert.That(windows.WindowFor(HitResult.Great), Is.EqualTo(OsuModCustomHitWindows.WindowMsForOd(0, OsuHitWindows.GREAT_WINDOW_RANGE)));
            Assert.That(windows.WindowFor(HitResult.Ok), Is.EqualTo(OsuModCustomHitWindows.WindowMsForOd(5, OsuHitWindows.OK_WINDOW_RANGE)));
            Assert.That(windows.WindowFor(HitResult.Meh), Is.EqualTo(OsuModCustomHitWindows.WindowMsForOd(10, OsuHitWindows.MEH_WINDOW_RANGE)));
            Assert.That(windows.WindowFor(HitResult.Miss), Is.EqualTo(500));
            Assert.That(windows.IsHitResultAllowed(HitResult.Ok), Is.True);
            Assert.That(windows.IsHitResultAllowed(HitResult.Meh), Is.True);
        }

        [Test]
        public void TestAllWindowsDisabledFallsBackToGreat()
        {
            var mod = new OsuModCustomHitWindows
            {
                GreatWindowEnabled = { Value = false },
                OkWindowEnabled = { Value = false },
                MehWindowEnabled = { Value = false },
            };

            HitWindows windows = mod.CreateHitWindows();

            Assert.That(windows.IsHitResultAllowed(HitResult.Great), Is.True);
            Assert.That(windows.IsHitResultAllowed(HitResult.Ok), Is.False);
            Assert.That(windows.IsHitResultAllowed(HitResult.Meh), Is.False);
        }

        [Test]
        public void TestGreatDisabledFallsBackToOk()
        {
            var mod = new OsuModCustomHitWindows
            {
                OkWindowEnabled = { Value = true },
                OkWindow = { Value = 0 },
                GreatWindowEnabled = { Value = false },
            };

            Assert.That(mod.GreatWindowEnabled.Value, Is.False);
            Assert.That(mod.OkWindowEnabled.Value, Is.True);

            var standard = new OsuHitWindows();
            standard.SetDifficulty(5);

            HitWindows windows = mod.CreateHitWindows(standard);

            Assert.That(windows.IsHitResultAllowed(HitResult.Great), Is.False);
            Assert.That(windows.IsHitResultAllowed(HitResult.Ok), Is.True);
            Assert.That(windows.ResultFor(40), Is.EqualTo(HitResult.Ok));
            Assert.That(windows.CanBeHit(40), Is.True);
        }

        [Test]
        public void TestModAppliesToCirclesAndNestedSliderHead()
        {
            var difficulty = new BeatmapDifficulty();

            var circle = new HitCircle { StartTime = 1000, Position = new Vector2(100, 100) };
            circle.ApplyDefaults(new ControlPointInfo(), difficulty);

            var slider = new Slider
            {
                StartTime = 2000,
                Position = new Vector2(100, 100),
                Path = new SliderPath(PathType.LINEAR, new[] { Vector2.Zero, new Vector2(100, 0) })
            };
            slider.ApplyDefaults(new ControlPointInfo(), difficulty);

            var spinner = new Spinner { StartTime = 3000, Duration = 1000, Position = new Vector2(100, 100) };
            spinner.ApplyDefaults(new ControlPointInfo(), difficulty);

            var mod = new OsuModCustomHitWindows
            {
                GreatWindow = { Value = 0 },
                OkWindow = { Value = 0 },
                MehWindow = { Value = 0 },
                OkWindowEnabled = { Value = true },
                MehWindowEnabled = { Value = true },
                MissWindow = { Value = 222 },
            };

            mod.ApplyToHitObject(circle);
            mod.ApplyToHitObject(slider);
            mod.ApplyToHitObject(spinner);

            double great = OsuModCustomHitWindows.WindowMsForOd(0, OsuHitWindows.GREAT_WINDOW_RANGE);
            double ok = OsuModCustomHitWindows.WindowMsForOd(0, OsuHitWindows.OK_WINDOW_RANGE);
            double meh = OsuModCustomHitWindows.WindowMsForOd(0, OsuHitWindows.MEH_WINDOW_RANGE);

            Assert.That(circle.HitWindows, Is.InstanceOf<CustomOsuHitWindows>());
            Assert.That(circle.HitWindows.WindowFor(HitResult.Great), Is.EqualTo(great));
            Assert.That(circle.HitWindows.WindowFor(HitResult.Ok), Is.EqualTo(ok));
            Assert.That(circle.HitWindows.WindowFor(HitResult.Meh), Is.EqualTo(meh));
            Assert.That(circle.HitWindows.WindowFor(HitResult.Miss), Is.EqualTo(222));
            Assert.That(circle.HitWindows.IsHitResultAllowed(HitResult.Ok), Is.True);

            Assert.That(slider.HitWindows, Is.SameAs(HitWindows.Empty));
            Assert.That(slider.HeadCircle.HitWindows, Is.InstanceOf<CustomOsuHitWindows>());
            Assert.That(slider.HeadCircle.HitWindows.WindowFor(HitResult.Great), Is.EqualTo(great));
            Assert.That(slider.HeadCircle.HitWindows.WindowFor(HitResult.Miss), Is.EqualTo(222));

            foreach (var nested in slider.NestedHitObjects)
            {
                if (nested is SliderHeadCircle)
                    continue;

                Assert.That(nested.HitWindows, Is.SameAs(HitWindows.Empty), $"nested {nested.GetType().Name} should stay empty");
            }

            Assert.That(spinner.HitWindows, Is.SameAs(HitWindows.Empty));
        }

        [Test]
        public void TestModIsListedInRulesetWithSettings()
        {
            var mods = new OsuRuleset().GetModsFor(ModType.Conversion).ToList();
            var mod = mods.OfType<OsuModCustomHitWindows>().SingleOrDefault();

            Assert.That(mod, Is.Not.Null);

            var properties = mod!.GetOrderedSettingsSourceProperties().ToArray();

            Assert.That(properties.Select(p => p.Item2.Name), Is.EqualTo(new[]
            {
                nameof(OsuModCustomHitWindows.GreatWindow),
                nameof(OsuModCustomHitWindows.GreatWindowEnabled),
                nameof(OsuModCustomHitWindows.OkWindow),
                nameof(OsuModCustomHitWindows.OkWindowEnabled),
                nameof(OsuModCustomHitWindows.MehWindow),
                nameof(OsuModCustomHitWindows.MehWindowEnabled),
                nameof(OsuModCustomHitWindows.MissWindow),
            }));

            Assert.That(properties.Where(p => p.Item1.HiddenFromUI).Select(p => p.Item2.Name), Is.EqualTo(new[]
            {
                nameof(OsuModCustomHitWindows.GreatWindowEnabled),
                nameof(OsuModCustomHitWindows.OkWindowEnabled),
                nameof(OsuModCustomHitWindows.MehWindowEnabled),
            }));

            Assert.That(mod!.IncompatibleMods, Does.Contain(typeof(OsuModClassic)));
            Assert.That(mod.IncompatibleMods, Does.Contain(typeof(OsuModTargetPractice)));
        }

        [Test]
        public void TestMultipleControlsForSameSettingStayBound()
        {
            var mod = new OsuModCustomHitWindows();

            var controls = new System.Collections.Generic.List<HitWindowSettingsControl>();
            for (int i = 0; i < 10; i++)
                controls.Add(mod.CreateSettingsControls().OfType<HitWindowSettingsControl>().First(c => c.LabelText == "300 window"));

            mod.GreatWindow.Value = 4;
            foreach (var c in controls)
                Assert.That(c.Current.Value, Is.EqualTo(4), "control should see source change");

            mod.CopyFrom(mod);

            mod.GreatWindow.Value = 5;
            foreach (var c in controls)
                Assert.That(c.Current.Value, Is.EqualTo(5), "control should see source change after self copy");

            controls[0].Current.Value = 9;
            Assert.That(mod.GreatWindow.Value, Is.EqualTo(9), "source should see control change");
            foreach (var c in controls)
                Assert.That(c.Current.Value, Is.EqualTo(9), "other controls should see change");
        }

        [Test]
        public void TestCopyFromSourceAfterControlCreationKeepsSourceBinding()
        {
            var source = new OsuModCustomHitWindows { GreatWindow = { Value = 8.5f } };
            var controls = new System.Collections.Generic.List<HitWindowSettingsControl>();
            for (int i = 0; i < 10; i++)
                controls.Add(source.CreateSettingsControls().OfType<HitWindowSettingsControl>().First(c => c.LabelText == "300 window"));
            var target = new OsuModCustomHitWindows();

            target.CopyFrom(source);

            Assert.That(target.GreatWindow.Value, Is.EqualTo(8.5f));
            Assert.That(source.GreatWindow.Value, Is.EqualTo(8.5f));

            source.GreatWindow.Value = 7;
            foreach (var c in controls)
                Assert.That(c.Current.Value, Is.EqualTo(7), "control should still follow source");

            controls[0].Current.Value = 9;
            Assert.That(source.GreatWindow.Value, Is.EqualTo(9), "source should still be bound to control");
        }

        [Test]
        public void TestCopyFromAnotherModAfterControlCreationKeepsBinding()
        {
            var source = new OsuModCustomHitWindows { GreatWindow = { Value = 8.5f } };
            var target = new OsuModCustomHitWindows();
            var control = target.CreateSettingsControls().OfType<HitWindowSettingsControl>().First(c => c.LabelText == "300 window");

            target.CopyFrom(source);

            Assert.That(target.GreatWindow.Value, Is.EqualTo(8.5f));
            Assert.That(control.Current.Value, Is.EqualTo(8.5f));

            control.Current.Value = 9;
            Assert.That(target.GreatWindow.Value, Is.EqualTo(9));
        }

        [Test]
        public void TestDisposingAnotherControlDoesNotUnbindModSettings()
        {
            var mod = new OsuModCustomHitWindows { GreatWindow = { Value = 8.5f } };
            var control = mod.CreateSettingsControls().OfType<HitWindowSettingsControl>().First(c => c.LabelText == "300 window");
            var other = mod.CreateSettingsControls().OfType<HitWindowSettingsControl>().First(c => c.LabelText == "300 window");

            other.Dispose();

            Assert.That(mod.GreatWindow.Value, Is.EqualTo(8.5f));
            Assert.That(control.Current.Value, Is.EqualTo(8.5f));

            control.Current.Value = 9;
            Assert.That(mod.GreatWindow.Value, Is.EqualTo(9));
        }

        [Test]
        public void TestTrackerDisposalAndGcDoNotUnbindModSettings()
        {
            var mod = new OsuModCustomHitWindows();
            var control = mod.CreateSettingsControls().OfType<HitWindowSettingsControl>().First(c => c.LabelText == "300 window");

            for (int i = 0; i < 20; i++)
            {
                var tracker = new ModSettingChangeTracker(new Mod[] { mod });
                tracker.Dispose();
            }

            System.GC.Collect();
            System.GC.WaitForPendingFinalizers();
            System.GC.Collect();

            mod.GreatWindow.Value = 4;
            Assert.That(control.Current.Value, Is.EqualTo(4));

            control.Current.Value = 9;
            Assert.That(mod.GreatWindow.Value, Is.EqualTo(9));
        }

        [Test]
        public void TestSelfCopyAfterControlCreationDoesNotBreakBinding()
        {
            var mod = new OsuModCustomHitWindows();
            var control = mod.CreateSettingsControls().OfType<HitWindowSettingsControl>().First(c => c.LabelText == "300 window");

            mod.CopyFrom(mod);

            control.Current.Value = 9;
            Assert.That(mod.GreatWindow.Value, Is.EqualTo(9));

            mod.CopyFrom(mod);
            Assert.That(mod.GreatWindow.Value, Is.EqualTo(9));
            control.Current.Value = 5;
            Assert.That(mod.GreatWindow.Value, Is.EqualTo(5));
        }

        [Test]
        public void TestSelfCopyAndDeepCloneThenControlEdit()
        {
            var local = (OsuModCustomHitWindows)new OsuModCustomHitWindows().DeepClone();

            // mimics ModSelectOverlay.updateFromExternalSelection() copying the selected mod onto itself.
            local.CopyFrom(local);

            var tracker = new ModSettingChangeTracker(new osu.Game.Rulesets.Mods.Mod[] { local });

            var control = local.CreateSettingsControls().OfType<HitWindowSettingsControl>().First(c => c.LabelText == "300 window");
            control.Current.Value = 9;

            Assert.That(local.GreatWindow.Value, Is.EqualTo(9));
            Assert.That(new osu.Game.Online.API.APIMod(local).Settings.ContainsKey("great_window"), Is.True);

            tracker.Dispose();
        }

        [Test]
        public void TestPresetSerializationRoundTripsAllSettings()
        {
            var mod = new OsuModCustomHitWindows
            {
                GreatWindow = { Value = 8.5f },
                OkWindowEnabled = { Value = true },
                OkWindow = { Value = 9.5f },
                MissWindow = { Value = 321 },
            };

            mod.CopyFrom(mod);
            Assert.That(mod.GreatWindow.Value, Is.EqualTo(8.5f), "self copy should preserve");
            Assert.That(mod.OkWindow.Value, Is.EqualTo(9.5f), "self copy should preserve");
            Assert.That(mod.MissWindow.Value, Is.EqualTo(321), "self copy should preserve");

            var api = new osu.Game.Online.API.APIMod(mod);

            Assert.That(api.Settings, Does.ContainKey("great_window"));
            Assert.That(api.Settings, Does.ContainKey("ok_window_enabled"));
            Assert.That(api.Settings, Does.ContainKey("ok_window"));
            Assert.That(api.Settings["great_window"], Is.EqualTo(8.5f));

            var json = Newtonsoft.Json.JsonConvert.SerializeObject(api);
            TestContext.Progress.WriteLine(json);
            var api2 = Newtonsoft.Json.JsonConvert.DeserializeObject<osu.Game.Online.API.APIMod>(json)!;
            var restored = (OsuModCustomHitWindows)api2.ToMod(new OsuRuleset());

            Assert.That(restored.GreatWindow.Value, Is.EqualTo(8.5f));
            Assert.That(restored.OkWindowEnabled.Value, Is.True);
            Assert.That(restored.OkWindow.Value, Is.EqualTo(9.5f));
            Assert.That(restored.MissWindow.Value, Is.EqualTo(321));

            var clone = (OsuModCustomHitWindows)mod.DeepClone();
            Assert.That(clone.GreatWindow.Value, Is.EqualTo(8.5f));
            Assert.That(clone.OkWindowEnabled.Value, Is.True);
            Assert.That(clone.OkWindow.Value, Is.EqualTo(9.5f));
        }

        [Test]
        public void TestHiddenEnabledSettingsAreStillSerialized()
        {
            var mod = new OsuModCustomHitWindows
            {
                GreatWindow = { Value = 8.5f },
                OkWindowEnabled = { Value = true },
                OkWindow = { Value = 9.5f },
            };

            var settings = ((IConfiguredMod)mod).Settings;

            Assert.That(settings["great_window"], Is.EqualTo(8.5f));
            Assert.That(settings["great_window_enabled"], Is.EqualTo(true));
            Assert.That(settings["ok_window_enabled"], Is.EqualTo(true));
            Assert.That(settings["ok_window"], Is.EqualTo(9.5f));
            Assert.That(settings["meh_window_enabled"], Is.EqualTo(false));
        }

        [Test]
        public void TestSettingsControlsCanBeCreated()
        {
            var mod = new OsuModCustomHitWindows();
            var controls = mod.CreateSettingsControls().ToList();

            // Three window controls (each with checkbox + slider) and the miss window.
            Assert.That(controls.Count, Is.EqualTo(4));
            Assert.That(controls.OfType<HitWindowSettingsControl>().Count(), Is.EqualTo(3));
        }
    }
}
