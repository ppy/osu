// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Globalization;
using System.Net.Http;
using osu.Framework.IO.Network;

namespace osu.Game.Online.API.Requests
{
    public class RateBeatmapSetRequest : APIRequest
    {
        public int BeatmapSetId { get; }
        public int? Rating { get; }

        public RateBeatmapSetRequest(int beatmapSetId, int? rating)
        {
            BeatmapSetId = beatmapSetId;
            Rating = rating;
        }

        protected override WebRequest CreateWebRequest()
        {
            var req = base.CreateWebRequest();
            req.Method = HttpMethod.Post;
            if (Rating != null)
                req.AddParameter(@"rating", Rating.Value.ToString(CultureInfo.InvariantCulture));
            return req;
        }

        protected override string Target => $@"beatmapsets/{BeatmapSetId}/ratings";
    }
}
