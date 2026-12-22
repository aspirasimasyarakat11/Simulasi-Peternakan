using System;
using System.Collections.Generic;
using System.Linq;
using LivestockDynasty.Core;

namespace LivestockDynasty.Species
{
    public sealed class HorseCareerRaceRecord
    {
        public Guid RaceId { get; }
        public AnimalId HorseId { get; }
        public SimulationTime RecordedAt { get; }
        public int Placing { get; }
        public double FinishTimeSeconds { get; }
        public decimal PrizeMoney { get; }

        internal HorseCareerRaceRecord(HorseRaceResult result, SimulationTime recordedAt)
        {
            RaceId = result.RaceId;
            HorseId = result.HorseId;
            RecordedAt = recordedAt;
            Placing = result.Placing;
            FinishTimeSeconds = result.FinishTimeSeconds;
            PrizeMoney = result.PrizeMoney;
        }
    }

    public sealed class HorseCareerSummary
    {
        public AnimalId HorseId { get; }
        public int Starts { get; }
        public int Wins { get; }
        public int TopThreeFinishes { get; }
        public decimal CareerPrizeMoney { get; }
        public double BestFinishTimeSeconds { get; }

        internal HorseCareerSummary(AnimalId horseId, int starts, int wins,
            int topThreeFinishes, decimal prizeMoney, double bestFinishTimeSeconds)
        {
            HorseId = horseId;
            Starts = starts;
            Wins = wins;
            TopThreeFinishes = topThreeFinishes;
            CareerPrizeMoney = prizeMoney;
            BestFinishTimeSeconds = bestFinishTimeSeconds;
        }
    }

    /// <summary>Append-only official race history, separate from mutable training estimates.</summary>
    public sealed class HorseCareerLedger
    {
        private readonly List<HorseCareerRaceRecord> _records = new List<HorseCareerRaceRecord>();
        private readonly HashSet<string> _raceHorseKeys = new HashSet<string>(StringComparer.Ordinal);

        public IReadOnlyList<HorseCareerRaceRecord> Records => _records.AsReadOnly();

        public void RecordResults(IEnumerable<HorseRaceResult> results, SimulationTime recordedAt)
        {
            if (results == null) throw new ArgumentNullException(nameof(results));
            var batch = results.ToList();
            if (batch.Count == 0) throw new ArgumentException("At least one race result is required.", nameof(results));
            if (batch.Any(x => x == null)) throw new ArgumentException("Race results cannot contain null.", nameof(results));
            if (batch.Select(x => Key(x.RaceId, x.HorseId)).Distinct().Count() != batch.Count)
                throw new InvalidOperationException("A horse can have only one result per race.");
            foreach (var result in batch)
            {
                Validate(result);
                if (_raceHorseKeys.Contains(Key(result.RaceId, result.HorseId)))
                    throw new InvalidOperationException("Race result has already been recorded.");
            }

            foreach (var result in batch)
            {
                _records.Add(new HorseCareerRaceRecord(result, recordedAt));
                _raceHorseKeys.Add(Key(result.RaceId, result.HorseId));
            }
        }

        public bool TryGetSummary(AnimalId horseId, out HorseCareerSummary summary)
        {
            var records = _records.Where(x => x.HorseId == horseId).ToArray();
            if (records.Length == 0)
            {
                summary = null;
                return false;
            }

            summary = new HorseCareerSummary(horseId, records.Length,
                records.Count(x => x.Placing == 1),
                records.Count(x => x.Placing <= 3),
                records.Sum(x => x.PrizeMoney),
                records.Min(x => x.FinishTimeSeconds));
            return true;
        }

        private static void Validate(HorseRaceResult result)
        {
            if (result.RaceId == Guid.Empty) throw new ArgumentException("Race ID is required.");
            if (result.Placing <= 0) throw new ArgumentOutOfRangeException(nameof(result.Placing));
            if (double.IsNaN(result.FinishTimeSeconds) || double.IsInfinity(result.FinishTimeSeconds) ||
                result.FinishTimeSeconds <= 0) throw new ArgumentOutOfRangeException(nameof(result.FinishTimeSeconds));
            if (result.PrizeMoney < 0) throw new ArgumentOutOfRangeException(nameof(result.PrizeMoney));
        }

        private static string Key(Guid raceId, AnimalId horseId) => raceId.ToString("N") + ":" + horseId;
    }
}