namespace LivestockDynasty.Core
{
    public enum AvianBrooderBehavior
    {
        Unknown = 0,
        Huddling = 1,
        EvenlyDistributed = 2,
        AvoidingHeat = 3
    }

    public enum AvianBrooderTemperatureStatus
    {
        TooCold = 0,
        WithinReference = 1,
        TooHot = 2
    }

    public sealed class AvianBroodingAssessment
    {
        public AnimalId AnimalId { get; }
        public long AgeDays { get; }
        public double MeasuredTemperatureC { get; }
        public AvianBroodingTemperatureTarget Target { get; }
        public AvianBrooderTemperatureStatus TemperatureStatus { get; }
        public AvianBrooderBehavior Behavior { get; }
        public string BehaviorInterpretation { get; }
        public AvianBroodingFeedPhase FeedPhase { get; }
        public bool SupplementalHeatRecommended { get; }

        internal AvianBroodingAssessment(AnimalId animalId, long ageDays,
            double measuredTemperatureC, AvianBroodingTemperatureTarget target,
            AvianBrooderTemperatureStatus temperatureStatus, AvianBrooderBehavior behavior,
            string behaviorInterpretation, AvianBroodingFeedPhase feedPhase,
            bool supplementalHeatRecommended)
        {
            AnimalId = animalId;
            AgeDays = ageDays;
            MeasuredTemperatureC = measuredTemperatureC;
            Target = target;
            TemperatureStatus = temperatureStatus;
            Behavior = behavior;
            BehaviorInterpretation = behaviorInterpretation;
            FeedPhase = feedPhase;
            SupplementalHeatRecommended = supplementalHeatRecommended;
        }
    }
}