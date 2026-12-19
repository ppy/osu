// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Globalization;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Game.Rulesets.Scoring;
using osu.Game.Skinning;
using osuTK;

namespace osu.Game.Rulesets.Taiko.Skinning.Legacy
{
    public partial class LegacyTaikoComboCounter : CompositeDrawable, ISerialisableDrawable
    {
        public bool UsesFixedAnchor { get; set; }

        public IBindable<int> Current = new BindableInt { MinValue = 0 };

        private const double fade_out_duration = 100;
        private const double rolling_duration = 20;

        /// <summary>
        /// Value shown at the current moment.
        /// </summary>
        public int DisplayedCount
        {
            get => displayedCount;
            private set
            {
                if (displayedCount == value)
                    return;

                countText.Text = value.ToString(CultureInfo.InvariantCulture);
                countContainer.Size = countText.Size;

                displayedCount = value;
            }
        }

        private int displayedCount;

        private Container countContainer = null!;
        private LegacySpriteText countText = null!;

        [BackgroundDependencyLoader]
        private void load(ScoreProcessor scoreProcessor)
        {
            AutoSizeAxes = Axes.Both;

            InternalChild = countContainer = new Container
            {
                Child = countText = new LegacySpriteText(LegacyFont.Combo)
                {
                    Alpha = 0,
                    AlwaysPresent = true,
                    FixedWidth = true,
                    BypassAutoSizeAxes = Axes.Both,
                    Anchor = Anchor.BottomCentre,
                    Origin = Anchor.BottomCentre,
                }
            };

            Current.BindTo(scoreProcessor.Combo);
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();

            countText.Text = Current.Value.ToString(CultureInfo.InvariantCulture);

            Current.BindValueChanged(updateCount, true);

            countContainer.Size = countText.Size;
        }

        private void updateCount(ValueChangedEvent<int> e)
        {
            if (!IsLoaded)
                return;

            if (e.NewValue != 0)
            {
                FinishTransforms(false, nameof(DisplayedCount));

                if (e.OldValue + 1 == e.NewValue)
                    onCountIncrement();
                else
                    onCountChange();
            }
            else
                onCountRolling();
        }

        private void onCountIncrement()
        {
            DisplayedCount = Current.Value;
            countText.ScaleTo(new Vector2(1f, 1.4f))
                     .ScaleTo(1f, 300, Easing.Out)
                     .FadeIn();
        }

        private void onCountChange()
        {
            DisplayedCount = Current.Value;

            countText.ScaleTo(1f).FadeTo(Current.Value == 0 ? 0f : 1f);
        }

        private void onCountRolling()
        {
            if (DisplayedCount > 0)
            {
                countText.FadeTo(0.5f, 300);
            }

            countText.Delay(getProportionalDuration(DisplayedCount, Current.Value))
                     .FadeOut(fade_out_duration);

            this.TransformTo(nameof(DisplayedCount), Current.Value, getProportionalDuration(DisplayedCount, Current.Value));
        }

        private double getProportionalDuration(int currentValue, int newValue)
        {
            double difference = currentValue > newValue ? currentValue - newValue : newValue - currentValue;
            return difference * rolling_duration;
        }
    }
}
