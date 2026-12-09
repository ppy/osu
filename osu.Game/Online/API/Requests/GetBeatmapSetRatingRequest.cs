// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using osu.Game.Online.API.Requests.Responses;

namespace osu.Game.Online.API.Requests
{
    public class GetBeatmapSetRatingRequest : APIRequest<APIBeatmapSetRating>
    {
        public int BeatmapSetId { get; }

        public GetBeatmapSetRatingRequest(int beatmapSetId)
        {
            BeatmapSetId = beatmapSetId;
        }

        protected override string Target => $@"beatmapsets/{BeatmapSetId}/ratings";
    }
}
