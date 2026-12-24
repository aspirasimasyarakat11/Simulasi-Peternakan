using LivestockDynasty.Core;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class BreedingEligibilityTests
    {
        private static AnimalIdentity Make(AnimalSex sex, long birthHour, AnimalId? dam = null, AnimalId? sire = null)
        {
            return new AnimalIdentity(AnimalId.NewId(), "cattle", "breed", "farm", sex,
                new SimulationTime(birthHour), dam, sire);
        }

        private static BreedingCandidate Candidate(AnimalIdentity animal, bool pregnant = false)
        {
            return new BreedingCandidate(animal, AnimalLifecycleStatus.Alive, 90, pregnant, new SimulationTime(0));
        }

        private static BreedingPolicy Policy()
        {
            return new BreedingPolicy("cattle", 100, 100, 10000, 10000, 70, 0.25);
        }

        [Fact]
        public void AllowsPairThatPassesAllConfiguredGates()
        {
            var female = Make(AnimalSex.Female, 0);
            var male = Make(AnimalSex.Male, 0);
            var pedigree = new PedigreeAnalyzer().Analyze(new[] { female, male });

            var result = new BreedingEligibilityEngine().Assess(Candidate(female), Candidate(male),
                Policy(), new SimulationTime(500), pedigree);

            Assert.True(result.IsEligible);
            Assert.Equal("eligible", result.ReasonCode);
        }

        [Fact]
        public void RejectsBreedingAcrossDifferentFarms()
        {
            var female = Make(AnimalSex.Female, 0);
            var male = new AnimalIdentity(AnimalId.NewId(), "cattle", "breed", "farm-other",
                AnimalSex.Male, new SimulationTime(0));
            var pedigree = new PedigreeAnalyzer().Analyze(new[] { female, male });

            var result = new BreedingEligibilityEngine().Assess(Candidate(female), Candidate(male),
                Policy(), new SimulationTime(500), pedigree);

            Assert.False(result.IsEligible);
            Assert.Equal("different_farms", result.ReasonCode);
        }

        [Fact]
        public void RejectsPregnantFemale()
        {
            var female = Make(AnimalSex.Female, 0);
            var male = Make(AnimalSex.Male, 0);
            var pedigree = new PedigreeAnalyzer().Analyze(new[] { female, male });

            var result = new BreedingEligibilityEngine().Assess(Candidate(female, true), Candidate(male),
                Policy(), new SimulationTime(500), pedigree);

            Assert.False(result.IsEligible);
            Assert.Equal("female_pregnant", result.ReasonCode);
        }

        [Fact]
        public void RejectsAnimalsBelowMaturityAge()
        {
            var female = Make(AnimalSex.Female, 450);
            var male = Make(AnimalSex.Male, 0);
            var pedigree = new PedigreeAnalyzer().Analyze(new[] { female, male });

            var result = new BreedingEligibilityEngine().Assess(Candidate(female), Candidate(male),
                Policy(), new SimulationTime(500), pedigree);

            Assert.Equal("female_age_outside_range", result.ReasonCode);
        }
        [Fact]
        public void RejectsPairWhenEitherBirthTimeIsUnknown()
        {
            var female = new AnimalIdentity(AnimalId.NewId(), "cattle", "breed", "farm",
                AnimalSex.Female, new SimulationTime(0), birthTimeKnown: false);
            var male = Make(AnimalSex.Male, 0);
            var pedigree = new PedigreeAnalyzer().Analyze(new[] { female, male });

            var result = new BreedingEligibilityEngine().Assess(Candidate(female), Candidate(male),
                Policy(), new SimulationTime(500), pedigree);

            Assert.False(result.IsEligible);
            Assert.Equal("birth_time_unknown", result.ReasonCode);
        }
    }
}
