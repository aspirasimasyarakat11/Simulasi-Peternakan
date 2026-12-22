using LivestockDynasty.Core;
using LivestockDynasty.Species;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class PigBiologyProfileTests
    {
        [Fact]
        public void PigProfileContainsSourcedReproductionAndGestationStageReferences()
        {
            var profile = PigBiologyProfileFactory.Create();
            Assert.Equal("pig", profile.SpeciesCode);
            Assert.True(profile.TryGetParameter("gestation_average_days", out var gestation));
            Assert.Equal(114, gestation.Value);
            Assert.Equal(BiologicalEvidenceGrade.GovernmentOrUniversity, gestation.EvidenceGrade);
            Assert.True(profile.TryGetParameter("estrous_cycle_min_days", out var cycleMin));
            Assert.True(profile.TryGetParameter("estrous_cycle_max_days", out var cycleMax));
            Assert.Equal(18, cycleMin.Value);
            Assert.Equal(21, cycleMax.Value);
        }

        [Fact]
        public void PigRuntimeProfileAndGestationStagesUseSourcedReference()
        {
            var runtime = PigReproductionProfileFactory.CreateGestation(
                24L * 365L, 24L * 365L, 24L * 30L, 1, 18);
            Assert.Equal("pig", runtime.SpeciesCode);
            Assert.Equal(114L * 24L, runtime.DurationHours);
            Assert.Equal(18, runtime.ExpectedOffspringMaximum);

            var profile = PigBiologyProfileFactory.Create();
            var engine = new PigGestationAssessmentEngine();
            var bredAt = new SimulationTime(0);
            Assert.Equal(PigGestationStage.Early,
                engine.Assess(bredAt, new SimulationTime(24L * 20), profile).Stage);
            Assert.Equal(PigGestationStage.Mid,
                engine.Assess(bredAt, new SimulationTime(24L * 50), profile).Stage);
            Assert.Equal(PigGestationStage.Late,
                engine.Assess(bredAt, new SimulationTime(24L * 100), profile).Stage);
            var overdue = engine.Assess(bredAt, new SimulationTime(24L * 115), profile);
            Assert.Equal(PigGestationStage.Overdue, overdue.Stage);
            Assert.True(overdue.IsBeyondReferenceDueDay);
        }
    }
}