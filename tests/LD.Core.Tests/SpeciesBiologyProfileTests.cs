using System;
using LivestockDynasty.Species;
using LivestockDynasty.Core;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class SpeciesBiologyProfileTests
    {
        [Fact]
        public void ParameterRequiresSourceAndRetainsPopulationScope()
        {
            var parameter = new SpeciesBiologyParameter("test_parameter", 1, "unit",
                "Test fixture source", "https://example.org/test-fixture",
                "Test publisher", BiologicalEvidenceGrade.PeerReviewed, "Test population");

            Assert.Equal("test_parameter", parameter.ParameterCode);
            Assert.Equal("Test population", parameter.PopulationOrBreedScope);
            Assert.Equal(BiologicalEvidenceGrade.PeerReviewed, parameter.EvidenceGrade);
        }

        [Fact]
        public void RejectsUnsourcedParameter()
        {
            Assert.Throws<ArgumentException>(() => new SpeciesBiologyParameter(
                "test_parameter", 1, "unit", " ", "https://example.org/test-fixture",
                "Test publisher", BiologicalEvidenceGrade.Preliminary));
        }

        [Fact]
        public void CreatesSevenIndependentResearchProfilesWithoutInventedBiology()
        {
            var registry = DefaultSpeciesProfileCatalog.CreateResearchRegistry();
            string[] codes = { "cattle", "chicken", "goat", "sheep", "pig", "duck", "horse" };

            Assert.Equal(7, registry.RegisteredSpeciesCodes.Count);
            foreach (var code in codes)
            {
                Assert.True(registry.TryGet(code, out var profile));
                Assert.Equal(code, profile.SpeciesCode);
                Assert.Equal("research", profile.ReviewStatus);
                Assert.Empty(profile.ParameterCodes);
            }
        }

        [Fact]
        public void ReferenceSeededProfilesContainSourcedSpeciesSpecificReproductiveDurations()
        {
            var registry = DefaultSpeciesProfileCatalog.CreateReferenceSeededRegistry();
            Assert.Equal(7, registry.RegisteredSpeciesCodes.Count);

            AssertParameter(registry, "cattle", "gestation_duration_average_days", 283);
            AssertParameter(registry, "goat", "gestation_duration_average_days", 150);
            AssertParameter(registry, "sheep", "gestation_duration_average_days", 150);
            AssertParameter(registry, "pig", "gestation_duration_average_days", 114);
            AssertParameter(registry, "horse", "gestation_duration_average_days", 340);
            AssertParameter(registry, "chicken", "egg_incubation_days", 21);
            AssertParameter(registry, "duck", "egg_incubation_days", 28);
            AssertParameter(registry, "duck", "muscovy_egg_incubation_days", 35);
            AssertParameter(registry, "cattle", "dairy_lactation_reference_days", 305);
            AssertParameter(registry, "chicken", "commercial_layer_onset_days", 140);
            AssertParameter(registry, "chicken", "backyard_layer_onset_days", 180);
            AssertParameter(registry, "chicken", "broiler_processing_age_min_weeks", 7);
            AssertParameter(registry, "chicken", "broiler_processing_age_max_weeks", 9);
        }


        [Fact]
        public void BeefCattleProfileContainsSourcedReproductiveAndHeiferManagementRanges()
        {
            var profile = CattleBeefBiologyProfileFactory.Create();
            Assert.Equal("cattle", profile.SpeciesCode);
            Assert.Equal("reference-seeded-beef-herd-needs-breed-and-system-validation", profile.ReviewStatus);
            AssertParameter(profile, "gestation_average_days", 283);
            AssertParameter(profile, "gestation_min_days", 279);
            AssertParameter(profile, "gestation_max_days", 287);
            AssertParameter(profile, "estrous_cycle_average_days", 21);
            AssertParameter(profile, "estrous_cycle_min_days", 17);
            AssertParameter(profile, "estrous_cycle_max_days", 24);
            AssertParameter(profile, "postpartum_first_estrus_average_days", 45);
            AssertParameter(profile, "heifer_target_mature_weight_min_percent", 60);
            AssertParameter(profile, "heifer_target_mature_weight_max_percent", 65);
        }


        [Fact]
        public void BeefCattleRuntimeProfileUsesSourcedGestationAndExplicitManagementInputs()
        {
            var runtime = CattleBeefReproductionProfileFactory.CreateGestationProfile(
                minimumFemaleAgeHours: 24L * 365L * 2L,
                minimumMaleAgeHours: 24L * 365L,
                recoveryHours: 24L * 45L,
                expectedOffspringMinimum: 1,
                expectedOffspringMaximum: 1);

            Assert.Equal("cattle", runtime.SpeciesCode);
            Assert.Equal(ReproductiveCycleType.Gestation, runtime.CycleType);
            Assert.Equal(283L * 24L, runtime.DurationHours);
            Assert.Equal(24L * 45L, runtime.RecoveryHours);
            Assert.Equal(1, runtime.ExpectedOffspringMinimum);
            Assert.Equal(1, runtime.ExpectedOffspringMaximum);
        }


        [Fact]
        public void DairyCattleProfileSeparatesLactationAndDryPeriodFromBeefReproduction()
        {
            var profile = CattleDairyBiologyProfileFactory.Create();

            Assert.Equal("cattle", profile.SpeciesCode);
            Assert.Equal("reference-seeded-dairy-lactation-needs-breed-parity-and-system-validation", profile.ReviewStatus);
            AssertParameter(profile, "dairy_lactation_reference_days", 305);
            AssertParameter(profile, "dairy_peak_milk_day_min", 40);
            AssertParameter(profile, "dairy_peak_milk_day_max", 70);
            AssertParameter(profile, "dairy_dry_period_min_days", 45);
            AssertParameter(profile, "dairy_dry_period_max_days", 60);
        }


        [Fact]
        public void DairyLactationAssessmentUsesParitySpecificPeakAndStageWindows()
        {
            var profile = CattleDairyBiologyProfileFactory.Create();
            var engine = new CattleDairyLactationAssessmentEngine();
            var calving = new SimulationTime(24L * 100);

            var firstLactationPeak = engine.Assess(calving,
                calving.AddHours(24L * 80), profile, 1);
            Assert.Equal(DairyLactationStage.Early, firstLactationPeak.Stage);
            Assert.True(firstLactationPeak.IsWithinExpectedPeakWindow);

            var matureCowBeforePeak = engine.Assess(calving,
                calving.AddHours(24L * 30), profile, 2);
            Assert.False(matureCowBeforePeak.IsWithinExpectedPeakWindow);

            var midLactation = engine.Assess(calving,
                calving.AddHours(24L * 150), profile, 2);
            Assert.Equal(DairyLactationStage.Mid, midLactation.Stage);

            var extended = engine.Assess(calving,
                calving.AddHours(24L * 306), profile, 2);
            Assert.Equal(DairyLactationStage.Extended, extended.Stage);
            Assert.True(extended.IsBeyondReferenceLactationLength);
        }

        private static void AssertParameter(SpeciesBiologyProfile profile, string code, double expected)
        {
            Assert.True(profile.TryGetParameter(code, out var parameter));
            Assert.Equal(expected, parameter.Value);
            Assert.Equal(BiologicalEvidenceGrade.GovernmentOrUniversity, parameter.EvidenceGrade);
            Assert.False(string.IsNullOrWhiteSpace(parameter.SourceUri));
        }

        private static void AssertParameter(SpeciesBiologyProfileRegistry registry,
            string speciesCode, string parameterCode, double expectedValue)
        {
            Assert.True(registry.TryGet(speciesCode, out var profile));
            Assert.True(profile.TryGetParameter(parameterCode, out var parameter));
            Assert.Equal(expectedValue, parameter.Value);
            Assert.False(string.IsNullOrWhiteSpace(parameter.SourceUri));
            Assert.False(string.IsNullOrWhiteSpace(parameter.SourceTitle));
        }

        [Fact]
        public void RejectsDuplicateParameterWithinProfile()
        {
            var profile = new SpeciesBiologyProfile("duck", 1, "research");
            var parameter = new SpeciesBiologyParameter("test_parameter", 1, "unit",
                "Test fixture source", "https://example.org/test-fixture", "Test publisher",
                BiologicalEvidenceGrade.GovernmentOrUniversity);
            profile.AddParameter(parameter);
            Assert.Throws<InvalidOperationException>(() => profile.AddParameter(parameter));
        }
    }
}