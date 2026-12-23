using System;
using LivestockDynasty.Core;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class AvianLayingServiceTests
    {
        private static AnimalId Id(int n) => new AnimalId(Guid.Parse($"00000000-0000-0000-0000-{n:000000000000}"));
        private static AnimalIdentity Bird(string species = "chicken", AnimalSex sex = AnimalSex.Female, long birthHour = 0) =>
            new AnimalIdentity(Id(1), species, "test-line", "farm", sex, new SimulationTime(birthHour));
        private static AnimalConditionSnapshot Condition(double bcs = 3, double health = 90, double hydration = 90, double stress = 10, long observedAt = 240) =>
            new AnimalConditionSnapshot(Id(1), new SimulationTime(observedAt), 2.0, bcs, health, hydration, stress);
        private static AvianLayingProfile Profile(string species = "chicken") =>
            new AvianLayingProfile(species, 10, 24, 2, 4, 60, 60, 50, 48);

        [Fact]
        public void LaysOneIndividualEggForEachDueEligibleAttempt()
        {
            var bird = Bird();
            var schedule = new AvianLayingSchedule(bird.Id, "chicken", new SimulationTime(240));
            var clutch = new AvianEggClutch(Guid.NewGuid(), bird.Id, "chicken", new SimulationTime(240));
            var result = new AvianLayingService().ProcessDue(bird, AnimalLifecycleStatus.Alive,
                Condition(), Profile(), schedule, clutch, new SimulationTime(288));

            Assert.Equal(3, result.EggsLaid.Count);
            Assert.Equal(3, clutch.Eggs.Count);
            Assert.Equal(3, schedule.EggsLaid);
            Assert.Equal(3, result.ProductionRecords.Count);
            Assert.All(result.ProductionRecords, record =>
            {
                Assert.Equal(ProductionOutputType.Egg, record.OutputType);
                Assert.Equal(1, record.Quantity);
                Assert.Equal("egg", record.UnitCode);
            });
            Assert.Equal(new SimulationTime(312), schedule.NextLayAt);
            Assert.False(result.HasMoreDueAttempts);
        }

        [Fact]
        public void SkipsLayingWhenConditionIsOutsideConfiguredRange()
        {
            var bird = Bird();
            var schedule = new AvianLayingSchedule(bird.Id, "chicken", new SimulationTime(240));
            var clutch = new AvianEggClutch(Guid.NewGuid(), bird.Id, "chicken", new SimulationTime(240));
            var poorCondition = Condition(1.2, 90, 90, 10);
            var result = new AvianLayingService().ProcessDue(bird, AnimalLifecycleStatus.Alive,
                poorCondition, Profile(), schedule, clutch, new SimulationTime(240));

            Assert.Empty(result.EggsLaid);
            Assert.Equal(1, result.AttemptsSkipped);
            Assert.Equal(1, schedule.AttemptsSkipped);
        }

        [Fact]
        public void AccountsForMissedDueHoursWithoutUsingFutureConditionForPastEligibility()
        {
            var bird = Bird();
            var schedule = new AvianLayingSchedule(bird.Id, "chicken", new SimulationTime(240));
            var clutch = new AvianEggClutch(Guid.NewGuid(), bird.Id, "chicken", new SimulationTime(240));
            var conditionRecordedAfterFirstDueHour = Condition(observedAt: 264);

            var result = new AvianLayingService().ProcessDue(bird, AnimalLifecycleStatus.Alive,
                conditionRecordedAfterFirstDueHour, Profile(), schedule, clutch,
                new SimulationTime(288));

            Assert.Equal(2, result.EggsLaid.Count);
            Assert.Equal(1, result.AttemptsSkipped);
            Assert.Equal(3, result.Attempts.Count);
            Assert.False(result.Attempts[0].EggLaid);
            Assert.True(result.Attempts[1].EggLaid);
            Assert.True(result.Attempts[2].EggLaid);
            Assert.Equal(new SimulationTime(312), schedule.NextLayAt);
        }

        [Fact]
        public void StopsCatchUpWhenConditionObservationCannotCoverTheNextScheduledEvent()
        {
            var bird = Bird();
            var schedule = new AvianLayingSchedule(bird.Id, "chicken", new SimulationTime(240));
            var clutch = new AvianEggClutch(Guid.NewGuid(), bird.Id, "chicken", new SimulationTime(240));
            var result = new AvianLayingService().ProcessDue(bird, AnimalLifecycleStatus.Alive,
                Condition(), Profile(), schedule, clutch, new SimulationTime(400), 20);

            Assert.Equal(3, result.EggsLaid.Count);
            Assert.True(result.HasMoreDueAttempts);
            Assert.Equal(new SimulationTime(312), schedule.NextLayAt);
        }

        [Fact]
        public void RejectsMaleAndNonAvianSpecies()
        {
            var male = Bird("chicken", AnimalSex.Male);
            var maleSchedule = new AvianLayingSchedule(male.Id, "chicken", new SimulationTime(240));
            var maleClutch = new AvianEggClutch(Guid.NewGuid(), male.Id, "chicken", new SimulationTime(240));
            Assert.Throws<InvalidOperationException>(() => new AvianLayingService().ProcessDue(male,
                AnimalLifecycleStatus.Alive, Condition(), Profile(), maleSchedule, maleClutch, new SimulationTime(240)));

            var cow = Bird("cattle");
            var cowSchedule = new AvianLayingSchedule(cow.Id, "chicken", new SimulationTime(240));
            var cowClutch = new AvianEggClutch(Guid.NewGuid(), cow.Id, "chicken", new SimulationTime(240));
            Assert.Throws<InvalidOperationException>(() => new AvianLayingService().ProcessDue(cow,
                AnimalLifecycleStatus.Alive, Condition(), Profile(), cowSchedule, cowClutch, new SimulationTime(240)));
        }

        [Fact]
        public void LimitsCatchUpAndReportsRemainingDueAttempts()
        {
            var bird = Bird();
            var schedule = new AvianLayingSchedule(bird.Id, "chicken", new SimulationTime(240));
            var clutch = new AvianEggClutch(Guid.NewGuid(), bird.Id, "chicken", new SimulationTime(240));
            var result = new AvianLayingService().ProcessDue(bird, AnimalLifecycleStatus.Alive,
                Condition(), Profile(), schedule, clutch, new SimulationTime(480), 2);

            Assert.Equal(2, result.EggsLaid.Count);
            Assert.True(result.HasMoreDueAttempts);
            Assert.Equal(new SimulationTime(288), schedule.NextLayAt);
        }
        [Fact]
        public void RefusesLayingWhenBirthTimeIsUnknown()
        {
            var bird = new AnimalIdentity(Id(1), "chicken", "test-line", "farm",
                AnimalSex.Female, new SimulationTime(0), birthTimeKnown: false);
            var schedule = new AvianLayingSchedule(bird.Id, "chicken", new SimulationTime(240));
            var clutch = new AvianEggClutch(Guid.NewGuid(), bird.Id, "chicken", new SimulationTime(240));

            Assert.Throws<InvalidOperationException>(() => new AvianLayingService().ProcessDue(
                bird, AnimalLifecycleStatus.Alive, Condition(), Profile(), schedule, clutch,
                new SimulationTime(240)));
            Assert.Empty(clutch.Eggs);
            Assert.Equal(new SimulationTime(240), schedule.NextLayAt);
        }
    }
}
