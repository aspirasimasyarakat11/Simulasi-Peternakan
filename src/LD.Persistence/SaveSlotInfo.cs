using System;

namespace LivestockDynasty.Persistence
{
    /// <summary>Metadata describing a validated named farm save slot.</summary>
    public sealed class SaveSlotInfo
    {
        public string SlotId { get; }
        public string DisplayName { get; }
        public DateTimeOffset CreatedAtUtc { get; }
        public string AppVersion { get; }
        public int SchemaMigrationCount { get; }

        public SaveSlotInfo(string slotId, string displayName, DateTimeOffset createdAtUtc,
            string appVersion, int schemaMigrationCount)
        {
            SlotId = slotId;
            DisplayName = displayName;
            CreatedAtUtc = createdAtUtc;
            AppVersion = appVersion;
            SchemaMigrationCount = schemaMigrationCount;
        }
    }
}
