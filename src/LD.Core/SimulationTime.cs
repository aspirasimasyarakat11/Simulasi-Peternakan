using System;

namespace LivestockDynasty.Core
{
    /// <summary>Absolute in-game time represented as whole simulation hours.</summary>
    public readonly struct SimulationTime : IComparable<SimulationTime>, IEquatable<SimulationTime>
    {
        public long TotalHours { get; }
        public long TotalDays => TotalHours / 24;
        public int HourOfDay => (int)(TotalHours % 24);
        public int DayOfYear => (int)((TotalDays % 365) + 1);
        public long YearIndex => TotalDays / 365;

        public SimulationTime(long totalHours)
        {
            if (totalHours < 0) throw new ArgumentOutOfRangeException(nameof(totalHours));
            TotalHours = totalHours;
        }

        public SimulationTime AddHours(long hours)
        {
            if (hours < 0) throw new ArgumentOutOfRangeException(nameof(hours));
            return new SimulationTime(checked(TotalHours + hours));
        }

        public int CompareTo(SimulationTime other) => TotalHours.CompareTo(other.TotalHours);
        public bool Equals(SimulationTime other) => TotalHours == other.TotalHours;
        public override bool Equals(object obj) => obj is SimulationTime other && Equals(other);
        public override int GetHashCode() => TotalHours.GetHashCode();
        public override string ToString() => $"Hour {TotalHours}";
        public static bool operator <(SimulationTime a, SimulationTime b) => a.TotalHours < b.TotalHours;
        public static bool operator >(SimulationTime a, SimulationTime b) => a.TotalHours > b.TotalHours;
        public static bool operator <=(SimulationTime a, SimulationTime b) => a.TotalHours <= b.TotalHours;
        public static bool operator >=(SimulationTime a, SimulationTime b) => a.TotalHours >= b.TotalHours;
        public static bool operator ==(SimulationTime a, SimulationTime b) => a.Equals(b);
        public static bool operator !=(SimulationTime a, SimulationTime b) => !a.Equals(b);
    }
}
