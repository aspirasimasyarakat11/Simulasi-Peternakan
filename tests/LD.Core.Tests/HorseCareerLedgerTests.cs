using System;
using System.Linq;
using LivestockDynasty.Core;
using LivestockDynasty.Species;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class HorseCareerLedgerTests
    {
        [Fact]
        public void RecordsOfficialResultsAndBuildsCareerSummary()
        {
            var first = Horse("thoroughbred");
            var second = Horse("quarter-horse");
            var race = new HorseRaceDefinition(Guid.NewGuid(), 1200,
                HorseRaceDistanceCategory.Sprint, 50, 50, 1000m,
                new[] { 60m, 30m });
            var results = new HorseRaceSimulationService().Run(race, new[]
            {
                new HorseRaceEntrant(first, AnimalLifecycleStatus.Alive, 90, 90, 18),
                new HorseRaceEntrant(second, AnimalLifecycleStatus.Alive, 90, 90, 15)
            });

            var ledger = new HorseCareerLedger();
            ledger.RecordResults(results, new SimulationTime(500));

            Assert.Equal(2, ledger.Records.Count);
            Assert.True(ledger.TryGetSummary(first.Id, out var summary));
            Assert.Equal(1, summary.Starts);
            Assert.Equal(1, summary.Wins);
            Assert.Equal(1, summary.TopThreeFinishes);
            Assert.Equal(600m, summary.CareerPrizeMoney);
            Assert.Equal(results.First(x => x.HorseId == first.Id).FinishTimeSeconds,
                summary.BestFinishTimeSeconds);
        }

        [Fact]
        public void DuplicateRaceResultIsRejectedWithoutPartialWrites()
        {
            var horse = Horse("thoroughbred");
            var rival = Horse("quarter-horse");
            var race = new HorseRaceDefinition(Guid.NewGuid(), 1000,
                HorseRaceDistanceCategory.Sprint, 0, 0, 0m, new[] { 0m, 0m });
            var results = new HorseRaceSimulationService().Run(race, new[]
            {
                new HorseRaceEntrant(horse, AnimalLifecycleStatus.Alive, 90, 90, 17),
                new HorseRaceEntrant(rival, AnimalLifecycleStatus.Alive, 90, 90, 16)
            });
            var ledger = new HorseCareerLedger();
            ledger.RecordResults(results, new SimulationTime(100));

            Assert.Throws<InvalidOperationException>(() =>
                ledger.RecordResults(results, new SimulationTime(200)));
            Assert.Equal(2, ledger.Records.Count);
        }

        [Fact]
        public void SummaryReturnsFalseForHorseWithoutRaceHistory()
        {
            Assert.False(new HorseCareerLedger().TryGetSummary(Horse("thoroughbred").Id, out _));
        }

        private static AnimalIdentity Horse(string breed) => new AnimalIdentity(
            AnimalId.NewId(), "horse", breed, "farm-a", AnimalSex.Male, default);
    }
}