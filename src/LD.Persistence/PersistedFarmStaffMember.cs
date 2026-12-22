using System;

namespace LivestockDynasty.Persistence
{
    public sealed class PersistedFarmStaffMember
    {
        public Guid StaffId { get; }
        public string FarmId { get; }
        public string DisplayName { get; }
        public string RoleCode { get; }
        public double SkillLevel { get; }
        public decimal DailyWage { get; }
        public long HiredHour { get; }
        public bool IsActive { get; }
        public long? LastPaidHour { get; }
        public long LastUpdatedHour { get; }

        public PersistedFarmStaffMember(Guid staffId, string farmId, string displayName,
            string roleCode, double skillLevel, decimal dailyWage, long hiredHour,
            bool isActive, long? lastPaidHour, long lastUpdatedHour)
        {
            StaffId = staffId;
            FarmId = farmId;
            DisplayName = displayName;
            RoleCode = roleCode;
            SkillLevel = skillLevel;
            DailyWage = dailyWage;
            HiredHour = hiredHour;
            IsActive = isActive;
            LastPaidHour = lastPaidHour;
            LastUpdatedHour = lastUpdatedHour;
        }
    }

    public sealed class PersistedStaffPayrollEntry
    {
        public Guid PayrollId { get; }
        public Guid StaffId { get; }
        public string FarmId { get; }
        public long PaidAtHour { get; }
        public decimal Amount { get; }
        public int DaysPaid { get; }
        public string CurrencyCode { get; }
        public Guid FinanceTransactionId { get; }
        public string ReferenceCode { get; }

        public PersistedStaffPayrollEntry(Guid payrollId, Guid staffId, string farmId,
            long paidAtHour, decimal amount, int daysPaid, string currencyCode,
            Guid financeTransactionId, string referenceCode)
        {
            PayrollId = payrollId;
            StaffId = staffId;
            FarmId = farmId;
            PaidAtHour = paidAtHour;
            Amount = amount;
            DaysPaid = daysPaid;
            CurrencyCode = currencyCode;
            FinanceTransactionId = financeTransactionId;
            ReferenceCode = referenceCode;
        }
    }
}

    public sealed class PersistedStaffContractEvent
    {
        public long SimulationHour { get; }
        public string RoleCode { get; }
        public double SkillLevel { get; }
        public decimal DailyWage { get; }
        public bool IsActive { get; }
        public string Notes { get; }

        public PersistedStaffContractEvent(long simulationHour, string roleCode,
            double skillLevel, decimal dailyWage, bool isActive, string notes)
        {
            SimulationHour = simulationHour;
            RoleCode = roleCode;
            SkillLevel = skillLevel;
            DailyWage = dailyWage;
            IsActive = isActive;
            Notes = notes;
        }
    }
}
