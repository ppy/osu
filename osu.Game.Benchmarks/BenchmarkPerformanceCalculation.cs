// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.IO;
using BenchmarkDotNet.Attributes;
using osu.Framework.IO.Stores;
using osu.Game.Beatmaps;
using osu.Game.IO;
using osu.Game.IO.Archives;
using osu.Game.Rulesets.Catch;
using osu.Game.Rulesets.Difficulty;
using osu.Game.Rulesets.Mania;
using osu.Game.Rulesets.Osu;
using osu.Game.Rulesets.Taiko;
using osu.Game.Scoring;
using osu.Game.Tests.Resources;

namespace osu.Game.Benchmarks
{
    public class BenchmarkPerformanceCalculation : BenchmarkTest
    {
        private record Data(PerformanceCalculator Calculator, IWorkingBeatmap WorkingBeatmap, ScoreInfo Score);

        private PerformanceCalculator osuCalculator = null!;
        private PerformanceCalculator taikoCalculator = null!;
        private PerformanceCalculator catchCalculator = null!;
        private PerformanceCalculator maniaCalculator = null!;

        private Data osuData = null!;
        private Data taikoData = null!;
        private Data catchData = null!;
        private Data maniaData = null!;

        public override void SetUp()
        {
            using var resources = new DllResourceStore(typeof(TestResources).Assembly);

            using var archive = resources.GetStream("Resources/Archives/241526 Soleily - Renatus.osz");
            using var archiveReader = new ZipArchiveReader(archive);

            var osuBeatmap = readBeatmap(archiveReader, "Soleily - Renatus (Gamu) [Insane].osu");
            var taikoBeatmap = readBeatmap(archiveReader, "Soleily - Renatus (MMzz) [Oni].osu");
            var catchBeatmap = readBeatmap(archiveReader, "Soleily - Renatus (Deif) [Salad].osu");
            var maniaBeatmap = readBeatmap(archiveReader, "Soleily - Renatus (ExPew) [Another].osu");

            osuCalculator = new OsuRuleset().CreatePerformanceCalculator();
            taikoCalculator = new TaikoRuleset().CreatePerformanceCalculator();
            catchCalculator = new CatchRuleset().CreatePerformanceCalculator();
            maniaCalculator = new ManiaRuleset().CreatePerformanceCalculator();

            osuData = new Data(osuCalculator, osuBeatmap, TestResources.CreateTestScoreInfo(osuBeatmap.BeatmapInfo));
            taikoData = new Data(taikoCalculator, taikoBeatmap, TestResources.CreateTestScoreInfo(taikoBeatmap.BeatmapInfo));
            catchData = new Data(catchCalculator, catchBeatmap, TestResources.CreateTestScoreInfo(catchBeatmap.BeatmapInfo));
            maniaData = new Data(maniaCalculator, maniaBeatmap, TestResources.CreateTestScoreInfo(maniaBeatmap.BeatmapInfo));
        }

        private WorkingBeatmap readBeatmap(ZipArchiveReader archiveReader, string beatmapName)
        {
            using var beatmapStream = new MemoryStream();
            archiveReader.GetStream(beatmapName).CopyTo(beatmapStream);

            beatmapStream.Seek(0, SeekOrigin.Begin);
            using var reader = new LineBufferedReader(beatmapStream);

            var decoder = Beatmaps.Formats.Decoder.GetDecoder<Beatmap>(reader);
            return new FlatWorkingBeatmap(decoder.Decode(reader));
        }

        [Benchmark]
        public void CalculatePerformanceOsu() => calculate(osuData);

        [Benchmark]
        public void CalculatePerformanceTaiko() => calculate(taikoData);

        [Benchmark]
        public void CalculatePerformanceCatch() => calculate(catchData);

        [Benchmark]
        public void CalculatePerformanceMania() => calculate(maniaData);

        private double calculate(Data data) => data.Calculator.Calculate(data.Score, data.WorkingBeatmap).Total;
    }
}
