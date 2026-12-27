// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using Newtonsoft.Json;

namespace osu.Game.Online.API.Requests.Responses
{
    public class APIBeatmapSetRating
    {
        [JsonProperty(@"disallow_rating_reason")]
        public string? DisallowRatingReason { get; set; }

        [JsonProperty(@"total_rating")]
        public float TotalRating { get; set; }

        [JsonProperty(@"user_rating")]
        public int? UserRating { get; set; }
    }
}
