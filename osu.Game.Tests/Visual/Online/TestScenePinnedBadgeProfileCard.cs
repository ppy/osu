// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using NUnit.Framework;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Testing;
using osu.Game.Online.API.Requests.Responses;
using osu.Game.Overlays;
using osu.Game.Overlays.Profile;
using osu.Game.Overlays.Profile.Header.Components;
using osu.Game.Rulesets.Osu;
using osu.Game.Users;

namespace osu.Game.Tests.Visual.Online
{
    public partial class TestScenePinnedBadgeProfileCard : OsuManualInputManagerTestScene
    {
        [Cached]
        private readonly OverlayColourProvider colourProvider = new OverlayColourProvider(OverlayColourScheme.Pink);

        private readonly Bindable<UserProfileData?> userData = new Bindable<UserProfileData?>(new UserProfileData(new APIUser
        {
            Badges = new[]
            {
                new Badge
                {
                    AwardedAt = DateTimeOffset.FromUnixTimeSeconds(1505741569),
                    Description = "Outstanding help by being a voluntary test subject.",
                    ImageName = "contributor-new.png",
                    ImageUrl = "https://assets.ppy.sh/profile-badges/contributor-new@2x.png",
                    ImageUrlLowRes = "https://assets.ppy.sh/profile-badges/contributor-new.png",
                    Url = "https://osu.ppy.sh/wiki/en/People/Community_Contributors",
                },
            }
        }, new OsuRuleset().RulesetInfo));

        private PinnedBadgeProfileCard profileCard = null!;

        [SetUpSteps]
        public void SetUpSteps()
        {
            AddStep("create", () => Child = new Container
            {
                AutoSizeAxes = Axes.Y,
                Width = 300,
                Anchor = Anchor.Centre,
                Origin = Anchor.Centre,
                Child = profileCard = new PinnedBadgeProfileCard { User = { BindTarget = userData } },
            });
        }

        [Test]
        public void TestVisibility()
        {
            AddStep("set pinned badge name", () => update(u => u.PinnedBadgeImageName = "contributor-new.png"));
            AddAssert("card is present", () => profileCard.IsPresent, () => Is.True);

            AddStep("set no badge name", () => update(u => u.PinnedBadgeImageName = null));
            AddAssert("card is not present", () => profileCard.IsPresent, () => Is.False);

            AddStep("set invalid badge name", () => update(u => u.PinnedBadgeImageName = "this-badge-does-not-exist.png"));
            AddAssert("card is not present", () => profileCard.IsPresent, () => Is.False);
        }

        private void update(Action<APIUser> change)
        {
            change.Invoke(userData.Value!.User);
            userData.Value = new UserProfileData(userData.Value.User, userData.Value.Ruleset);
        }
    }
}
