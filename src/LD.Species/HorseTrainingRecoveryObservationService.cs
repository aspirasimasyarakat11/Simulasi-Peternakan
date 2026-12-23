using System;
using LivestockDynasty.Core;

namespace LivestockDynasty.Species
{
    /// <summary>
    /// Validates that a measured recovery observation belongs to the selected horse
    /// and a completed session. It does not infer clinical status or fitness.
    /// </summary>
    public sealed class HorseTrainingRecoveryObservationService
    {
        public HorseTrainingRecoveryObservationRecord Record(AnimalIdentity horse,
            HorseTrainingSessionRecord session, int minutesAfterEnd,
            double? heartRateBpm, double? respirationRateBpm,
            string protocolCode, string environmentNotes = null, string notes = null)
        {
            if (horse == null) throw new ArgumentNullException(nameof(horse));
            if (session == null) throw new ArgumentNullException(nameof(session));
            if (horse.SpeciesCode != "horse")
                throw new InvalidOperationException("Recovery observations require a horse identity.");
            if (session.HorseId != horse.Id)
                throw new InvalidOperationException("Training session belongs to another horse.");

            return HorseTrainingRecoveryObservationRecord.Create(horse.Id,
                session.RecordId, minutesAfterEnd, heartRateBpm,
                respirationRateBpm, protocolCode, environmentNotes, notes);
        }
    }
}
