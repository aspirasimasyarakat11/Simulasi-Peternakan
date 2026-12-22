using System;

namespace LivestockDynasty.Core
{
    /// <summary>
    /// Bills incremental incubator electricity from rated-load operating hours.
    /// The caller persists the returned billed-hours cursor with its save data.
    /// This is an estimate, not a substitute for a physical energy meter.
    /// </summary>
    public sealed class IncubatorEnergyCostingService
    {
        public IncubatorEnergyCostResult Bill(
            IncubatorEquipment equipment,
            FarmFinanceLedger ledger,
            SimulationTime at,
            long previouslyBilledOperatingHours,
            decimal tariffPerKwh,
            string referenceCode)
        {
            if (equipment == null) throw new ArgumentNullException(nameof(equipment));
            if (ledger == null) throw new ArgumentNullException(nameof(ledger));
            if (at < equipment.LastStateChangeAt)
                throw new ArgumentOutOfRangeException(nameof(at), "Billing time cannot precede the latest equipment event.");
            if (equipment.Status == IncubatorEquipmentStatus.Running ||
                equipment.Status == IncubatorEquipmentStatus.PowerInterrupted)
                throw new InvalidOperationException("Stop the incubator run before billing so all operating hours are finalized.");
            if (string.IsNullOrWhiteSpace(referenceCode))
                throw new ArgumentException("A unique billing reference code is required.", nameof(referenceCode));
            if (previouslyBilledOperatingHours < 0 ||
                previouslyBilledOperatingHours > equipment.OperatingHoursSinceMaintenance)
                throw new ArgumentOutOfRangeException(nameof(previouslyBilledOperatingHours));
            if (tariffPerKwh < 0) throw new ArgumentOutOfRangeException(nameof(tariffPerKwh));

            var hours = equipment.OperatingHoursSinceMaintenance - previouslyBilledOperatingHours;
            var energy = (decimal)equipment.RatedPowerWatts * hours / 1000m;
            var cost = decimal.Round(energy * tariffPerKwh, 2, MidpointRounding.AwayFromZero);

            if (cost == 0m)
                return new IncubatorEnergyCostResult(hours, energy, 0m, null,
                    equipment.OperatingHoursSinceMaintenance);

            var transaction = ledger.Spend(at, FinanceTransactionType.OperatingCost, cost,
                $"Incubator {equipment.EquipmentId} electricity ({energy} kWh estimated)",
                referenceCode.Trim());

            return new IncubatorEnergyCostResult(hours, energy, cost, transaction,
                equipment.OperatingHoursSinceMaintenance);
        }
    }

    public sealed class IncubatorEnergyCostResult
    {
        public long BilledOperatingHours { get; }
        public decimal EstimatedEnergyKwh { get; }
        public decimal Cost { get; }
        public FinanceTransaction Transaction { get; }
        public long NewBilledOperatingHoursCursor { get; }

        internal IncubatorEnergyCostResult(long billedOperatingHours, decimal estimatedEnergyKwh,
            decimal cost, FinanceTransaction transaction, long newCursor)
        {
            BilledOperatingHours = billedOperatingHours;
            EstimatedEnergyKwh = estimatedEnergyKwh;
            Cost = cost;
            Transaction = transaction;
            NewBilledOperatingHoursCursor = newCursor;
        }
    }
}