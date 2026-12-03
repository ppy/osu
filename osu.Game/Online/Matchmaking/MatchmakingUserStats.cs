// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

namespace osu.Game.Online.Matchmaking
{
    public readonly record struct MatchmakingUserStats(int Rating, double Sigma, int? Rank)
    {
        /// <summary>
        /// The user's current rating.
        /// </summary>
        public int Rating { get; init; } = Rating;

        /// <summary>
        /// The user's current sigma (rank uncertainty) value.
        /// </summary>
        public double Sigma { get; init; } = Sigma;

        /// <summary>
        /// The user's current rank. <c>null</c> if the current rating is provisional.
        /// </summary>
        public int? Rank { get; init; } = Rank;
    }
}
