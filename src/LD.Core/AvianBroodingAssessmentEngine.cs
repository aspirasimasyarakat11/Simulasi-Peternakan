using System;

namespace LivestockDynasty.Core
{
    /// <summary>Compares a manually measured brooder temperature and observed bird behavior with a sourced age profile.</summary>
    public sealed class AvianBroodingAssessmentEngine
    {
        public AvianBroodingAssessment Assess(AnimalIdentity bird, SimulationTime now,
            double measuredTemperatureC, AvianBrooderBehavior behavior,
            AvianBroodingProfile profile)
        {
            if (bird == null) throw new ArgumentNullException(nameof(bird));
            if (profile == null) throw new ArgumentNullException(nameof(profile));
            if (bird.SpeciesCode != profile.SpeciesCode)
                throw new InvalidOperationException("Brooding profile species must match the bird.");
            if (!bird.BirthTimeKnown)
                throw new InvalidOperationException("A verified birth time is required for age-based brooding guidance.");
            if (now < bird.BirthTime)
                throw new ArgumentException("Assessment time cannot precede bird birth.", nameof(now));
            if (double.IsNaN(measuredTemperatureC) || double.IsInfinity(measuredTemperatureC) ||
                measuredTemperatureC < -10 || measuredTemperatureC > 60)
                throw new ArgumentOutOfRangeException(nameof(measuredTemperatureC));
            if (!Enum.IsDefined(typeof(AvianBrooderBehavior), behavior))
                throw new ArgumentOutOfRangeException(nameof(behavior));

            long ageDays = (now.TotalHours - bird.BirthTime.TotalHours) / 24;
            var target = profile.GetTemperatureTarget(ageDays);
            AvianBrooderTemperatureStatus status = measuredTemperatureC <
                target.MinimumCelsius - profile.TemperatureToleranceC
                ? AvianBrooderTemperatureStatus.TooCold
                : measuredTemperatureC > target.MaximumCelsius + profile.TemperatureToleranceC
                    ? AvianBrooderTemperatureStatus.TooHot
                    : AvianBrooderTemperatureStatus.WithinReference;

            string behaviorNote = behavior == AvianBrooderBehavior.Huddling
                ? "Huddling can indicate cold stress even when the thermometer appears in range."
                : behavior == AvianBrooderBehavior.AvoidingHeat
                    ? "Birds avoiding the heat zone can indicate excessive local heat."
                    : behavior == AvianBrooderBehavior.EvenlyDistributed
                        ? "Even distribution is consistent with comfortable brooder conditions."
                        : "Record bird distribution to add a behavior-based comfort observation.";

            if (behavior == AvianBrooderBehavior.Huddling && status == AvianBrooderTemperatureStatus.WithinReference)
                status = AvianBrooderTemperatureStatus.TooCold;
            else if (behavior == AvianBrooderBehavior.AvoidingHeat && status == AvianBrooderTemperatureStatus.WithinReference)
                status = AvianBrooderTemperatureStatus.TooHot;

            var feedPhase = profile.GetFeedPhase(ageDays);
            bool heatRecommended = ageDays < profile.SupplementalHeatUntilDays;
            return new AvianBroodingAssessment(bird.Id, ageDays, measuredTemperatureC,
                target, status, behavior, behaviorNote, feedPhase, heatRecommended);
        }
    }
}