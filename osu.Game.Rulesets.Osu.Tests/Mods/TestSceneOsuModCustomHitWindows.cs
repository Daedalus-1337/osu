// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Collections.Generic;
using NUnit.Framework;
using osu.Game.Beatmaps;
using osu.Game.Replays;
using osu.Game.Rulesets.Osu.Mods;
using osu.Game.Rulesets.Osu.Objects;
using osu.Game.Rulesets.Osu.Replays;
using osu.Game.Rulesets.Replays;
using osu.Game.Rulesets.Scoring;
using osu.Game.Tests.Visual;
using osuTK;

namespace osu.Game.Rulesets.Osu.Tests.Mods
{
    public partial class TestSceneOsuModCustomHitWindows : OsuModTestScene
    {
        private const double hit_time = 1000;
        private static readonly Vector2 hit_position = new Vector2(256, 192);

        [Test]
        public void TestOnly300WithOneWindow()
        {
            CreateModTest(new ModTestData
            {
                Autoplay = false,
                Mod = new OsuModCustomHitWindows { GreatWindow = { Value = 10 } },
                CreateBeatmap = createBeatmap,
                ReplayFrames = createReplayFrames(-45),
                PassCondition = () => Player.Results.Count > 0 && Player.Results[0].Type == HitResult.Miss
            });
        }

        [Test]
        public void Test100WithTwoWindows()
        {
            CreateModTest(new ModTestData
            {
                Autoplay = false,
                Mod = new OsuModCustomHitWindows
                {
                    GreatWindow = { Value = 10 },
                    OkWindowEnabled = { Value = true },
                    OkWindow = { Value = 5 },
                },
                CreateBeatmap = createBeatmap,
                ReplayFrames = createReplayFrames(-45),
                PassCondition = () => Player.Results.Count > 0 && Player.Results[0].Type == HitResult.Ok
            });
        }

        [Test]
        public void Test50WithThreeWindows()
        {
            CreateModTest(new ModTestData
            {
                Autoplay = false,
                Mod = new OsuModCustomHitWindows
                {
                    GreatWindow = { Value = 10 },
                    OkWindowEnabled = { Value = true },
                    OkWindow = { Value = 10 },
                    MehWindowEnabled = { Value = true },
                    MehWindow = { Value = 0 },
                },
                CreateBeatmap = createBeatmap,
                ReplayFrames = createReplayFrames(-75),
                PassCondition = () => Player.Results.Count > 0 && Player.Results[0].Type == HitResult.Meh
            });
        }

        [Test]
        public void Test300AtOd0Window()
        {
            CreateModTest(new ModTestData
            {
                Autoplay = false,
                Mod = new OsuModCustomHitWindows { GreatWindow = { Value = 0 } },
                CreateBeatmap = createBeatmap,
                ReplayFrames = createReplayFrames(-75),
                PassCondition = () => Player.Results.Count > 0 && Player.Results[0].Type == HitResult.Great
            });
        }

        [Test]
        public void Test300DisabledFallsBackTo100()
        {
            CreateModTest(new ModTestData
            {
                Autoplay = false,
                Mod = new OsuModCustomHitWindows
                {
                    OkWindowEnabled = { Value = true },
                    OkWindow = { Value = 0 },
                    GreatWindowEnabled = { Value = false },
                },
                CreateBeatmap = createBeatmap,
                ReplayFrames = createReplayFrames(-40),
                PassCondition = () => Player.Results.Count > 0 && Player.Results[0].Type == HitResult.Ok
            });
        }

        private static IBeatmap createBeatmap() => new Beatmap
        {
            HitObjects = { new HitCircle { StartTime = hit_time, Position = hit_position } }
        };

        private static List<ReplayFrame> createReplayFrames(double pressOffset) => new List<ReplayFrame>
        {
            new OsuReplayFrame(hit_time - 1500, new Vector2(256, 500)),
            new OsuReplayFrame(hit_time + pressOffset - 100, hit_position),
            new OsuReplayFrame(hit_time + pressOffset, hit_position, OsuAction.LeftButton),
            new OsuReplayFrame(hit_time + pressOffset + 25, hit_position),
            new OsuReplayFrame(hit_time + 500, hit_position),
        };
    }
}
