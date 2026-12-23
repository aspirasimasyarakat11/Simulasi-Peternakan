using System;
using System.Collections.Generic;
using LivestockDynasty.Core;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class AstraCarePriorityEngineTests
    {
        [Fact]
        public void WelfareRiskTakesPrecedenceOverTimeUrgency()
        {
            var highRisk = Candidate("cattle", "check_hydration", 0.9, 0.1, 0.5);
            var urgentRoutine = Candidate("horse", "routine_check", 0.2, 1.0, 1.0);

            var ranked = new AstraCarePriorityEngine().Rank(new[] { urgentRoutine, highRisk });

            Assert.Equal(highRisk, ranked[0].Candidate);
            Assert.Equal(1, ranked[0].Position);
            Assert.Equal(urgentRoutine, ranked[1].Candidate);
        }

        [Fact]
        public void TimeUrgencyBreaksEqualWelfareRisk()
        {
            var later = Candidate("goat", "inspect", 0.5, 0.2, 1.0);
            var sooner = Candidate("sheep", "inspect", 0.5, 0.8, 0.1);

            var ranked = new AstraCarePriorityEngine().Rank(new[] { later, sooner });

            Assert.Equal(sooner, ranked[0].Candidate);
        }

        [Fact]
        public void EvidenceConfidenceBreaksRemainingSignalTies()
        {
            var uncertain = Candidate("pig", "review", 0.5, 0.5, 0.4);
            var supported = Candidate("duck", "review", 0.5, 0.5, 0.9);

            var ranked = new AstraCarePriorityEngine().Rank(new[] { uncertain, supported });

            Assert.Equal(supported, ranked[0].Candidate);
        }

        [Fact]
        public void ExactSignalTiesHaveStableIdentityBasedOrdering()
        {
            var firstId = new AnimalId(Guid.Parse("00000000-0000-0000-0000-000000000001"));
            var secondId = new AnimalId(Guid.Parse("00000000-0000-0000-0000-000000000002"));
            var first = new AstraCareCandidate(secondId, "cattle", "inspect", 0.5, 0.5, 0.5, "assessment-2");
            var second = new AstraCareCandidate(firstId, "cattle", "inspect", 0.5, 0.5, 0.5, "assessment-1");

            var engine = new AstraCarePriorityEngine();
            var forward = engine.Rank(new[] { first, second });
            var reverse = engine.Rank(new[] { second, first });

            Assert.Equal(forward[0].Candidate.AnimalId, reverse[0].Candidate.AnimalId);
            Assert.Equal(firstId, forward[0].Candidate.AnimalId);
        }

        [Fact]
        public void RejectsUnboundedOrNonFiniteSignals()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Candidate("cattle", "inspect", -0.1, 0.5, 0.5));
            Assert.Throws<ArgumentOutOfRangeException>(() => Candidate("cattle", "inspect", 0.5, 1.1, 0.5));
            Assert.Throws<ArgumentOutOfRangeException>(() => Candidate("cattle", "inspect", 0.5, 0.5, double.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => Candidate("cattle", "inspect", double.PositiveInfinity, 0.5, 0.5));
        }

        [Fact]
        public void RequiresAssessmentProvenanceAndCodes()
        {
            Assert.Throws<ArgumentException>(() =>
                new AstraCareCandidate(AnimalId.NewId(), " ", "inspect", 0.5, 0.5, 0.5, "source"));
            Assert.Throws<ArgumentException>(() =>
                new AstraCareCandidate(AnimalId.NewId(), "cattle", "inspect", 0.5, 0.5, 0.5, " "));
        }

        [Fact]
        public void RejectsDuplicateAnimalActionAndNullCandidates()
        {
            var candidate = Candidate("cattle", "inspect", 0.5, 0.5, 0.5);
            Assert.Throws<ArgumentException>(() =>
                new AstraCarePriorityEngine().Rank(new[] { candidate, candidate }));
            Assert.Throws<ArgumentException>(() =>
                new AstraCarePriorityEngine().Rank(new AstraCareCandidate[] { null }));
        }

        [Fact]
        public void EmptyInputReturnsAnEmptyReadOnlyQueue()
        {
            var ranked = new AstraCarePriorityEngine().Rank(new List<AstraCareCandidate>());

            Assert.Empty(ranked);
            Assert.IsAssignableFrom<IReadOnlyList<AstraCarePriority>>(ranked);
        }

        private static AstraCareCandidate Candidate(string species, string action,
            double welfareRisk, double urgency, double confidence)
        {
            return new AstraCareCandidate(AnimalId.NewId(), species, action,
                welfareRisk, urgency, confidence, "unit-test-assessment");
        }
    }
}
