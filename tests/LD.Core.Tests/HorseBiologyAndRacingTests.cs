using System;
using LivestockDynasty.Core;
using LivestockDynasty.Species;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class HorseBiologyAndRacingTests
    {
        [Fact]
        public void HorseProfileUsesSourcedGestationAndForageGuidance()
        {
            var profile = HorseBiologyProfileFactory.Create();
            Assert.True(profile.TryGetParameter("gestation_average_days", out var gestation));
            Assert.Equal(340, gestation.Value);
            Assert.True(profile.TryGetParameter("forage_minimum_percent_of_ration", out var forage));
            Assert.Equal(50, forage.Value);
            Assert.True(profile.TryGetParameter("roughage_minimum_percent_of_body_weight", out var roughage));
            Assert.Equal(1, roughage.Value);

            var runtime = HorseReproductionProfileFactory.CreateGestation(
                24L * 365L * 3L, 24L * 365L * 3L, 24L * 60L);
            Assert.Equal("horse", runtime.SpeciesCode);
            Assert.Equal(340L * 24L, runtime.DurationHours);
            Assert.Equal(1, runtime.ExpectedOffspringMaximum);
        }

        [Theory]
        [InlineData("C", "C", ThoroughbredDistanceAptitude.Sprint)]
        [InlineData("C", "T", ThoroughbredDistanceAptitude.MiddleDistance)]
        [InlineData("T", "T", ThoroughbredDistanceAptitude.Stamina)]
        public void ThoroughbredMstnMarkerMapsToPublishedDistanceAptitude(
            string maternal, string paternal, ThoroughbredDistanceAptitude expected)
        {
            var horse = new AnimalIdentity(AnimalId.NewId(), "horse", "Thoroughbred", "farm-1",
                AnimalSex.Male, default);
            var genotype = new GenotypeProfile(horse.Id, "horse", new[]
            {
                new LocusGenotype("MSTN_g.66493737C_T", maternal, paternal)
            });

            var result = new ThoroughbredRacingGeneticsAssessor().Assess(horse, genotype, true);
            Assert.Equal(expected, result.Aptitude);
            Assert.Equal(maternal + "/" + paternal, result.MstnGenotype);
            Assert.True(result.IsGeneticTestResult);
        }

        [Fact]
        public void MstnDistanceMarkerDoesNotApplyToOtherHorseBreeds()
        {
            var horse = new AnimalIdentity(AnimalId.NewId(), "horse", "Arabian", "farm-1",
                AnimalSex.Male, default);
            var result = new ThoroughbredRacingGeneticsAssessor().Assess(horse, null, false);
            Assert.Equal(ThoroughbredDistanceAptitude.NotApplicable, result.Aptitude);
        }

        [Fact]
        public void RaceReadinessRequiresFitnessAndHealthAndReportsGeneticDistanceFitSeparately()
        {
            var horse = new AnimalIdentity(AnimalId.NewId(), "horse", "Thoroughbred", "farm-1",
                AnimalSex.Male, default);
            var genotype = new GenotypeProfile(horse.Id, "horse", new[]
            {
                new LocusGenotype("MSTN_g.66493737C_T", "C", "C")
            });
            var engine = new HorseRacingReadinessEngine();

            var ready = engine.Assess(horse, AnimalLifecycleStatus.Alive, genotype, true,
                HorseRaceDistanceCategory.Sprint, 900, 700, 95, 90, 70, 75, 16.2);
            Assert.True(ready.CanEnterRace);
            Assert.Equal(HorseRaceDistanceFit.GeneticMatch, ready.DistanceFit);
            Assert.Equal(ThoroughbredDistanceAptitude.Sprint, ready.GeneticAptitude);

            var unfit = engine.Assess(horse, AnimalLifecycleStatus.Alive, genotype, true,
                HorseRaceDistanceCategory.Sprint, 900, 700, 95, 50, 70, 75, 16.2);
            Assert.False(unfit.CanEnterRace);
            Assert.Contains("conditioning", unfit.BlockingReason);
            Assert.Equal(HorseRaceDistanceFit.GeneticMatch, unfit.DistanceFit);
        }

        [Fact]
        public void HorseForageAssessmentUsesDryMatterAndProfileThresholds()
        {
            var profile = HorseBiologyProfileFactory.Create();
            var assessment = new HorseForageAssessmentEngine().Assess(
                totalRationDryMatterKg: 10,
                forageDryMatterKg: 7.5,
                liveWeightKg: 500,
                profile: profile);

            Assert.Equal(75, assessment.ForagePercentOfRation);
            Assert.Equal(1.5, assessment.ForagePercentOfBodyWeight);
            Assert.True(assessment.MeetsForageShare);
            Assert.True(assessment.MeetsMinimumRoughage);
            Assert.False(assessment.MeetsTypicalRoughageTarget);
        }

        [Fact]
        public void RaceSimulationRanksByProjectedSpeedAndPaysConfiguredPrizeShares()
        {
            var fast = new AnimalIdentity(AnimalId.NewId(), "horse", "Thoroughbred", "farm-1",
                AnimalSex.Male, default);
            var slow = new AnimalIdentity(AnimalId.NewId(), "horse", "Thoroughbred", "farm-1",
                AnimalSex.Female, default);
            var race = new HorseRaceDefinition(Guid.NewGuid(), 1200,
                HorseRaceDistanceCategory.Sprint, 70, 75, 100000m,
                new[] { 60m, 30m, 10m });
            var entrants = new[]
            {
                new HorseRaceEntrant(slow, AnimalLifecycleStatus.Alive, 90, 85, 12),
                new HorseRaceEntrant(fast, AnimalLifecycleStatus.Alive, 90, 85, 15)
            };

            var results = new HorseRaceSimulationService().Run(race, entrants);
            Assert.Equal(2, results.Count);
            Assert.Equal(fast.Id, results[0].HorseId);
            Assert.Equal(1, results[0].Placing);
            Assert.Equal(60000m, results[0].PrizeMoney);
            Assert.Equal(slow.Id, results[1].HorseId);
            Assert.Equal(2, results[1].Placing);
            Assert.Equal(30000m, results[1].PrizeMoney);
        }

        [Fact]
        public void RaceSimulationRejectsUnfitEntrantsAndInvalidPrizeAllocation()
        {
            Assert.Throws<ArgumentException>(() => new HorseRaceDefinition(Guid.NewGuid(), 1000,
                HorseRaceDistanceCategory.Sprint, 50, 50, 100m, new[] { 80m, 30m }));

            var race = new HorseRaceDefinition(Guid.NewGuid(), 1000,
                HorseRaceDistanceCategory.Stamina, 70, 70, 1000m, new[] { 100m });
            var horseA = new AnimalIdentity(AnimalId.NewId(), "horse", "Arabian", "farm-1",
                AnimalSex.Male, default);
            var horseB = new AnimalIdentity(AnimalId.NewId(), "horse", "Arabian", "farm-1",
                AnimalSex.Female, default);
            var entrants = new[]
            {
                new HorseRaceEntrant(horseA, AnimalLifecycleStatus.Alive, 90, 90, 10),
                new HorseRaceEntrant(horseB, AnimalLifecycleStatus.Alive, 90, 40, 9)
            };
            Assert.Throws<InvalidOperationException>(() => new HorseRaceSimulationService().Run(race, entrants));
        }

        [Fact]
        public void HorseRacePrizePayoutsFlowIntoFarmCashLedger()
        {
            var first = new AnimalIdentity(AnimalId.NewId(), "horse", "Thoroughbred", "farm-1",
                AnimalSex.Male, default);
            var second = new AnimalIdentity(AnimalId.NewId(), "horse", "Thoroughbred", "farm-1",
                AnimalSex.Female, default);
            var race = new HorseRaceDefinition(Guid.NewGuid(), 1000,
                HorseRaceDistanceCategory.MiddleDistance, 60, 60, 50000m,
                new[] { 70m, 30m });
            var entrants = new[]
            {
                new HorseRaceEntrant(first, AnimalLifecycleStatus.Alive, 90, 90, 14),
                new HorseRaceEntrant(second, AnimalLifecycleStatus.Alive, 90, 90, 12)
            };
            var ledger = new FarmFinanceLedger("IDR", 100000m, default);

            var results = new HorseRaceSimulationService().RunAndSettle(
                race, entrants, ledger, new SimulationTime(24));

            Assert.Equal(150000m, ledger.Balance);
            Assert.Equal(3, ledger.Transactions.Count);
            Assert.Equal(35000m, results[0].PrizeMoney);
            Assert.Equal(15000m, results[1].PrizeMoney);
        }
    }
}