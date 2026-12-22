using System;

namespace LivestockDynasty.Core
{
    public sealed class IncubationEggPosition : IEquatable<IncubationEggPosition>
    {
        public int TrayNumber { get; }
        public int Row { get; }
        public int Column { get; }

        public IncubationEggPosition(int trayNumber, int row, int column)
        {
            if (trayNumber < 1) throw new ArgumentOutOfRangeException(nameof(trayNumber));
            if (row < 1) throw new ArgumentOutOfRangeException(nameof(row));
            if (column < 1) throw new ArgumentOutOfRangeException(nameof(column));
            TrayNumber = trayNumber;
            Row = row;
            Column = column;
        }

        public bool Equals(IncubationEggPosition other) =>
            other != null && TrayNumber == other.TrayNumber && Row == other.Row && Column == other.Column;
        public override bool Equals(object obj) => Equals(obj as IncubationEggPosition);
        public override int GetHashCode() => (TrayNumber * 397) ^ (Row * 31) ^ Column;
        public override string ToString() => $"Tray {TrayNumber}, Row {Row}, Column {Column}";
    }
}