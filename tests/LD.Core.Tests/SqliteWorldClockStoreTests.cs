using System;
using System.IO;
using System.Threading.Tasks;
using LivestockDynasty.Core;
using LivestockDynasty.Persistence;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class SqliteWorldClockStoreTests
    {
        [Fact]
        public async Task WorldClockSnapshotRoundTripsSimulationTimeAccumulatorAndSpeed()
        {
            string path = Path.GetTempFileName();
            try
            {
                var database = await CreateDatabaseAsync(path);
                var store = new SqliteWorldClockStore(database);
                var savedAt = new DateTimeOffset(2026, 12, 23, 3, 30, 0, TimeSpan.Zero);
                var expected = new WorldClockSnapshot(new SimulationTime(9876), 17.25, 2.5, savedAt);

                await store.SaveAsync(expected);
                WorldClockSnapshot actual = await store.LoadAsync();

                Assert.NotNull(actual);
                Assert.Equal(expected.CurrentTime, actual.CurrentTime);
                Assert.Equal(expected.AccumulatorSeconds, actual.AccumulatorSeconds, 6);
                Assert.Equal(expected.SpeedMultiplier, actual.SpeedMultiplier, 6);
                Assert.Equal(expected.SavedAtUtc, actual.SavedAtUtc);
                WorldClock restored = actual.Restore(30.0);
                Assert.Equal(expected.CurrentTime, restored.CurrentTime);
                Assert.Equal(expected.AccumulatorSeconds, restored.AccumulatorSeconds, 6);
                Assert.Equal(expected.SpeedMultiplier, restored.SpeedMultiplier, 6);
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }

        [Fact]
        public async Task MissingWorldClockReturnsNullUntilFirstSave()
        {
            string path = Path.GetTempFileName();
            try
            {
                var database = await CreateDatabaseAsync(path);
                var store = new SqliteWorldClockStore(database);
                Assert.Null(await store.LoadAsync());
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }

        private static async Task<SqliteDatabase> CreateDatabaseAsync(string path)
        {
            string schema = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "0001_core_schema.sql"));
            var database = new SqliteDatabase("Data Source=" + path);
            await database.InitializeAsync(schema);
            return database;
        }
    }
}