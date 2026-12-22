using LivestockDynasty.Core;

namespace LivestockDynasty.Persistence
{
    /// <summary>Genetic merit estimate and the simulation time at which it was calculated.</summary>
    public sealed class PersistedGeneticEvaluation
    {
        public SimulationTime EvaluatedAt { get; }
        public GeneticEvaluation Evaluation { get; }

        public PersistedGeneticEvaluation(SimulationTime evaluatedAt, GeneticEvaluation evaluation)
        {
            EvaluatedAt = evaluatedAt;
            Evaluation = evaluation;
        }
    }
}
