// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using osu.Framework.Allocation;
using osu.Framework.Graphics.Containers;
using osu.Game.Audio;
using osu.Game.Scoring;
using osu.Game.Skinning;

namespace osu.Game.Screens.RankingV2
{
    public partial class SkinnableApplauseSample : CompositeComponent
    {
        private PausableSkinnableSound applauseDSound = null!;
        private PausableSkinnableSound applauseCSound = null!;
        private PausableSkinnableSound applauseBSound = null!;
        private PausableSkinnableSound applauseASound = null!;
        private PausableSkinnableSound applauseSSound = null!;

        [BackgroundDependencyLoader]
        private void load()
        {
            AddRangeInternal(
            [
                applauseDSound = new PausableSkinnableSound(new SampleInfo(@"Results/applause-d")),
                applauseCSound = new PausableSkinnableSound(new SampleInfo(@"Results/applause-c")),
                applauseBSound = new PausableSkinnableSound(new SampleInfo(@"applause", @"Results/applause-b")),
                applauseASound = new PausableSkinnableSound(new SampleInfo(@"applause", @"Results/applause-a")),
                applauseSSound = new PausableSkinnableSound(new SampleInfo(@"applause", @"Results/applause-s")),
            ]);
        }

        public void Play(ScoreRank scoreRank)
        {
            PausableSkinnableSound? sample = scoreRank switch
            {
                ScoreRank.D => applauseDSound,
                ScoreRank.C => applauseCSound,
                ScoreRank.B => applauseBSound,
                ScoreRank.A => applauseASound,
                ScoreRank.S => applauseSSound,
                ScoreRank.SH => applauseSSound,
                ScoreRank.X => applauseSSound,
                ScoreRank.XH => applauseSSound,
                _ => null
            };
            sample?.Volume.Value = 0.8f;
            sample?.Play();
        }
    }
}
