using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using LivestockDynasty.Core;
using Microsoft.Data.Sqlite;

namespace LivestockDynasty.Persistence
{
    /// <summary>
    /// Farm staff roster and daily payroll. A payroll run debits each active worker's
    /// wage and writes the individual payroll history in one database transaction.
    /// </summary>
    public sealed class SqliteFarmStaffStore
    {
        private readonly SqliteDatabase _database;

        public SqliteFarmStaffStore(SqliteDatabase database)
        {
            _database = database ?? throw new ArgumentNullException(nameof(database));
        }

        public async Task<Guid> HireAsync(string farmId, string displayName, string roleCode,
            double skillLevel, decimal dailyWage, long hiredAtHour,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(farmId)) throw new ArgumentException("Farm ID is required.", nameof(farmId));
            if (string.IsNullOrWhiteSpace(displayName)) throw new ArgumentException("Staff name is required.", nameof(displayName));
            if (string.IsNullOrWhiteSpace(roleCode)) throw new ArgumentException("Role code is required.", nameof(roleCode));
            if (double.IsNaN(skillLevel) || double.IsInfinity(skillLevel) || skillLevel < 0 || skillLevel > 100)
                throw new ArgumentOutOfRangeException(nameof(skillLevel));
            if (dailyWage <= 0) throw new ArgumentOutOfRangeException(nameof(dailyWage));
            if (hiredAtHour < 0) throw new ArgumentOutOfRangeException(nameof(hiredAtHour));

            Guid staffId = Guid.NewGuid();
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = @"INSERT INTO farm_staff_members
                (staff_id, farm_id, display_name, role_code, skill_level, daily_wage_decimal,
                 hired_hour, is_active, last_paid_hour, last_updated_hour, created_at_utc)
                VALUES ($id, $farm, $name, $role, $skill, $wage, $hired, 1, NULL, $updated, $created)";
            command.Parameters.AddWithValue("$id", staffId.ToString("D"));
            command.Parameters.AddWithValue("$farm", farmId.Trim());
            command.Parameters.AddWithValue("$name", displayName.Trim());
            command.Parameters.AddWithValue("$role", roleCode.Trim());
            command.Parameters.AddWithValue("$skill", skillLevel);
            command.Parameters.AddWithValue("$wage", dailyWage.ToString(CultureInfo.InvariantCulture));
            command.Parameters.AddWithValue("$hired", hiredAtHour);
            command.Parameters.AddWithValue("$updated", hiredAtHour);
            command.Parameters.AddWithValue("$created", DateTimeOffset.UtcNow.ToString("O"));
            await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            return staffId;
        }

        public async Task UpdateContractAsync(Guid staffId, string roleCode, double skillLevel,
            decimal dailyWage, bool isActive, long effectiveHour,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(roleCode)) throw new ArgumentException("Role code is required.", nameof(roleCode));
            if (double.IsNaN(skillLevel) || double.IsInfinity(skillLevel) || skillLevel < 0 || skillLevel > 100)
                throw new ArgumentOutOfRangeException(nameof(skillLevel));
            if (dailyWage <= 0) throw new ArgumentOutOfRangeException(nameof(dailyWage));
            if (effectiveHour < 0) throw new ArgumentOutOfRangeException(nameof(effectiveHour));

            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = @"UPDATE farm_staff_members SET role_code = $role,
                skill_level = $skill, daily_wage_decimal = $wage, is_active = $active,
                last_updated_hour = $hour WHERE staff_id = $id";
            command.Parameters.AddWithValue("$role", roleCode.Trim());
            command.Parameters.AddWithValue("$skill", skillLevel);
            command.Parameters.AddWithValue("$wage", dailyWage.ToString(CultureInfo.InvariantCulture));
            command.Parameters.AddWithValue("$active", isActive ? 1 : 0);
            command.Parameters.AddWithValue("$hour", effectiveHour);
            command.Parameters.AddWithValue("$id", staffId.ToString("D"));
            if (await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false) != 1)
                throw new InvalidOperationException("Staff member was not found.");
        }

        public async Task<IReadOnlyList<PersistedFarmStaffMember>> GetByFarmAsync(string farmId,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(farmId)) throw new ArgumentException("Farm ID is required.", nameof(farmId));
            var staff = new List<PersistedFarmStaffMember>();
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = @"SELECT staff_id, display_name, role_code, skill_level,
                daily_wage_decimal, hired_hour, is_active, last_paid_hour, last_updated_hour
                FROM farm_staff_members WHERE farm_id = $farm ORDER BY is_active DESC, role_code, display_name";
            command.Parameters.AddWithValue("$farm", farmId.Trim());
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                staff.Add(new PersistedFarmStaffMember(Guid.Parse(reader.GetString(0)), farmId.Trim(),
                    reader.GetString(1), reader.GetString(2), reader.GetDouble(3),
                    decimal.Parse(reader.GetString(4), CultureInfo.InvariantCulture), reader.GetInt64(5),
                    reader.GetInt32(6) == 1, reader.IsDBNull(7) ? (long?)null : reader.GetInt64(7),
                    reader.GetInt64(8)));
            return staff.AsReadOnly();
        }

        public async Task<IReadOnlyList<PersistedStaffPayrollEntry>> PayDailyPayrollAsync(
            string farmId, SimulationTime paidAt, string currencyCode, string referenceCode,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(farmId)) throw new ArgumentException("Farm ID is required.", nameof(farmId));
            if (paidAt.TotalHours % 24 != 0)
                throw new ArgumentException("Daily payroll must be settled at an in-game day boundary.", nameof(paidAt));
            if (string.IsNullOrWhiteSpace(currencyCode) || currencyCode.Trim().Length != 3)
                throw new ArgumentException("A three-letter currency code is required.", nameof(currencyCode));
            if (string.IsNullOrWhiteSpace(referenceCode))
                throw new ArgumentException("Payroll reference code is required.", nameof(referenceCode));

            string farm = farmId.Trim();
            string currency = currencyCode.Trim().ToUpperInvariant();
            string reference = referenceCode.Trim();
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);

            var eligible = new List<PayrollCandidate>();
            await using (var query = connection.CreateCommand())
            {
                query.Transaction = (SqliteTransaction)transaction;
                query.CommandText = @"SELECT staff_id, display_name, daily_wage_decimal, hired_hour, last_paid_hour
                    FROM farm_staff_members WHERE farm_id = $farm AND is_active = 1
                      AND hired_hour < $hour
                      AND (last_paid_hour IS NULL OR last_paid_hour < $hour)
                    ORDER BY staff_id";
                query.Parameters.AddWithValue("$farm", farm);
                query.Parameters.AddWithValue("$hour", paidAt.TotalHours);
                await using var reader = await query.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
                while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                    {
                    long hiredHour = reader.GetInt64(3);
                    long elapsedDays = (paidAt.TotalHours - hiredHour) / 24;
                    long alreadyPaidDays = reader.IsDBNull(4) ? 0 : (reader.GetInt64(4) - hiredHour) / 24;
                    long owedDays = elapsedDays - alreadyPaidDays;
                    if (owedDays > 0)
                        eligible.Add(new PayrollCandidate(Guid.Parse(reader.GetString(0)), reader.GetString(1),
                            decimal.Parse(reader.GetString(2), CultureInfo.InvariantCulture),
                            checked((int)owedDays)));
                }
            }
            if (eligible.Count == 0)
                throw new InvalidOperationException("There are no unpaid active staff members for this day.");

            long sequence;
            long latestHour;
            decimal balance;
            string ledgerCurrency;
            await using (var ledger = connection.CreateCommand())
            {
                ledger.Transaction = (SqliteTransaction)transaction;
                ledger.CommandText = @"SELECT entry_sequence, simulation_hour, balance_after_decimal, currency_code
                    FROM farm_finance_transactions WHERE farm_id = $farm
                    ORDER BY entry_sequence DESC LIMIT 1";
                ledger.Parameters.AddWithValue("$farm", farm);
                await using var reader = await ledger.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
                if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                    throw new InvalidOperationException("Farm finance ledger is not initialized.");
                sequence = reader.GetInt64(0);
                latestHour = reader.GetInt64(1);
                balance = decimal.Parse(reader.GetString(2), CultureInfo.InvariantCulture);
                ledgerCurrency = reader.GetString(3);
            }
            if (!string.Equals(ledgerCurrency, currency, StringComparison.Ordinal))
                throw new InvalidOperationException("Payroll currency must match the farm finance ledger.");
            if (paidAt.TotalHours < latestHour)
                throw new InvalidOperationException("Payroll cannot predate the latest farm finance transaction.");

            var payroll = new List<PersistedStaffPayrollEntry>(eligible.Count);
            foreach (var staff in eligible)
            {
                decimal amount = checked(staff.DailyWage * staff.DaysPaid);
                if (amount > balance)
                    throw new InvalidOperationException("Insufficient farm funds to pay all staff; payroll was rolled back.");
                balance = checked(balance - amount);
                sequence++;
                Guid financeId = Guid.NewGuid();
                Guid payrollId = Guid.NewGuid();
                string staffReference = reference + "-" + staff.StaffId.ToString("N");

                await using (var finance = connection.CreateCommand())
                {
                    finance.Transaction = (SqliteTransaction)transaction;
                    finance.CommandText = @"INSERT INTO farm_finance_transactions
                        (farm_id, entry_sequence, transaction_id, simulation_hour, transaction_type,
                         amount_decimal, currency_code, description, reference_code, balance_after_decimal)
                        VALUES ($farm, $sequence, $id, $hour, $type, $amount, $currency,
                                $description, $reference, $balance)";
                    finance.Parameters.AddWithValue("$farm", farm);
                    finance.Parameters.AddWithValue("$sequence", sequence);
                    finance.Parameters.AddWithValue("$id", financeId.ToString("D"));
                    finance.Parameters.AddWithValue("$hour", paidAt.TotalHours);
                    finance.Parameters.AddWithValue("$type", (int)FinanceTransactionType.StaffWages);
                    finance.Parameters.AddWithValue("$amount", amount.ToString(CultureInfo.InvariantCulture));
                    finance.Parameters.AddWithValue("$currency", currency);
                    finance.Parameters.AddWithValue("$description", "Daily wages: " + staff.DisplayName);
                    finance.Parameters.AddWithValue("$reference", staffReference);
                    finance.Parameters.AddWithValue("$balance", balance.ToString(CultureInfo.InvariantCulture));
                    await finance.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
                }

                await using (var entry = connection.CreateCommand())
                {
                    entry.Transaction = (SqliteTransaction)transaction;
                    entry.CommandText = @"INSERT INTO farm_staff_payroll
                        (payroll_id, staff_id, farm_id, paid_at_hour, amount_decimal, days_paid,
                         currency_code, finance_transaction_id, reference_code, recorded_at_utc)
                        VALUES ($id, $staff, $farm, $hour, $amount, $days, $currency, $finance, $reference, $created)";
                    entry.Parameters.AddWithValue("$id", payrollId.ToString("D"));
                    entry.Parameters.AddWithValue("$staff", staff.StaffId.ToString("D"));
                    entry.Parameters.AddWithValue("$farm", farm);
                    entry.Parameters.AddWithValue("$hour", paidAt.TotalHours);
                    entry.Parameters.AddWithValue("$amount", amount.ToString(CultureInfo.InvariantCulture));
                    entry.Parameters.AddWithValue("$days", staff.DaysPaid);
                    entry.Parameters.AddWithValue("$currency", currency);
                    entry.Parameters.AddWithValue("$finance", financeId.ToString("D"));
                    entry.Parameters.AddWithValue("$reference", staffReference);
                    entry.Parameters.AddWithValue("$created", DateTimeOffset.UtcNow.ToString("O"));
                    await entry.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
                }

                payroll.Add(new PersistedStaffPayrollEntry(payrollId, staff.StaffId, farm,
                    paidAt.TotalHours, amount, staff.DaysPaid, currency, financeId, staffReference));
            }

            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
            return payroll.AsReadOnly();
        }

        public async Task<IReadOnlyList<PersistedStaffPayrollEntry>> ReadPayrollHistoryAsync(
            Guid staffId, CancellationToken cancellationToken = default)
        {
            var entries = new List<PersistedStaffPayrollEntry>();
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = @"SELECT payroll_id, farm_id, paid_at_hour, amount_decimal, days_paid,
                currency_code, finance_transaction_id, reference_code
                FROM farm_staff_payroll WHERE staff_id = $staff ORDER BY paid_at_hour";
            command.Parameters.AddWithValue("$staff", staffId.ToString("D"));
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                entries.Add(new PersistedStaffPayrollEntry(Guid.Parse(reader.GetString(0)), staffId,
                    reader.GetString(1), reader.GetInt64(2),
                    decimal.Parse(reader.GetString(3), CultureInfo.InvariantCulture), reader.GetInt32(4),
                    reader.GetString(5), Guid.Parse(reader.GetString(6)), reader.GetString(7)));
            return entries.AsReadOnly();
        }

        public async Task<IReadOnlyList<PersistedStaffContractEvent>> ReadHistoryAsync(
            Guid staffId, CancellationToken cancellationToken = default)
        {
            var events = new List<PersistedStaffContractEvent>();
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = @"SELECT simulation_hour, role_code, skill_level,
                daily_wage_decimal, is_active, notes FROM farm_staff_history
                WHERE staff_id = $staff ORDER BY simulation_hour";
            command.Parameters.AddWithValue("$staff", staffId.ToString("D"));
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                events.Add(new PersistedStaffContractEvent(reader.GetInt64(0), reader.GetString(1),
                    reader.GetDouble(2), decimal.Parse(reader.GetString(3), CultureInfo.InvariantCulture),
                    reader.GetInt32(4) == 1, reader.IsDBNull(5) ? null : reader.GetString(5)));
            return events.AsReadOnly();
        }

        private sealed class PayrollCandidate
        {
            public Guid StaffId { get; }
            public string DisplayName { get; }
            public decimal DailyWage { get; }
            public int DaysPaid { get; }

            public PayrollCandidate(Guid staffId, string displayName, decimal dailyWage, int daysPaid)
            {
                StaffId = staffId;
                DisplayName = displayName;
                DailyWage = dailyWage;
                DaysPaid = daysPaid;
            }
        }
    }
}
