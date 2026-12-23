using System;
using LivestockDynasty.Core;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class AstraCareAssessmentBridgeTests
    {
        [Fact]
        public void BuildsPriorityQueueFromRecordedHealthObservations()
        {
            var animal = AnimalId.NewId();
            var otherAnimal = AnimalId.NewId();
            var urgentObservation = new HealthObservation(animal, new SimulationTime(10), "reduced_hydration", 3);
            var routineObservation = new HealthObservation(otherAnimal, new SimulationTime(11), "coat_check", 1);
            var urgent = Assessment(animal, "cattle", "check_hydration", 0.9, 0.4, urgentObservation.ObservationId);
            var routine = Assessment(otherAnimal, "horse", "routine_check", 0.1, 0.9, routineObservation.ObservationId);

            var queue = new AstraCareAssessmentBridge().BuildPriorityQueue(
                new[] { routine, urgent }, new[] { routineObservation, urgentObservation });

            Assert.Equal(2, queue.Count);
            Assert.Equal(animal, queue[0].Candidate.AnimalId);
            Assert.Equal("check_hydration", queue[0].Candidate.ActionCode);
            Assert.Equal("assessment-source", queue[0].Candidate.SourceAssessmentReference);
        }

        [Fact]
        public void RejectsAssessmentWhoseObservationIsMissing()
        {
            var assessment = Assessment(AnimalId.NewId(), "cattle", "inspect", 0.5, 0.5, Guid.NewGuid());

            Assert.Throws<InvalidOperationException>(() =>
                new AstraCareAssessmentBridge().BuildPriorityQueue(new[] { assessment }, Array.Empty<HealthObservation>()));
        }

        [Fact]
        public void RejectsObservationOwnedByAnotherAnimal()
        {
            var observation = new HealthObservation(AnimalId.NewId(), new SimulationTime(5), "lameness", 2);
            var assessment = Assessment(AnimalId.NewId(), "goat", "inspect", 0.5, 0.5, observation.ObservationId);

            Assert.Throws<InvalidOperationException>(() =>
                new AstraCareAssessmentBridge().BuildPriorityQueue(new[] { assessment }, new[] { observation }));
        }

        [Fact]
        public void RejectsObservationRecordedAfterAssessmentTime()
        {
            var animal = AnimalId.NewId();
            var observation = new HealthObservation(animal, new SimulationTime(20), "fever", 2);
            var assessment = new AstraCareAssessment(animal, "cattle", "review", new SimulationTime(10),
                0.5, 0.5, 0.5, "assessment-source", new[] { observation.ObservationId });

            Assert.Throws<InvalidOperationException>(() =>
                new AstraCareAssessmentBridge().BuildPriorityQueue(new[] { assessment }, new[] { observation }));
        }

        [Fact]
        public void RejectsDuplicateObservationIdsInHealthHistory()
        {
            var animal = AnimalId.NewId();
            var observation = new HealthObservation(animal, new SimulationTime(5), "cough", 1);
            var assessment = Assessment(animal, "cattle", "review", 0.5, 0.5, observation.ObservationId);

            Assert.Throws<ArgumentException>(() =>
                new AstraCareAssessmentBridge().BuildPriorityQueue(new[] { assessment }, new[] { observation, observation }));
        }

        [Fact]
        public void RequiresAtLeastOneUniqueSourceObservation()
        {
            Assert.Throws<ArgumentException>(() =>
                new AstraCareAssessment(animalId: AnimalId.NewId(), speciesCode: "cattle",
                    actionCode: "inspect", assessedAt: new SimulationTime(5), welfareRisk: 0.5,
                    timeUrgency: 0.5, evidenceConfidence: 0.5, assessmentReference: "assessment",
                    sourceObservationIds: Array.Empty<Guid>()));
        }

        [Fact]
        public void RejectsNullInputsAndInvalidAssessmentSignals()
        {
            var bridge = new AstraCareAssessmentBridge();
            Assert.Throws<ArgumentNullException>(() => bridge.BuildPriorityQueue(null, Array.Empty<HealthObservation>()));
            Assert.Throws<ArgumentNullException>(() => bridge.BuildPriorityQueue(Array.Empty<AstraCareAssessment>(), null));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new AstraCareAssessment(AnimalId.NewId(), "cattle", "inspect", new SimulationTime(1),
                    double.NaN, 0.5, 0.5, "assessment", new[] { Guid.NewGuid() }));
        }

        private static AstraCareAssessment Assessment(AnimalId animal, string species,
            string action, double risk, double urgency, Guid observationId)
        {
            return new AstraCareAssessment(animal, species, action, new SimulationTime(12),
                risk, urgency, 0.8, "assessment-source", new[] { observationId });
        }
    }
}
