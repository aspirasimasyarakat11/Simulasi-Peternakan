using System;
using System.Linq;
using LivestockDynasty.Core;

namespace LivestockDynasty.Species
{
    /// <summary>
    /// Records completed horse training sessions. It stores measured workload only and
    /// does not infer fitness, prescribe intensity, or diagnose fatigue/injury.
    /// </summary>
    public sealed class HorseTrainingSessionService
    {
        public HorseTrainingSessionRecord Record(AnimalIdentity horse,
            HorseTrainingLedger ledger, SimulationTime startedAt, SimulationTime endedAt,
            HorseTrainingDiscipline discipline, HorseTrainingIntensity intensity,
            double? distanceKm = null, double? averageHeartRateBpm = null,
            Guid? trainerStaffId = null, string notes = null)
        {
            if (horse == null) throw new ArgumentNullException(nameof(horse));
            if (ledger == null) throw new ArgumentNullException(nameof(ledger));
            if (horse.SpeciesCode != "horse")
                throw new InvalidOperationException("Horse training records require a horse identity.");
            if (ledger.HorseId != horse.Id)
                throw new InvalidOperationException("Training ledger belongs to another horse.");
            var record = HorseTrainingSessionRecord.Create(horse.Id, startedAt, endedAt,
                discipline, intensity, distanceKm, averageHeartRateBpm, trainerStaffId, notes);
            ledger.Append(record);
            return record;
        }

    }

    public sealed class HorseTrainingLoadSummary
    {
        public int SessionCount { get; }
        public double TotalMinutes { get; }
        public double LightMinutes { get; }
        public double ModerateMinutes { get; }
        public double HeavyMinutes { get; }
        public double RecordedDistanceKm { get; }
        public int DistanceSessionCount { get; }
        public double? DurationWeightedAverageHeartRateBpm { get; }

        internal HorseTrainingLoadSummary(HorseTrainingSessionRecord[] sessions)
        {
            SessionCount = sessions.Length;
            TotalMinutes = sessions.Sum(x => x.DurationMinutes);
            LightMinutes = sessions.Where(x => x.Intensity == HorseTrainingIntensity.Light).Sum(x => x.DurationMinutes);
            ModerateMinutes = sessions.Where(x => x.Intensity == HorseTrainingIntensity.Moderate).Sum(x => x.DurationMinutes);
            HeavyMinutes = sessions.Where(x => x.Intensity == HorseTrainingIntensity.Heavy).Sum(x => x.DurationMinutes);
            var distanceSessions = sessions.Where(x => x.DistanceKm.HasValue).ToArray();
            RecordedDistanceKm = distanceSessions.Sum(x => x.DistanceKm.Value);
            DistanceSessionCount = distanceSessions.Length;
            var heartRateSessions = sessions.Where(x => x.AverageHeartRateBpm.HasValue).ToArray();
            var heartRateMinutes = heartRateSessions.Sum(x => x.DurationMinutes);
            DurationWeightedAverageHeartRateBpm = heartRateMinutes <= 0
                ? (double?)null
                : heartRateSessions.Sum(x => x.AverageHeartRateBpm.Value * x.DurationMinutes) / heartRateMinutes;
        }
    }

    /// <summary>Summarizes recorded sessions fully contained in a selected simulation-time window.</summary>
    public sealed class HorseTrainingLoadAssessmentEngine
    {
        public HorseTrainingLoadSummary Summarize(HorseTrainingLedger ledger,
            SimulationTime periodStart, SimulationTime periodEnd)
        {
            if (ledger == null) throw new ArgumentNullException(nameof(ledger));
            if (periodEnd <= periodStart)
                throw new ArgumentException("Summary period end must follow its start.", nameof(periodEnd));

            var sessions = ledger.Records.Where(x =>
                x.StartedAt >= periodStart && x.EndedAt <= periodEnd).ToArray();
            return new HorseTrainingLoadSummary(sessions);
        }
    }
    /// <summary>
    /// Descriptive comparison of two equal simulation-time windows. It is a reporting
    /// aid only and does not set overload, fatigue, injury, or fitness thresholds.
    /// </summary>
    public sealed class HorseTrainingWorkloadTrend
    {
        public long PeriodHours { get; }
        public SimulationTime CurrentPeriodStart { get; }
        public SimulationTime CurrentPeriodEnd { get; }
        public SimulationTime PreviousPeriodStart { get; }
        public SimulationTime PreviousPeriodEnd { get; }
        public bool HasFullCurrentPeriod { get; }
        public bool HasFullPreviousPeriod { get; }
        public HorseTrainingLoadSummary CurrentPeriod { get; }
        public HorseTrainingLoadSummary PreviousPeriod { get; }
        public double? TotalMinutesChange { get; }
        public double? TotalMinutesChangePercent { get; }

        internal HorseTrainingWorkloadTrend(long periodHours,
            SimulationTime currentPeriodStart, SimulationTime currentPeriodEnd,
            SimulationTime previousPeriodStart, SimulationTime previousPeriodEnd,
            bool hasFullPreviousPeriod, HorseTrainingLoadSummary currentPeriod,
            HorseTrainingLoadSummary previousPeriod)
        {
            PeriodHours = periodHours;
            CurrentPeriodStart = currentPeriodStart;
            CurrentPeriodEnd = currentPeriodEnd;
            PreviousPeriodStart = previousPeriodStart;
            PreviousPeriodEnd = previousPeriodEnd;
            HasFullCurrentPeriod = currentPeriodEnd.TotalHours - currentPeriodStart.TotalHours >= periodHours;
            HasFullPreviousPeriod = hasFullPreviousPeriod;
            CurrentPeriod = currentPeriod;
            PreviousPeriod = previousPeriod;
            TotalMinutesChange = hasFullPreviousPeriod
                ? currentPeriod.TotalMinutes - previousPeriod.TotalMinutes
                : (double?)null;
            TotalMinutesChangePercent = hasFullPreviousPeriod && previousPeriod.TotalMinutes > 0
                ? (currentPeriod.TotalMinutes - previousPeriod.TotalMinutes) /
                    previousPeriod.TotalMinutes * 100d
                : (double?)null;
        }
    }

    /// <summary>
    /// Compares recorded workload over the current and immediately preceding equal
    /// simulation-time windows. The default 168 hours is a UI reporting window (seven
    /// in-game days), not a biological training threshold.
    /// </summary>
    public sealed class HorseTrainingWorkloadTrendAssessmentEngine
    {
        public HorseTrainingWorkloadTrend Compare(HorseTrainingLedger ledger,
            SimulationTime currentTime, long periodHours = 168)
        {
            if (ledger == null) throw new ArgumentNullException(nameof(ledger));
            if (periodHours <= 0 || periodHours > long.MaxValue / 2)
                throw new ArgumentOutOfRangeException(nameof(periodHours));

            long currentStartHour = Math.Max(0, currentTime.TotalHours - periodHours);
            var currentStart = new SimulationTime(currentStartHour);
            var currentSummary = currentTime.TotalHours > currentStartHour
                ? new HorseTrainingLoadAssessmentEngine().Summarize(ledger, currentStart, currentTime)
                : new HorseTrainingLoadSummary(Array.Empty<HorseTrainingSessionRecord>());

            bool hasFullPrevious = currentTime.TotalHours >= periodHours * 2;
            long previousStartHour = hasFullPrevious
                ? currentTime.TotalHours - periodHours * 2 : 0;
            var previousStart = new SimulationTime(previousStartHour);
            var previousEnd = hasFullPrevious ? currentStart : previousStart;
            var previousSummary = hasFullPrevious
                ? new HorseTrainingLoadAssessmentEngine().Summarize(ledger, previousStart, previousEnd)
                : new HorseTrainingLoadSummary(Array.Empty<HorseTrainingSessionRecord>());

            return new HorseTrainingWorkloadTrend(periodHours, currentStart, currentTime,
                previousStart, previousEnd, hasFullPrevious, currentSummary, previousSummary);
        }
    }

}
