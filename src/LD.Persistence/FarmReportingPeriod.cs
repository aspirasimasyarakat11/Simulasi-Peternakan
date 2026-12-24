using System;

namespace LivestockDynasty.Persistence
{
    /// <summary>
    /// Inclusive simulation-hour window for a day or week. Weeks are anchored at
    /// simulation hour zero; no wall-clock or locale calendar is involved.
    /// </summary>
    public readonly struct FarmReportingPeriod
    {
        public long PeriodIndex { get; }
        public long StartHour { get; }
        public long EndHour { get; }

        private FarmReportingPeriod(long periodIndex, long startHour, long endHour)
        {
            PeriodIndex = periodIndex;
            StartHour = startHour;
            EndHour = endHour;
        }

        public static FarmReportingPeriod ForDay(long simulationHour)
        {
            if (simulationHour < 0)
                throw new ArgumentOutOfRangeException(nameof(simulationHour));
            var index = simulationHour / 24;
            var start = checked(index * 24);
            return new FarmReportingPeriod(index, start, checked(start + 23));
        }

        public static FarmReportingPeriod ForWeek(long simulationHour)
        {
            if (simulationHour < 0)
                throw new ArgumentOutOfRangeException(nameof(simulationHour));
            const long hoursPerWeek = 24 * 7;
            var index = simulationHour / hoursPerWeek;
            var start = checked(index * hoursPerWeek);
            return new FarmReportingPeriod(index, start, checked(start + hoursPerWeek - 1));
        }
    }

    /// <summary>A farm finance snapshot labelled with its simulation-time period.</summary>
    public sealed class FarmPeriodFinancialReport
    {
        public string FarmId => Financials.FarmId;
        public FarmReportingPeriod Period { get; }
        public FarmEconomicDashboardSnapshot Financials { get; }

        internal FarmPeriodFinancialReport(FarmReportingPeriod period,
            FarmEconomicDashboardSnapshot financials)
        {
            Period = period;
            Financials = financials ?? throw new ArgumentNullException(nameof(financials));
        }
    }
}