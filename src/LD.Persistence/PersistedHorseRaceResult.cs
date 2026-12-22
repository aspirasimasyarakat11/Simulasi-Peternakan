using System;
using LivestockDynasty.Core;

namespace LivestockDynasty.Persistence
{
    /// <summary>Immutable official horse race result restored from the career database.</summary>
    public sealed class PersistedHorseRaceResult
    {
        public Guid RaceId { get; }
        public AnimalId HorseId { get; }
        public string FarmId { get; }
        public SimulationTime RecordedAt { get; }
        public int Placing { get; }
        public double FinishTimeSeconds { get; }
        public decimal PrizeMoney { get; }

        public PersistedHorseRaceResult(Guid raceId, AnimalId horseId, string farmId,
            SimulationTime recordedAt, int placing, double finishTimeSeconds, decimal prizeMoney)
        {
            RaceId = raceId;
            HorseId = horseId;
            FarmId = farmId;
            RecordedAt = recordedAt;
            Placing = placing;
            FinishTimeSeconds = finishTimeSeconds;
            PrizeMoney = prizeMoney;
        }
    }

    public sealed class PersistedHorseCareerSummary
    {
        public AnimalId HorseId { get; }
        public int Starts { get; }
        public int Wins { get; }
        public int TopThreeFinishes { get; }
        public decimal CareerPrizeMoney { get; }
        public double BestFinishTimeSeconds { get; }

        public PersistedHorseCareerSummary(AnimalId horseId, int starts, int wins,
            int topThreeFinishes, decimal careerPrizeMoney, double bestFinishTimeSeconds)
        {
            HorseId = horseId;
            Starts = starts;
            Wins = wins;
            TopThreeFinishes = topThreeFinishes;
            CareerPrizeMoney = careerPrizeMoney;
            BestFinishTimeSeconds = bestFinishTimeSeconds;
        }
    }
}
