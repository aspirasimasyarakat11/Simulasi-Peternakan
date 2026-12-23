using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace LivestockDynasty.Core
{
    /// <summary>Immutable measured-loss record; apparent disappearance is not proven ingestion.</summary>
    public sealed class FeedDisappearanceRecord
    {
        private readonly ReadOnlyCollection<FeedDisappearanceLine> _lines;
        public string AnimalId { get; }
        public SimulationTime RecordedAt { get; }
        public IReadOnlyList<FeedDisappearanceLine> Lines => _lines;
        public double TotalOfferedKgAsFed { get; }
        public double TotalRefusedKgAsFed { get; }
        public double TotalSpilledKgAsFed { get; }
        public double TotalApparentDisappearanceKgAsFed { get; }
        public double TotalApparentDryMatterDisappearanceKg { get; }
        public double TotalCrudeProteinInDisappearedFeedGrams { get; }
        public double TotalMetabolizableEnergyInDisappearedFeedMj { get; }
        public bool AllRefusalsAndSpillageMeasured { get; }

        internal FeedDisappearanceRecord(string animalId, SimulationTime recordedAt,
            IEnumerable<FeedDisappearanceLine> lines)
        {
            AnimalId = animalId;
            RecordedAt = recordedAt;
            var items = lines.ToArray();
            _lines = Array.AsReadOnly(items);
            TotalOfferedKgAsFed = items.Sum(x => x.OfferedKgAsFed);
            TotalRefusedKgAsFed = items.Sum(x => x.RefusedKgAsFed);
            TotalSpilledKgAsFed = items.Sum(x => x.SpilledKgAsFed);
            TotalApparentDisappearanceKgAsFed = items.Sum(x => x.ApparentDisappearanceKgAsFed);
            TotalApparentDryMatterDisappearanceKg = items.Sum(x => x.ApparentDryMatterDisappearanceKg);
            TotalCrudeProteinInDisappearedFeedGrams = items.Sum(x => x.CrudeProteinInDisappearedFeedGrams);
            TotalMetabolizableEnergyInDisappearedFeedMj = items.Sum(x => x.MetabolizableEnergyInDisappearedFeedMj);
            AllRefusalsAndSpillageMeasured = items.All(x => x.AllRefusalsAndSpillageMeasured);
        }
    }
}
