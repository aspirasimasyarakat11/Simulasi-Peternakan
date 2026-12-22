using System.Threading;
using System.Threading.Tasks;

namespace LivestockDynasty.Core
{
    /// <summary>Storage boundary for the singleton world simulation clock.</summary>
    public interface IWorldClockStore
    {
        Task<WorldClockSnapshot> LoadAsync(CancellationToken cancellationToken = default);
        Task SaveAsync(WorldClockSnapshot snapshot, CancellationToken cancellationToken = default);
    }
}
