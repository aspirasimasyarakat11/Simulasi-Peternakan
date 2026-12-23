using System;
using System.Linq;
using LivestockDynasty.Core;

namespace LivestockDynasty.Species
{
    public enum SaperaDailyMilkYieldStatus
    {
        BelowStudyObservedRange = 0,
        WithinStudyObservedRange = 1,
        AboveStudyObservedRange = 2
    }

    /// <summary>
    /// Compares one doe's recorded morning + noon milk total with the observed range
    /// in the 65-doe Sapera study. The range is descriptive, not a target or diagnosis.
    /// </summary>
    public sealed class SaperaDailyMilkYieldAssessment
    {
        public AnimalId DoeId { get; }
        public int LactationNumber { get; }
        public double MorningMilkLitres { get; }
        public double NoonMilkLitres { get; }
        public double DailyMilkLitres { get; }
        public double DailyMilkMillilitres { get; }
        public double StudyMeanMillilitres { get; }
        public double DifferenceFromStudyMeanMillilitres { get; }
        public double StudyObservedMinimumMillilitres { get; }
        public double StudyObservedMaximumMillilitres { get; }
        public int StudySampleSize { get; }
        public string SourceTitle => "Association of CSN1S1 gene polymorphism on milk components of the Indonesian local PE cross-dairy goats";
        public string SourceUri => "https://pmc.ncbi.nlm.nih.gov/articles/PMC12186797/";
        public string ReferencePopulationScope => "65 Sapera does at IRIAP Ciawi, Bogor; observations 2021–2023; lactation lengths 1 to >=5 months; study DMY is morning plus noon milk.";
        public BiologicalEvidenceGrade EvidenceGrade => BiologicalEvidenceGrade.PeerReviewed;
        public SaperaDailyMilkYieldStatus Status { get; }

        internal SaperaDailyMilkYieldAssessment(AnimalId doeId, int lactationNumber,
            double morning, double noon)
        {
            DoeId = doeId;
            LactationNumber = lactationNumber;
            MorningMilkLitres = morning;
            NoonMilkLitres = noon;
            DailyMilkLitres = morning + noon;
            DailyMilkMillilitres = DailyMilkLitres * 1000d;
            StudyMeanMillilitres = 906.1;
            DifferenceFromStudyMeanMillilitres = DailyMilkMillilitres - StudyMeanMillilitres;
            StudyObservedMinimumMillilitres = 500;
            StudyObservedMaximumMillilitres = 2350;
            StudySampleSize = 65;
            Status = DailyMilkMillilitres < StudyObservedMinimumMillilitres
                ? SaperaDailyMilkYieldStatus.BelowStudyObservedRange
                : DailyMilkMillilitres > StudyObservedMaximumMillilitres
                    ? SaperaDailyMilkYieldStatus.AboveStudyObservedRange
                    : SaperaDailyMilkYieldStatus.WithinStudyObservedRange;
        }
    }

    /// <summary>
    /// Uses only structured morning and noon records because the cited Sapera study
    /// calculated daily milk yield as the sum of those two sessions.
    /// </summary>
    public sealed class SaperaDailyMilkYieldAssessmentEngine
    {
        public SaperaDailyMilkYieldAssessment Assess(AnimalIdentity doe,
            AnimalProductionLedger ledger, SimulationTime dayStart, SimulationTime dayEnd)
        {
            if (doe == null) throw new ArgumentNullException(nameof(doe));
            if (ledger == null) throw new ArgumentNullException(nameof(ledger));
            if (doe.SpeciesCode != "goat" || doe.Sex != AnimalSex.Female ||
                !string.Equals(doe.BreedId, "sapera", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Sapera daily milk assessment requires a female Sapera doe.");
            if (ledger.AnimalId != doe.Id)
                throw new InvalidOperationException("Production ledger belongs to another doe.");
            if (dayEnd.TotalHours - dayStart.TotalHours != 24)
                throw new ArgumentException("Daily milk assessment requires an exact 24-hour period.", nameof(dayEnd));

            var records = ledger.Records
                .Where(x => x.RecordedAt >= dayStart && x.RecordedAt < dayEnd &&
                    x.OutputType == ProductionOutputType.Milk)
                .ToList();
            if (records.Any(x => !string.Equals(x.UnitCode, "litre", StringComparison.OrdinalIgnoreCase)))
                throw new InvalidOperationException("Sapera daily milk records must be measured in litres.");

            double morning = 0;
            double noon = 0;
            int lactationNumber = 0;
            bool hasMorning = false;
            bool hasNoon = false;

            foreach (var record in records)
            {
                if (!TryParseStage(record.ProductionStageCode, out var recordLactation, out var session))
                    throw new InvalidOperationException("Daily Sapera milk comparison requires structured goat_lactation_N_session stage codes.");
                if (session == GoatMilkingSession.Evening || session == GoatMilkingSession.Unspecified)
                    continue;
                if (lactationNumber != 0 && lactationNumber != recordLactation)
                    throw new InvalidOperationException("A daily Sapera assessment cannot combine different lactation numbers.");
                lactationNumber = recordLactation;

                if (session == GoatMilkingSession.Morning)
                {
                    morning += record.Quantity;
                    hasMorning = true;
                }
                else if (session == GoatMilkingSession.Noon)
                {
                    noon += record.Quantity;
                    hasNoon = true;
                }
            }

            if (!hasMorning || !hasNoon)
                throw new InvalidOperationException("Both morning and noon milk measurements are required for comparison with the study's daily-yield method.");

            return new SaperaDailyMilkYieldAssessment(doe.Id, lactationNumber, morning, noon);
        }

        private static bool TryParseStage(string stageCode, out int lactationNumber,
            out GoatMilkingSession session)
        {
            lactationNumber = 0;
            session = GoatMilkingSession.Unspecified;
            const string prefix = "goat_lactation_";
            if (string.IsNullOrWhiteSpace(stageCode) ||
                !stageCode.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                return false;

            var remainder = stageCode.Substring(prefix.Length);
            int separator = remainder.IndexOf('_');
            if (separator <= 0 ||
                !int.TryParse(remainder.Substring(0, separator), out lactationNumber) ||
                lactationNumber < 1)
                return false;

            var sessionCode = remainder.Substring(separator + 1);
            if (sessionCode.Equals("morning", StringComparison.OrdinalIgnoreCase))
                session = GoatMilkingSession.Morning;
            else if (sessionCode.Equals("noon", StringComparison.OrdinalIgnoreCase))
                session = GoatMilkingSession.Noon;
            else if (sessionCode.Equals("evening", StringComparison.OrdinalIgnoreCase))
                session = GoatMilkingSession.Evening;
            else if (sessionCode.Equals("unspecified", StringComparison.OrdinalIgnoreCase))
                session = GoatMilkingSession.Unspecified;
            else
                return false;

            return true;
        }
    }
}
