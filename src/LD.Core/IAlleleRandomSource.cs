namespace LivestockDynasty.Core
{
    /// <summary>Injectable random source so inheritance can be deterministic in tests and replays.</summary>
    public interface IAlleleRandomSource
    {
        int NextAlleleIndex();
    }
}
