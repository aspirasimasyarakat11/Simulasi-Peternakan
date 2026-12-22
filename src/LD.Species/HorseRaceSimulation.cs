using System;
using System.Collections.Generic;
using System.Linq;
using LivestockDynasty.Core;

namespace LivestockDynasty.Species
{
    public sealed class HorseRaceDefinition
    {
        private readonly decimal[] _prizePercentages;
        public Guid RaceId { get; }
        public double DistanceMeters { get; }
        public HorseRaceDistanceCategory DistanceCategory { get; }
        public double MinimumHealthScore { get; }
        public double MinimumFitnessScore { get; }
        public decimal Purse { get; }
        public IReadOnlyList<decimal> PrizePercentages => Array.AsReadOnly(_prizePercentages);

        public HorseRaceDefinition(Guid raceId, double distanceMeters,
            HorseRaceDistanceCategory distanceCategory, double minimumHealthScore,
            double minimumFitnessScore, decimal purse, IEnumerable<decimal> prizePercentages)
        {
            if (raceId == Guid.Empty) throw new ArgumentException("Race ID is required.", nameof(raceId));
            if (double.IsNaN(distanceMeters) || double.IsInfinity(distanceMeters) || distanceMeters <= 0)
                throw new ArgumentOutOfRangeException(nameof(distanceMeters));
            if (!Enum.IsDefined(typeof(HorseRaceDistanceCategory), distanceCategory))
                throw new ArgumentOutOfRangeException(nameof(distanceCategory));
            ValidateScore(minimumHealthScore, nameof(minimumHealthScore));
            ValidateScore(minimumFitnessScore, nameof(minimumFitnessScore));
            if (purse < 0) throw new ArgumentOutOfRangeException(nameof(purse));
            if (prizePercentages == null) throw new ArgumentNullException(nameof(prizePercentages));
            _prizePercentages = prizePercentages.ToArray();
            if (_prizePercentages.Length == 0 || _prizePercentages.Any(x => x < 0) ||
                _prizePercentages.Sum() > 100m)
                throw new ArgumentException("Prize percentages must be non-negative and total no more than 100%.", nameof(prizePercentages));
            RaceId = raceId;
            DistanceMeters = distanceMeters;
            DistanceCategory = distanceCategory;
            MinimumHealthScore = minimumHealthScore;
            MinimumFitnessScore = minimumFitnessScore;
            Purse = purse;
        }

        private static void ValidateScore(double value, string name)
        {
            if (double.IsNaN(value) || double.IsInfinity(value) || value < 0 || value > 100)
                throw new ArgumentOutOfRangeException(name);
        }
    }

    public sealed class HorseRaceEntrant
    {
        public AnimalIdentity Horse { get; }
        public AnimalLifecycleStatus LifecycleStatus { get; }
        public double HealthScore { get; }
        public double FitnessScore { get; }
        public double ProjectedAverageSpeedMetersPerSecond { get; }

        public HorseRaceEntrant(AnimalIdentity horse, AnimalLifecycleStatus lifecycleStatus,
            double healthScore, double fitnessScore, double projectedAverageSpeedMetersPerSecond)
        {
            Horse = horse ?? throw new ArgumentNullException(nameof(horse));
            if (horse.SpeciesCode != "horse") throw new ArgumentException("Entrant must be a horse.", nameof(horse));
            ValidateScore(healthScore, nameof(healthScore));
            ValidateScore(fitnessScore, nameof(fitnessScore));
            if (double.IsNaN(projectedAverageSpeedMetersPerSecond) ||
                double.IsInfinity(projectedAverageSpeedMetersPerSecond) ||
                projectedAverageSpeedMetersPerSecond <= 0)
                throw new ArgumentOutOfRangeException(nameof(projectedAverageSpeedMetersPerSecond));
            LifecycleStatus = lifecycleStatus;
            HealthScore = healthScore;
            FitnessScore = fitnessScore;
            ProjectedAverageSpeedMetersPerSecond = projectedAverageSpeedMetersPerSecond;
        }

        private static void ValidateScore(double value, string name)
        {
            if (double.IsNaN(value) || double.IsInfinity(value) || value < 0 || value > 100)
                throw new ArgumentOutOfRangeException(name);
        }
    }

    public sealed class HorseRaceResult
    {
        public Guid RaceId { get; }
        public AnimalId HorseId { get; }
        public int Placing { get; }
        public double FinishTimeSeconds { get; }
        public decimal PrizeMoney { get; }

        internal HorseRaceResult(Guid raceId, AnimalId horseId, int placing,
            double finishTimeSeconds, decimal prizeMoney)
        {
            RaceId = raceId;
            HorseId = horseId;
            Placing = placing;
            FinishTimeSeconds = finishTimeSeconds;
            PrizeMoney = prizeMoney;
        }
    }

    /// <summary>
    /// Deterministic event resolver. Projected speed is supplied by the training/performance
    /// system; this class does not invent a genetic speed bonus or guarantee a win from MSTN.
    /// </summary>
    public sealed class HorseRaceSimulationService
    {
        public IReadOnlyList<HorseRaceResult> RunAndSettle(HorseRaceDefinition race,
            IEnumerable<HorseRaceEntrant> entrants, FarmFinanceLedger farmLedger,
            SimulationTime settledAt)
        {
            if (farmLedger == null) throw new ArgumentNullException(nameof(farmLedger));
            var results = Run(race, entrants);
            foreach (var result in results)
            {
                if (result.PrizeMoney <= 0) continue;
                farmLedger.Receive(settledAt, FinanceTransactionType.OtherIncome,
                    result.PrizeMoney, "Horse race prize — placing " + result.Placing,
                    "horse-race:" + result.RaceId.ToString("N") + ":" + result.HorseId.ToString());
            }
            return results;
        }

        public IReadOnlyList<HorseRaceResult> Run(HorseRaceDefinition race,
            IEnumerable<HorseRaceEntrant> entrants)
        {
            if (race == null) throw new ArgumentNullException(nameof(race));
            if (entrants == null) throw new ArgumentNullException(nameof(entrants));
            var list = entrants.ToList();
            if (list.Count < 2) throw new ArgumentException("A race requires at least two entrants.", nameof(entrants));
            if (list.Any(x => x == null)) throw new ArgumentException("Race entrants cannot contain null.", nameof(entrants));
            if (list.Select(x => x.Horse.Id).Distinct().Count() != list.Count)
                throw new InvalidOperationException("A horse can enter a race only once.");
            foreach (var entrant in list)
            {
                if (entrant.LifecycleStatus != AnimalLifecycleStatus.Alive)
                    throw new InvalidOperationException("Only living horses can enter a race.");
                if (entrant.HealthScore < race.MinimumHealthScore || entrant.FitnessScore < race.MinimumFitnessScore)
                    throw new InvalidOperationException("An entrant is below the race health or fitness threshold.");
            }

            var ordered = list.Select(x => new
                {
                    Entrant = x,
                    Time = race.DistanceMeters / x.ProjectedAverageSpeedMetersPerSecond
                })
                .OrderBy(x => x.Time)
                .ThenBy(x => x.Entrant.Horse.Id.ToString(), StringComparer.Ordinal)
                .ToArray();

            var results = new List<HorseRaceResult>(ordered.Length);
            for (int i = 0; i < ordered.Length; i++)
            {
                decimal share = i < race.PrizePercentages.Count ? race.PrizePercentages[i] : 0m;
                decimal prize = decimal.Round(race.Purse * share / 100m, 2, MidpointRounding.AwayFromZero);
                results.Add(new HorseRaceResult(race.RaceId, ordered[i].Entrant.Horse.Id,
                    i + 1, ordered[i].Time, prize));
            }
            return results.AsReadOnly();
        }
    }
}