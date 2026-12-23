using System;
using LivestockDynasty.Core;
using LivestockDynasty.Species;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class SaperaDailyMilkYieldAssessmentTests
    {
        private static AnimalIdentity Doe(string breed = "sapera") =>
            new AnimalIdentity(AnimalId.NewId(), "goat", breed, "farm-1",
                AnimalSex.Female, new SimulationTime(0));

        private static AnimalProductionLedger LedgerWithSessions(AnimalIdentity doe,
            double morning, double noon, double evening = 0)
        {
            var ledger = new AnimalProductionLedger(doe.Id);
            var service = new GoatMilkRecordingService();
            var kiddingAt = new SimulationTime(0);
            if (morning > 0)
                service.RecordMeasuredMilk(doe, ledger, kiddingAt, new SimulationTime(8),
                    2, GoatMilkingSession.Morning, morning, 90, "morning-lot");
            if (noon > 0)
                service.RecordMeasuredMilk(doe, ledger, kiddingAt, new SimulationTime(14),
                    2, GoatMilkingSession.Noon, noon, 90, "noon-lot");
            if (evening > 0)
                service.RecordMeasuredMilk(doe, ledger, kiddingAt, new SimulationTime(20),
                    2, GoatMilkingSession.Evening, evening, 90, "evening-lot");
            return ledger;
        }

        [Fact]
        public void SumsMorningAndNoonMeasurementsAndIgnoresEveningForStudyComparison()
        {
            var doe = Doe();
            var ledger = LedgerWithSessions(doe, 0.45, 0.50, 0.30);
            var result = new SaperaDailyMilkYieldAssessmentEngine().Assess(
                doe, ledger, new SimulationTime(0), new SimulationTime(24));

            Assert.Equal(0.45, result.MorningMilkLitres);
            Assert.Equal(0.50, result.NoonMilkLitres);
            Assert.Equal(0.95, result.DailyMilkLitres);
            Assert.Equal(950, result.DailyMilkMillilitres);
            Assert.Equal(906.1, result.StudyMeanMillilitres);
            Assert.Equal(43.9, result.DifferenceFromStudyMeanMillilitres, 1);
            Assert.Equal(65, result.StudySampleSize);
            Assert.Equal(BiologicalEvidenceGrade.PeerReviewed, result.EvidenceGrade);
            Assert.Contains("65 Sapera does", result.ReferencePopulationScope);
            Assert.Contains("morning plus noon", result.ReferencePopulationScope);
            Assert.Equal(SaperaDailyMilkYieldStatus.WithinStudyObservedRange, result.Status);
            Assert.Equal(2, result.LactationNumber);
        }

        [Theory]
        [InlineData(0.2, 0.2, SaperaDailyMilkYieldStatus.BelowStudyObservedRange)]
        [InlineData(0.45, 0.50, SaperaDailyMilkYieldStatus.WithinStudyObservedRange)]
        [InlineData(1.2, 1.2, SaperaDailyMilkYieldStatus.AboveStudyObservedRange)]
        public void ClassifiesOnlyAgainstTheStudyObservedRange(double morning, double noon,
            SaperaDailyMilkYieldStatus expected)
        {
            var doe = Doe();
            var result = new SaperaDailyMilkYieldAssessmentEngine().Assess(
                doe, LedgerWithSessions(doe, morning, noon),
                new SimulationTime(0), new SimulationTime(24));
            Assert.Equal(expected, result.Status);
        }

        [Fact]
        public void RequiresBothMorningAndNoon()
        {
            var doe = Doe();
            var ledger = LedgerWithSessions(doe, 0.5, 0);
            Assert.Throws<InvalidOperationException>(() =>
                new SaperaDailyMilkYieldAssessmentEngine().Assess(
                    doe, ledger, new SimulationTime(0), new SimulationTime(24)));
        }


        [Fact]
        public void RejectsMixedLactationNumbersWithinOneDailyAssessment()
        {
            var doe = Doe();
            var ledger = new AnimalProductionLedger(doe.Id);
            var service = new GoatMilkRecordingService();
            service.RecordMeasuredMilk(doe, ledger, new SimulationTime(0), new SimulationTime(8),
                1, GoatMilkingSession.Morning, 0.4, 90, "morning-lot");
            service.RecordMeasuredMilk(doe, ledger, new SimulationTime(0), new SimulationTime(14),
                2, GoatMilkingSession.Noon, 0.4, 90, "noon-lot");

            Assert.Throws<InvalidOperationException>(() =>
                new SaperaDailyMilkYieldAssessmentEngine().Assess(
                    doe, ledger, new SimulationTime(0), new SimulationTime(24)));
        }

        [Fact]
        public void RejectsNonSaperaWrongLedgerAndNonDailyWindow()
        {
            var doe = Doe();
            var engine = new SaperaDailyMilkYieldAssessmentEngine();
            var ledger = LedgerWithSessions(doe, 0.4, 0.4);
            Assert.Throws<InvalidOperationException>(() => engine.Assess(
                Doe("peranakan-etawah"), ledger, new SimulationTime(0), new SimulationTime(24)));
            Assert.Throws<InvalidOperationException>(() => engine.Assess(
                doe, new AnimalProductionLedger(AnimalId.NewId()),
                new SimulationTime(0), new SimulationTime(24)));
            Assert.Throws<ArgumentException>(() => engine.Assess(
                doe, ledger, new SimulationTime(0), new SimulationTime(23)));
        }
    }
}
