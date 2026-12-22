using System;

namespace LivestockDynasty.Core
{
    /// <summary>Stable identity for one individual animal. IDs are never reused.</summary>
    public readonly struct AnimalId : IEquatable<AnimalId>
    {
        public Guid Value { get; }
        public AnimalId(Guid value)
        {
            if (value == Guid.Empty) throw new ArgumentException("Animal ID cannot be empty.", nameof(value));
            Value = value;
        }
        public static AnimalId NewId() => new AnimalId(Guid.NewGuid());
        public static bool TryParse(string value, out AnimalId id)
        {
            id = default;
            if (!Guid.TryParse(value, out var parsed) || parsed == Guid.Empty) return false;
            id = new AnimalId(parsed);
            return true;
        }
        public bool Equals(AnimalId other) => Value.Equals(other.Value);
        public override bool Equals(object obj) => obj is AnimalId other && Equals(other);
        public override int GetHashCode() => Value.GetHashCode();
        public override string ToString() => Value.ToString("D");
        public static bool operator ==(AnimalId a, AnimalId b) => a.Equals(b);
        public static bool operator !=(AnimalId a, AnimalId b) => !a.Equals(b);
    }
}
