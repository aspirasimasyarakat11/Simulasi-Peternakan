using System;
using System.IO;
using System.Threading.Tasks;
using LivestockDynasty.Persistence;
using Microsoft.Data.Sqlite;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class SqliteFarmStoreTests
    {
        [Fact]
        public async Task EnsureExistsIsIdempotentAndPreservesExistingFarmMetadata()
        {
            string path = Path.GetTempFileName();
            try
            {
                string schema = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "0001_core_schema.sql"));
                var database = new SqliteDatabase("Data Source=" + path);
                await database.InitializeAsync(schema);
                var store = new SqliteFarmStore(database);
                var firstCreated = new DateTimeOffset(2026, 12, 23, 0, 0, 0, TimeSpan.Zero);

                await store.EnsureExistsAsync("farm-main", "My Farm", firstCreated);
                await store.EnsureExistsAsync("farm-main", "Renamed Farm", firstCreated.AddDays(1));

                await using var connection = new SqliteConnection("Data Source=" + path + ";Foreign Keys=True");
                await connection.OpenAsync();
                await using var command = connection.CreateCommand();
                command.CommandText = "SELECT farm_name, created_at_utc, COUNT(*) OVER() FROM farms WHERE farm_id = 'farm-main'";
                await using var reader = await command.ExecuteReaderAsync();
                Assert.True(await reader.ReadAsync());
                Assert.Equal("My Farm", reader.GetString(0));
                Assert.Equal(firstCreated.ToString("O"), reader.GetString(1));
                Assert.Equal(1, reader.GetInt32(2));
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }
    }
}