using LivestockDynasty.Core;

namespace LivestockDynasty.Species
{
    /// <summary>Species modules own species-specific biological rules.</summary>
    public interface ISpeciesModule
    {
        string SpeciesCode { get; }
        int ModuleVersion { get; }
        void Initialize(AnimalId animalId, SimulationTime birthTime);
        void AdvanceOneHour(AnimalId animalId, SimulationTime currentTime);
        bool ValidateMating(AnimalId damId, AnimalId sireId, out string rejectionReason);
        void AssessWelfare(AnimalId animalId, SimulationTime currentTime);
    }
}
