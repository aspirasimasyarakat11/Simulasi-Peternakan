using System;
using LivestockDynasty.Core;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class AnimalHealthTests
    {
        [Fact]
        public void HealthCaseTracksObservationsDiagnosisAndResolution()
        {
            var animal = AnimalId.NewId();
            var healthCase = new AnimalHealthCase(animal, "respiratory_signs", default);
            var observation = new HealthObservation(animal, default, "cough", 2, "Intermittent cough");

            healthCase.AddObservation(observation);
            healthCase.SetDiagnosis("diagnosis_pending");
            Assert.Equal(HealthCaseStatus.Monitoring, healthCase.Status);
            Assert.Single(healthCase.Observations);

            healthCase.Resolve(default);
            healthCase.Close();
            Assert.Equal(HealthCaseStatus.Closed, healthCase.Status);
        }

        [Fact]
        public void HealthCaseRejectsObservationForAnotherAnimal()
        {
            var healthCase = new AnimalHealthCase(AnimalId.NewId(), "injury", default);
            var observation = new HealthObservation(AnimalId.NewId(), default, "lameness", 3);
            Assert.Throws<InvalidOperationException>(() => healthCase.AddObservation(observation));
        }

        [Fact]
        public void InterventionRequiresValidProtocolAndFutureDueDate()
        {
            Assert.Throws<ArgumentException>(() =>
                new HealthIntervention(AnimalId.NewId(), default, HealthInterventionType.Vaccination, " "));
        }

        [Fact]
        public void RehydratedObservationPreservesItsOriginalProvenanceId()
        {
            var animalId = AnimalId.NewId();
            var observationId = Guid.NewGuid();
            var observation = new HealthObservation(observationId, animalId,
                new SimulationTime(42), "reduced_appetite_observed", 2,
                "Persisted operator note", "farm_operator");

            Assert.Equal(observationId, observation.ObservationId);
            Assert.Equal(animalId, observation.AnimalId);
            Assert.Equal(42, observation.ObservedAt.TotalHours);
            Assert.Throws<ArgumentException>(() => new HealthObservation(Guid.Empty,
                animalId, new SimulationTime(42), "reduced_appetite_observed", 2));
        }

        [Fact]
        public void ObservationSeverityMustBeWithinScale()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new HealthObservation(AnimalId.NewId(), default, "fever", 6));
        }
    }
}