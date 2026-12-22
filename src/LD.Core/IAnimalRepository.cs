using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace LivestockDynasty.Core
{
    /// <summary>Persistence boundary for animal identity records.</summary>
    public interface IAnimalRepository
    {
        Task<AnimalIdentity> GetAsync(AnimalId animalId, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<AnimalIdentity>> GetByFarmAsync(string farmId, CancellationToken cancellationToken = default);
        Task AddAsync(AnimalIdentity animal, CancellationToken cancellationToken = default);
        Task<bool> ExistsAsync(AnimalId animalId, CancellationToken cancellationToken = default);
    }
}
