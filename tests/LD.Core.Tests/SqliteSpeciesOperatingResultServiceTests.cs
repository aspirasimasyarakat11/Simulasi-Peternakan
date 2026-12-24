using System;
using LivestockDynasty.Persistence;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class SqliteSpeciesOperatingResultServiceTests
    {
        [Fact]
        public void SummaryRejectsMissingFarmIdBeforeOpeningDatabase()
        {
            var service = new SqliteSpeciesOperatingResultService(
                new SqliteDatabase("Data Source=:memory:"));

            Assert.ThrowsAsync<ArgumentException>(() =>
                service.GetFarmSummaryAsync(" ", 0, 24));
        }

        [Theory]
        [InlineData(-1, 24)]
        [InlineData(24, 23)]
        public void SummaryRejectsInvalidReportingWindowBeforeOpeningDatabase(
            long startHour, long endHour)
        {
            var service = new SqliteSpeciesOperatingResultService(
                new SqliteDatabase("Data Source=:memory:"));

            Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
                service.GetFarmSummaryAsync("farm-test", startHour, endHour));
        }

        [Fact]
        public void ConstructorRejectsNullDatabase()
        {
            Assert.Throws<ArgumentNullException>(() =>
                new SqliteSpeciesOperatingResultService(null));
        }
    }
}