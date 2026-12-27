// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Graphics.Containers;
using osu.Game.Audio;
using osu.Game.Scoring;
using osu.Game.Skinning;

namespace osu.Game.Screens.RankingV2
{
    public partial class SkinnableApplauseSample : AudioContainer<PoolableSkinnableSample>
    {
        private PoolableSkinnableSample applauseDSound = null!;
        private PoolableSkinnableSample applauseCSound = null!;
        private PoolableSkinnableSample applauseBSound = null!;
        private PoolableSkinnableSample applauseASound = null!;
        private PoolableSkinnableSample applauseSSound = null!;

        private readonly IBindable<bool> samplePlaybackDisabled = new BindableBool();

        [BackgroundDependencyLoader]
        private void load(ISamplePlaybackDisabler? samplePlaybackDisabler)
        {
            Volume.Value = 0.8f;

            AddRange(
            [
                applauseDSound = new PoolableSkinnableSample(new SampleInfo(@"Results/applause-d")),
                applauseCSound = new PoolableSkinnableSample(new SampleInfo(@"Results/applause-c")),
                applauseBSound = new PoolableSkinnableSample(new SampleInfo(@"applause", @"Results/applause-b")),
                applauseASound = new PoolableSkinnableSample(new SampleInfo(@"applause", @"Results/applause-a")),
                applauseSSound = new PoolableSkinnableSample(new SampleInfo(@"applause", @"Results/applause-s")),
            ]);

            if (samplePlaybackDisabler != null)
                samplePlaybackDisabled.BindTo(samplePlaybackDisabler.SamplePlaybackDisabled);
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();

            samplePlaybackDisabled.BindValueChanged(val =>
            {
                if (val.NewValue)
                {
                    foreach (var sample in Children)
                        sample.Stop();
                }
            });
        }

        public void Play(ScoreRank scoreRank)
        {
            PoolableSkinnableSample? sample = scoreRank switch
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
            sample?.Play();
        }
    }
}
