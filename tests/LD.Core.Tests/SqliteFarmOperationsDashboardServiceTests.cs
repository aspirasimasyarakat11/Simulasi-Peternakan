using System;
using System.Threading;
using System.Threading.Tasks;
using LivestockDynasty.Persistence;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class SqliteFarmOperationsDashboardServiceTests
    {
        [Fact]
        public void ConstructorRejectsNullDatabase()
        {
            Assert.Throws<ArgumentNullException>(() =>
                new SqliteFarmOperationsDashboardService(null));
        }

        [Fact]
        public async Task SnapshotRejectsMissingFarmIdBeforeOpeningDatabase()
        {
            var service = new SqliteFarmOperationsDashboardService(
                new SqliteDatabase("Data Source=:memory:"));

            await Assert.ThrowsAsync<ArgumentException>(() =>
                service.GetSnapshotAsync(" ", 0, 24));
        }

        [Theory]
        [InlineData(-1, 24)]
        [InlineData(24, 23)]
        public async Task SnapshotRejectsInvalidWindowBeforeOpeningDatabase(
            long startHour, long endHour)
        {
            var service = new SqliteFarmOperationsDashboardService(
                new SqliteDatabase("Data Source=:memory:"));

            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
                service.GetSnapshotAsync("farm-main", startHour, endHour));
        }

        [Fact]
        public async Task SnapshotHonorsCancellationBeforeReadingEitherDashboard()
        {
            var service = new SqliteFarmOperationsDashboardService(
                new SqliteDatabase("Data Source=:memory:"));
            using var cancellation = new CancellationTokenSource();
            cancellation.Cancel();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
                service.GetSnapshotAsync("farm-main", 0, 24, cancellation.Token));
        }
    }
}