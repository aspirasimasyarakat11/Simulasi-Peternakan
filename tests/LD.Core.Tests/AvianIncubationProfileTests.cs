using System;
using Xunit;

namespace LivestockDynasty.Core.Tests
{
    public sealed class AvianIncubationProfileTests
    {
        private static AvianIncubationProfile Chicken() => new AvianIncubationProfile(
            "chicken.general.forced-air", "chicken", "General chicken; forced-air incubator",
            21, 37.5, 38.1, 55, 60, 37.5, 38.1, 65, 70,
            3, 5, 18, 18, "Tips for a Successful Hatch", "https://poultry.tamu.edu/wp-content/uploads/sites/14/2023/07/EPS-003-Tips-for-a-Successful-Hatch.pdf",
            "Texas A&M AgriLife Extension");

        private static AvianIncubationProfile Duck() => new AvianIncubationProfile(
            "duck.common.forced-air", "duck", "Common domestic duck; Cornell Duck Research Lab",
            28, 37.5, 37.5, 55, 55, 37.5, 37.5, null, null,
            4, 24, 25, 25, "Hatching Duck Eggs", "https://www.vet.cornell.edu/animal-health-diagnostic-center/programs/duck-research-laboratory/hatching-duck-eggs",
            "Cornell University College of Veterinary Medicine");

        [Fact]
        public void ChickenProfileHasSeparateLockdownAndStopsTurningOnDay18()
        {
            var profile = Chicken();
            Assert.Equal(IncubationStage.Setting, profile.GetStage(17));
            Assert.Equal(IncubationStage.Lockdown, profile.GetStage(18));
            Assert.True(profile.ShouldTurnEggs(17));
            Assert.False(profile.ShouldTurnEggs(18));
            Assert.Equal(IncubationStage.Completed, profile.GetStage(22));
        }

        [Fact]
        public void DuckProfileUsesItsOwnTwentyEightDaySchedule()
        {
            var profile = Duck();
            Assert.Equal(28, profile.IncubationDays);
            Assert.Equal(IncubationStage.Setting, profile.GetStage(24));
            Assert.Equal(IncubationStage.Lockdown, profile.GetStage(25));
            Assert.False(profile.ShouldTurnEggs(25));
            Assert.Equal(IncubationStage.Completed, profile.GetStage(29));
        }

        [Fact]
        public void AssessmentFlagsOutOfRangeConditions()
        {
            var reading = new IncubationEnvironmentReading(Guid.NewGuid(), "INC-01",
                new SimulationTime(24 * 5), 39.0, 40, 50, 1);
            var result = IncubationAssessmentEngine.Assess(Chicken(), reading, 5);
            Assert.False(result.IsWithinConfiguredEnvelope);
            Assert.Contains("Temperature outside configured range.", result.Deviations);
            Assert.Contains("Relative humidity outside configured range.", result.Deviations);
            Assert.Contains("Egg turning frequency outside configured range.", result.Deviations);
        }

        [Fact]
        public void AssessmentAcceptsChickenSettingConditions()
        {
            var reading = new IncubationEnvironmentReading(Guid.NewGuid(), "INC-01",
                new SimulationTime(24 * 5), 37.6, 57, 60, 4);
            var result = IncubationAssessmentEngine.Assess(Chicken(), reading, 5);
            Assert.True(result.IsWithinConfiguredEnvelope);
            Assert.Equal(IncubationStage.Setting, result.Stage);
        }

        [Fact]
        public void AssessmentRejectsTurningDuringLockdown()
        {
            var reading = new IncubationEnvironmentReading(Guid.NewGuid(), "INC-01",
                new SimulationTime(24 * 18), 37.4, 68, 60, 1);
            var result = IncubationAssessmentEngine.Assess(Chicken(), reading, 18);
            Assert.Contains("Egg turning should have stopped for lockdown.", result.Deviations);
        }

        [Fact]
        public void ProfileRequiresEvidenceAndRejectsInvalidSpecies()
        {
            Assert.Throws<ArgumentException>(() => new AvianIncubationProfile(
                "x", "turkey", "unknown", 21, 37, 38, 50, 60, 37, 38, 60, 70, 3, 5, 18, 18,
                "source", "https://example.org", "publisher"));
            Assert.Throws<ArgumentException>(() => new AvianIncubationProfile(
                "x", "chicken", "unknown", 21, 37, 38, 50, 60, 37, 38, 60, 70, 3, 5, 18, 18,
                "", "https://example.org", "publisher"));
        }
    }
}